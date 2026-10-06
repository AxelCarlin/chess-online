using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Chess.Tests.Application.Fakes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

[Collection("Postgres")]
public class IntegracionEmparejamientoTests
{
    private readonly FixturePostgres _fixture;

    public IntegracionEmparejamientoTests(FixturePostgres fixture) => _fixture = fixture;

    private static SolicitarEmparejamiento CrearSolicitar(IServiceScope scope, int idAutenticado)
    {
        var emparejamiento = scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
        var crearPartida = new CrearPartida(partidas, usuarios, transaccion);
        var emparejar = new EmparejarSolicitudes(emparejamiento, crearPartida, transaccion);
        return new SolicitarEmparejamiento(emparejamiento, usuarios, new FakeCurrentUser(idAutenticado), emparejar, transaccion);
    }

    private static EmparejarSolicitudes CrearEmparejar(
        IServiceScope scope,
        IEmparejamientoRepository? emparejamientoOverride = null)
    {
        var emparejamiento = emparejamientoOverride ?? scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
        var crearPartida = new CrearPartida(partidas, usuarios, transaccion);
        return new EmparejarSolicitudes(emparejamiento, crearPartida, transaccion);
    }

    [Fact]
    public async Task Solicitud_pendiente_no_duplica_y_se_cancela()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idUsuario = await PruebasDatos.CrearUsuarioAsync(db, $"emp-{PruebasDatos.SufijoUnico()}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        var solicitar = CrearSolicitar(scope, idUsuario);
        int? idSolicitud = null;
        try
        {
            var primera = await solicitar.EjecutarAsync(new SolicitarEmparejamientoCommand(1, 1, idConfig));
            Assert.True(primera.IsSuccess);
            idSolicitud = primera.Value!.Solicitud.IdSolicitud;
            Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, primera.Value.Solicitud.Estado);
            Assert.Null(primera.Value.Emparejamiento);

            // Mientras exista una pendiente no se permite otra (aunque sea incompatible).
            var duplicada = await solicitar.EjecutarAsync(new SolicitarEmparejamientoCommand(1, 1, idConfig));
            Assert.True(duplicada.IsFailure);
            Assert.Equal(ErrorCode.SolicitudDuplicada, duplicada.Error!.Value.Code);

            var cancelar = new CancelarSolicitudEmparejamiento(
                scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>(),
                new FakeCurrentUser(idUsuario));
            var cancelada = await cancelar.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(idSolicitud.Value));
            Assert.True(cancelada.IsSuccess);

            // Persistido: la solicitud quedó cancelada en la BD.
            var estado = await db.SolicitudesEmparejamiento.FirstAsync(s => s.Id == idSolicitud.Value);
            Assert.Equal((int)EstadoSolicitudEmparejamiento.Cancelada, estado.IdEstadoSolicitudEmparejamiento);
            Assert.NotNull(estado.FechaAtencion);

