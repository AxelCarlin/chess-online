using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

[Collection("Postgres")]
public class IntegracionEmparejamientoTests
{
    private readonly FixturePostgres _fixture;

    public IntegracionEmparejamientoTests(FixturePostgres fixture) => _fixture = fixture;

    [Fact]
    public async Task Solicitud_pendiente_no_duplica_y_se_cancela()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var emparejamientoRepo = scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>();

        var correo = $"emp-{PruebasDatos.SufijoUnico()}@correo.dev";
        var idUsuario = await PruebasDatos.CrearUsuarioAsync(db, correo);
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        var solicitar = new SolicitarEmparejamiento(emparejamientoRepo, usuarios);
        int? idSolicitud = null;
        try
        {
            var primera = await solicitar.EjecutarAsync(
                new SolicitarEmparejamientoCommand(idUsuario, 1, 1, idConfig));
            Assert.True(primera.IsSuccess);
            idSolicitud = primera.Value!.IdSolicitud;
            Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, primera.Value.Estado);

            // Mientras exista una pendiente, no se permite otra.
            var duplicada = await solicitar.EjecutarAsync(
                new SolicitarEmparejamientoCommand(idUsuario, 1, 1, idConfig));
            Assert.True(duplicada.IsFailure);
            Assert.Equal(ErrorCode.SolicitudDuplicada, duplicada.Error!.Value.Code);

            // Estado antes de cancelar: pendiente sin partida.
            var consulta = new ConsultarEstadoEmparejamiento(emparejamientoRepo);
            var antes = await consulta.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(idSolicitud.Value, idUsuario));
            Assert.True(antes.IsSuccess);
            Assert.Equal(EstadoSolicitudEmparejamiento.Pendiente, antes.Value!.Estado);
            Assert.Null(antes.Value.IdPartida);

            // Cancelar la solicitud persistida.
            var cancelacion = new CancelarSolicitudEmparejamiento(emparejamientoRepo);
            var cancelada = await cancelacion.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(idSolicitud.Value, idUsuario));
            Assert.True(cancelada.IsSuccess);

            var despues = await consulta.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(idSolicitud.Value, idUsuario));
            Assert.True(despues.IsSuccess);
            Assert.Equal(EstadoSolicitudEmparejamiento.Cancelada, despues.Value!.Estado);
            Assert.NotNull(despues.Value.FechaAtencion);
            Assert.Null(despues.Value.IdPartida);

            // Una solicitud ajena se trata como inexistente.
            var ajena = await cancelacion.EjecutarAsync(
                new CancelarSolicitudEmparejamientoCommand(idSolicitud.Value, idUsuario + 999));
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
    public async Task Solicitud_emparejada_expone_la_partida_resultante()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var emparejamientoRepo = scope.ServiceProvider.GetRequiredService<IEmparejamientoRepository>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();

        var suf = PruebasDatos.SufijoUnico();
        var idA = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-a-{suf}@correo.dev");
        var idB = await PruebasDatos.CrearUsuarioAsync(db, $"jugador-b-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        // Partida entre ambos (lo que el futuro motor de emparejamiento haría
        // con las solicitudes cruzadas) y dos solicitudes pendientes.
        var creada = await new CrearPartida(partidas, usuarios, transaccion)
            .EjecutarAsync(new CrearPartidaCommand(idA, idB, 1, 1, idConfig, 1));
        Assert.True(creada.IsSuccess);
        var idPartida = creada.Value!.IdPartida;

        var solicitar = new SolicitarEmparejamiento(emparejamientoRepo, usuarios);
        var solA = await solicitar.EjecutarAsync(new SolicitarEmparejamientoCommand(idA, 1, 1, idConfig));
        var solB = await solicitar.EjecutarAsync(new SolicitarEmparejamientoCommand(idB, 1, 1, idConfig));
        var idSolicitudA = solA.Value!.IdSolicitud;
        var idSolicitudB = solB.Value!.IdSolicitud;

        try
        {
            // El cruce (componente futuro) marca ambas como emparejadas y crea
            // el Emparejamiento que las une con la partida.
            await emparejamientoRepo.ActualizarSolicitudAsync(
                (await emparejamientoRepo.ObtenerSolicitudAsync(idSolicitudA))! with
                {
                    Estado = EstadoSolicitudEmparejamiento.Emparejada,
                    FechaAtencion = DateTime.UtcNow,
                });
            await emparejamientoRepo.ActualizarSolicitudAsync(
                (await emparejamientoRepo.ObtenerSolicitudAsync(idSolicitudB))! with
                {
                    Estado = EstadoSolicitudEmparejamiento.Emparejada,
                    FechaAtencion = DateTime.UtcNow,
                });

            db.Emparejamientos.Add(new EmparejamientoEntity
            {
                IdSolicitudEmparejamiento1 = idSolicitudA,
                IdSolicitudEmparejamiento2 = idSolicitudB,
                IdPartida = idPartida,
                IdUsuarioCrea = 1,
                FechaEmparejamiento = DateTime.UtcNow,
                FechaCreacion = DateTime.UtcNow,
                Estatus = 1,
            });
            await db.SaveChangesAsync();

            // El cliente de A consulta y obtiene la partida a la que jugar.
            var consulta = new ConsultarEstadoEmparejamiento(emparejamientoRepo);
            var estado = await consulta.EjecutarAsync(new ConsultarEstadoEmparejamientoCommand(idSolicitudA, idA));
            Assert.True(estado.IsSuccess);
            Assert.Equal(EstadoSolicitudEmparejamiento.Emparejada, estado.Value!.Estado);
            Assert.Equal(idPartida, estado.Value.IdPartida);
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