            // Una solicitud ajena se trata como inexistente (incluso la propia ya cancelada del otro).
            var ajena = await cancelar.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(999999));
            Assert.True(ajena.IsFailure);
            Assert.Equal(ErrorCode.EmparejamientoNoEncontrado, ajena.Error!.Value.Code);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(
                db,
                idsSolicitudes: idSolicitud is null ? null : [idSolicitud.Value],
                idsUsuarios: [idUsuario],
                idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Dos_solicitudes_compatibles_generan_emparejamiento_partida_y_participantes()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var suf = PruebasDatos.SufijoUnico();
        var idA = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-a-{suf}@correo.dev");
        var idB = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-b-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        var solicitarA = CrearSolicitar(scope, idA);
        var solicitarB = CrearSolicitar(scope, idB);
        int? idSolicitudA = null;
        int? idSolicitudB = null;
        int? idPartida = null;
        try
        {
            // A solicita primero: no hay oponente, queda pendiente.
            var solA = await solicitarA.EjecutarAsync(new SolicitarEmparejamientoCommand(1, 1, idConfig));
            Assert.True(solA.IsSuccess);
            idSolicitudA = solA.Value!.Solicitud.IdSolicitud;
            Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, solA.Value.Solicitud.Estado);

            // B solicita: el cruce encuentra la solicitud pendiente de A.
            var solB = await solicitarB.EjecutarAsync(new SolicitarEmparejamientoCommand(1, 1, idConfig));
            Assert.True(solB.IsSuccess);
            idSolicitudB = solB.Value!.Solicitud.IdSolicitud;
            Assert.Equal(EstadoSolicitudEmparejamiento.Emparejada, solB.Value.Solicitud.Estado);
            Assert.NotNull(solB.Value.Emparejamiento);
            idPartida = solB.Value.Emparejamiento!.IdPartida;
            Assert.Equal(idA, solB.Value.Emparejamiento.IdOponente);
            Assert.Equal(Color.Black, solB.Value.Emparejamiento.ColorDelUsuario);

            // Estado persistido completo: solicitudes emparejadas, una sola partida
            // en curso, dos participantes con colores distintos y el Emparejamiento
            // relacionado con la partida.
            var solicitudes = await db.SolicitudesEmparejamiento
                .Where(s => s.Id == idSolicitudA || s.Id == idSolicitudB)
                .ToListAsync();
            Assert.Equal(2, solicitudes.Count);
            Assert.All(solicitudes, s =>
            {
                Assert.Equal((int)EstadoSolicitudEmparejamiento.Emparejada, s.IdEstadoSolicitudEmparejamiento);
                Assert.NotNull(s.FechaAtencion);
            });

            var partida = await db.Partidas.Include(p => p.ParticipantePartida).FirstAsync(p => p.Id == idPartida);
            Assert.Equal((int)EstadoPartida.EnCurso, partida.IdEstadoPartida);
            Assert.Equal(2, partida.ParticipantePartida.Count);
            var colores = partida.ParticipantePartida.OrderBy(p => p.IdColorPieza).Select(p => p.IdColorPieza).ToArray();
            Assert.Equal([1, 2], colores);
            Assert.Single(partida.ParticipantePartida, p => p.IdUsuario == idA);
            Assert.Single(partida.ParticipantePartida, p => p.IdUsuario == idB);

            var emparejamiento = await db.Emparejamientos.FirstAsync(e => e.IdPartida == idPartida);
            // Id1 = solicitud que disparó el cruce (la de B); Id2 = candidata (la de A).
            Assert.Equal(idSolicitudB, emparejamiento.IdSolicitudEmparejamiento1);
            Assert.Equal(idSolicitudA, emparejamiento.IdSolicitudEmparejamiento2);

            // La consulta de estado expone la partida a ambos jugadores.
            var consulta = new ConsultarEstadoEmparejamiento(
                scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>(),
                new FakeCurrentUser(idA));
            var estadoA = await consulta.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(idSolicitudA.Value));
            Assert.True(estadoA.IsSuccess);
            Assert.Equal(idPartida, estadoA.Value!.IdPartida);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(
                db,
                idPartida,
                idsSolicitudes: idSolicitudA is null || idSolicitudB is null
                    ? null
                    : [idSolicitudA.Value, idSolicitudB.Value],
                idsUsuarios: [idA, idB],
                idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task La_solicitud_mas_antigua_es_la_candidata_con_varias_compatibles()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var emparejamientoRepo = scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>();
        var suf = PruebasDatos.SufijoUnico();
        var idA = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-a-{suf}@correo.dev");
        var idB = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-b-{suf}@correo.dev");
        var idC = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-c-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        var basefecha = DateTime.UtcNow.AddMinutes(-30);
        int idSolicitudA = 0;
        int idSolicitudB = 0;
        int idSolicitudC = 0;
        int? idPartida = null;
        try
        {
            // Tres pendientes compatibles con fechas controladas: A la más antigua.
            idSolicitudA = await emparejamientoRepo.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                0, idA, 1, 1, idConfig, EstadoSolicitudEmparejamiento.Pendiente, basefecha.AddMinutes(-10), null));
            idSolicitudB = await emparejamientoRepo.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                0, idB, 1, 1, idConfig, EstadoSolicitudEmparejamiento.Pendiente, basefecha.AddMinutes(-5), null));
            idSolicitudC = await emparejamientoRepo.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                0, idC, 1, 1, idConfig, EstadoSolicitudEmparejamiento.Pendiente, basefecha.AddMinutes(-1), null));

            // El cruce de C debe elegir a A (más antigua), no a B.
            var cruce = await CrearEmparejar(scope).EjecutarAsync(idSolicitudC);
            Assert.True(cruce.IsSuccess);
            Assert.Equal(idA, cruce.Value!.IdOponente);
            idPartida = cruce.Value.IdPartida;

            var emparejamiento = await db.Emparejamientos.FirstAsync(e => e.IdPartida == idPartida);
            // Id1 = solicitud cruceada (C); Id2 = candidata más antigua (A).
            Assert.Equal(idSolicitudC, emparejamiento.IdSolicitudEmparejamiento1);
            Assert.Equal(idSolicitudA, emparejamiento.IdSolicitudEmparejamiento2);

            var estadoA = await db.SolicitudesEmparejamiento.FirstAsync(s => s.Id == idSolicitudA);
            var estadoB = await db.SolicitudesEmparejamiento.FirstAsync(s => s.Id == idSolicitudB);
            Assert.Equal((int)EstadoSolicitudEmparejamiento.Emparejada, estadoA.IdEstadoSolicitudEmparejamiento);
            Assert.Equal((int)EstadoSolicitudEmparejamiento.Pendiente, estadoB.IdEstadoSolicitudEmparejamiento);

            // A juega con blancas (fue la primera en solicitar).
            var blanco = await db.ParticipantesPartida.FirstAsync(p => p.IdPartida == idPartida && p.IdColorPieza == 1);
            Assert.Equal(idA, blanco.IdUsuario);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(
                db,
                idPartida,
                idsSolicitudes: [idSolicitudA, idSolicitudB, idSolicitudC],
                idsUsuarios: [idA, idB, idC],
                idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Si_falla_una_escritura_del_cruce_se_revierte_todo()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var emparejamientoRepo = scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>();
        var suf = PruebasDatos.SufijoUnico();
        var idA = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-a-{suf}@correo.dev");
        var idB = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-b-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        int idSolicitudA = 0;
        int idSolicitudB = 0;
        try
        {
            idSolicitudA = await emparejamientoRepo.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                0, idA, 1, 1, idConfig, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow.AddMinutes(-5), null));
            idSolicitudB = await emparejamientoRepo.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                0, idB, 1, 1, idConfig, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow.AddMinutes(-2), null));

            // Repositorio que falla al insertar el Emparejamiento: simula un error
            // de infraestructura tras crear la partida y los participantes.
            var queFalla = new EmparejamientoQueFallaEnInsercion(emparejamientoRepo);
            var matchmaker = CrearEmparejar(scope, queFalla);

            await Assert.ThrowsAsync<EmparejamientoFalloSimuladoException>(
                () => matchmaker.EjecutarAsync(idSolicitudB));

            // La transacción revirtió TODO: sin partidas, sin emparejamientos y
            // ambas solicitudes siguen pendientes.
            Assert.Equal(0, await db.Partidas.Where(p => p.IdConfiguracionPartida == idConfig).CountAsync());
            Assert.Equal(0, await db.Emparejamientos
                .Where(e => e.IdSolicitudEmparejamiento1 == idSolicitudA || e.IdSolicitudEmparejamiento2 == idSolicitudA
                    || e.IdSolicitudEmparejamiento1 == idSolicitudB || e.IdSolicitudEmparejamiento2 == idSolicitudB)
                .CountAsync());
            var solicitudes = await db.SolicitudesEmparejamiento
                .Where(s => s.Id == idSolicitudA || s.Id == idSolicitudB)
                .ToListAsync();
            Assert.All(solicitudes, s =>
            {
                Assert.Equal((int)EstadoSolicitudEmparejamiento.Pendiente, s.IdEstadoSolicitudEmparejamiento);
                Assert.Null(s.FechaAtencion);
            });
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(
                db,
                idsSolicitudes: [idSolicitudA, idSolicitudB],
                idsUsuarios: [idA, idB],
                idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Dos_intentos_concurrentes_no_consumen_dos_veces_la_misma_solicitud()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var suf = PruebasDatos.SufijoUnico();
        var idA = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-a-{suf}@correo.dev");
        var idB = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-b-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        int idSolicitudA = 0;
        int idSolicitudB = 0;
        int? idPartida = null;
        try
        {
            // Dos solicitudes pendientes reales (sin cruce previo).
            using (var siembra = _fixture.CrearScope())
            {
                var repos = siembra.ServiceProvider.GetRequiredService<IEmparejamientoRepository>();
                idSolicitudA = await repos.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                    0, idA, 1, 1, idConfig, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow.AddMinutes(-4), null));
                idSolicitudB = await repos.AgregarSolicitudAsync(new SolicitudEmparejamientoDatos(
                    0, idB, 1, 1, idConfig, EstadoSolicitudEmparejamiento.Pendiente, DateTime.UtcNow.AddMinutes(-2), null));
            }

            // Dos contextos/DbContexts independientes intentan consumir la MISMA
            // solicitud (la A) de forma simultánea.
            using var alcanceUno = _fixture.CrearScope();
            using var alcanceDos = _fixture.CrearScope();
            var intentoUno = CrearEmparejar(alcanceUno).EjecutarAsync(idSolicitudA);
            var intentoDos = CrearEmparejar(alcanceDos).EjecutarAsync(idSolicitudA);
            var resultados = await Task.WhenAll(intentoUno, intentoDos);

            // Exactamente UN cruce exitoso; el otro observa la solicitud ya procesada.
            var exitosos = resultados.Where(r => r.IsSuccess && r.Value!.OponenteEncontrado).ToArray();
            var yaAtendidos = resultados.Where(r => r.IsFailure && r.Error!.Value.Code == ErrorCode.SolicitudYaAtendida).ToArray();
            Assert.Single(exitosos);
            Assert.Single(yaAtendidos);
            idPartida = exitosos[0].Value!.IdPartida;
            Assert.Equal(idB, exitosos[0].Value!.IdOponente);

            // En la BD solo existe una partida y un emparejamiento para el par (delimitados
            // por esta configuración/solicitudes; las filas ajenas no afectan).
            Assert.Equal(1, await db.Partidas.Where(p => p.IdConfiguracionPartida == idConfig).CountAsync());
            Assert.Equal(1, await db.Emparejamientos
                .Where(e => e.IdSolicitudEmparejamiento1 == idSolicitudA || e.IdSolicitudEmparejamiento2 == idSolicitudA)
                .CountAsync());
            var solicitudes = await db.SolicitudesEmparejamiento
                .Where(s => s.Id == idSolicitudA || s.Id == idSolicitudB)
                .ToListAsync();
            Assert.Equal(2, solicitudes.Count(s => s.IdEstadoSolicitudEmparejamiento == (int)EstadoSolicitudEmparejamiento.Emparejada));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(
                db,
                idPartida,
                idsSolicitudes: [idSolicitudA, idSolicitudB],
                idsUsuarios: [idA, idB],
                idsConfiguraciones: [idConfig]);
        }
    }
}

/// <summary>Excepción que simula un fallo de infraestructura al insertar el emparejamiento.</summary>
public sealed class EmparejamientoFalloSimuladoException : Exception;

/// <summary>
/// Decorador de <see cref="IEmparejamientoRepository"/> que falla deliberadamente
/// al insertar el Emparejamiento (para verificar que la transacción revierte la
/// partida y los participantes ya creados).
/// </summary>
internal sealed class EmparejamientoQueFallaEnInsercion : IEmparejamientoRepository
{
    private readonly IEmparejamientoRepository _inner;

    public EmparejamientoQueFallaEnInsercion(IEmparejamientoRepository inner) => _inner = inner;

    public Task<SolicitudEmparejamientoDatos?> BuscarSolicitudPendienteAsync(int idUsuario, CancellationToken ct = default) =>
        _inner.BuscarSolicitudPendienteAsync(idUsuario, ct);

    public Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudAsync(int idSolicitud, CancellationToken ct = default) =>
        _inner.ObtenerSolicitudAsync(idSolicitud, ct);

    public Task<SolicitudEmparejamientoDatos?> BuscarUltimaSolicitudAsync(int idUsuario, CancellationToken ct = default) =>
        _inner.BuscarUltimaSolicitudAsync(idUsuario, ct);

    public Task<int> AgregarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default) =>
        _inner.AgregarSolicitudAsync(solicitud, ct);

    public Task ActualizarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default) =>
        _inner.ActualizarSolicitudAsync(solicitud, ct);

    public Task<EmparejamientoDatos?> BuscarEmparejamientoPorSolicitudAsync(int idSolicitud, CancellationToken ct = default) =>
        _inner.BuscarEmparejamientoPorSolicitudAsync(idSolicitud, ct);

    public Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudParaEmparejarAsync(int idSolicitud, CancellationToken ct = default) =>
        _inner.ObtenerSolicitudParaEmparejarAsync(idSolicitud, ct);

    public Task<SolicitudEmparejamientoDatos?> BuscarSolicitudCompatiblePendienteAsync(
        int idSolicitud, int idUsuario, int idTipoPartida, int idModalidadPartida, int idConfiguracionPartida, CancellationToken ct = default) =>
        _inner.BuscarSolicitudCompatiblePendienteAsync(
            idSolicitud, idUsuario, idTipoPartida, idModalidadPartida, idConfiguracionPartida, ct);

    public Task<bool> ParametrosPartidaValidosAsync(
        int idTipoPartida, int idModalidadPartida, int idConfiguracionPartida, CancellationToken ct = default) =>
        _inner.ParametrosPartidaValidosAsync(idTipoPartida, idModalidadPartida, idConfiguracionPartida, ct);

    public Task AgregarEmparejamientoAsync(EmparejamientoNuevoDatos emparejamiento, CancellationToken ct = default) =>
        throw new EmparejamientoFalloSimuladoException();
}