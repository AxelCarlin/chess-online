using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Application.Clasificacion;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

/// <summary>
/// Integración de la liquidación Elo contra PostgreSQL real (Fase 16, T16.7):
/// el punto único <see cref="LiquidarPartidaFin"/> actualiza
/// ClasificacionUsuario y escribe HistorialClasificacion desde las rutas de
/// finalización reales, de forma idempotente y serializable.
/// </summary>
[Collection("Postgres")]
public class IntegracionClasificacionTests
{
    private const string DespuesG4 = "rnbqkbnr/pppp1ppp/8/4p3/6P1/5P2/PPPPP2P/RNBQKBNR b KQkq g3 0 2";
    private const string MatePastorFinal = "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3";

    private readonly FixturePostgres _fixture;

    public IntegracionClasificacionTests(FixturePostgres fixture) => _fixture = fixture;

    [Fact]
    public async Task Finalizar_partida_adjudicada_liquida_elo_y_escribe_historial()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);

        try
        {
            var liquidacion = LiquidacionDe(scope);
            var finalizador = new FinalizarPartida(
                scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
                scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>(),
                liquidacion);

            var resultado = await finalizador.EjecutarAsync(new FinalizarPartidaCommand(
                idPartida, ResultadoPartida.VictoriaBlancas, MotivoFinalizacionPartida.Tablas, null));

            Assert.True(resultado.IsSuccess);
            await VerificarLiquidacionAsync(db, idPartida, idBlanco, idNegro, esperadoBlancas: 1216, esperadoNegras: 1184);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Abandono_de_blancas_liquida_elo_con_victoria_de_negras()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);

        try
        {
            var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
            var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
            var abandono = new AbandonarPartida(partidas, null, transaccion, null, LiquidacionDe(scope));

            var resultado = await abandono.EjecutarAsync(new AbandonarPartidaCommand(idPartida, idBlanco));

            Assert.True(resultado.IsSuccess);
            await VerificarLiquidacionAsync(db, idPartida, idBlanco, idNegro, esperadoBlancas: 1184, esperadoNegras: 1216);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Mate_por_tablero_con_liquidacion_actualiza_elo()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);

        try
        {
            var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
            var movimientos = scope.ServiceProvider.GetRequiredService<IMovimientoRepository>();
            var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
            var caso = new RealizarMovimiento(partidas, movimientos, transaccion, null, LiquidacionDe(scope));

            var f3 = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idBlanco, "f2", "f3"));
            var e5 = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idNegro, "e7", "e5"));
            var g4 = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idBlanco, "g2", "g4"));
            Assert.All(new[] { f3, e5, g4 }, r => Assert.True(r.IsSuccess));
            Assert.Equal(DespuesG4, g4.Value!.PartidaEstado.Fen);

            var mate = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idNegro, "d8", "h4"));
            Assert.True(mate.IsSuccess);
            Assert.Equal(MatePastorFinal, mate.Value!.PartidaEstado.Fen);
            Assert.Equal(ResultadoPartida.VictoriaNegras, mate.Value.PartidaEstado.Resultado);

            await VerificarLiquidacionAsync(db, idPartida, idBlanco, idNegro, esperadoBlancas: 1184, esperadoNegras: 1216);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Tiempo_agotado_con_liquidacion_actualiza_elo()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope, conReloj: true);

        try
        {
            var relojBd = await db.RelojesPartida.FirstAsync(r => r.IdPartida == idPartida);
            relojBd.TiempoBlanco = 1;
            var eventoIni = await db.EventosReloj.FirstAsync(e => e.IdRelojPartida == relojBd.Id);
            eventoIni.FechaEvento = DateTime.UtcNow.AddSeconds(-30);
            await db.SaveChangesAsync();

            var finalizador = new FinalizarPartidaPorTiempo(
                scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
                scope.ServiceProvider.GetRequiredService<IMovimientoRepository>(),
                scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>(),
                scope.ServiceProvider.GetRequiredService<IRelojPartidaRepository>(),
                LiquidacionDe(scope));

            var resultado = await finalizador.EjecutarAsync(idPartida);

            Assert.True(resultado.IsSuccess);
            Assert.Equal(ResultadoPartida.VictoriaNegras, resultado.Value!.Resultado);
            await VerificarLiquidacionAsync(db, idPartida, idBlanco, idNegro, esperadoBlancas: 1184, esperadoNegras: 1216);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task La_liquidacion_es_idempotente_ante_una_segunda_invocacion()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);

        try
        {
            var liquidacion = LiquidacionDe(scope);
            var finalizador = new FinalizarPartida(
                scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
                scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>(),
                liquidacion);

            await finalizador.EjecutarAsync(new FinalizarPartidaCommand(
                idPartida, ResultadoPartida.VictoriaBlancas, MotivoFinalizacionPartida.Tablas, null));

            // Segunda invocación: no recalcula ni duplica el historial.
            var repetido = await liquidacion.EjecutarAsync(idPartida);

            Assert.True(repetido.IsSuccess);
            await VerificarLiquidacionAsync(db, idPartida, idBlanco, idNegro, esperadoBlancas: 1216, esperadoNegras: 1184);
            Assert.Equal(2, await db.HistorialesClasificacion.CountAsync(h => h.IdPartida == idPartida));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task La_liquidacion_concurrente_aplica_el_rating_una_sola_vez()
    {
        // Partida finalizada primero (VictoriaBlancas) sin liquidar.
        using var preparacion = _fixture.CrearScope();
        var db = preparacion.ServiceProvider.GetRequiredService<ChessDbContext>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(preparacion);

        try
        {
            var finalizador = new FinalizarPartida(
                preparacion.ServiceProvider.GetRequiredService<IPartidaRepository>(),
                preparacion.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>());
            var fin = await finalizador.EjecutarAsync(new FinalizarPartidaCommand(
                idPartida, ResultadoPartida.VictoriaBlancas, MotivoFinalizacionPartida.Tablas, null));
            Assert.True(fin.IsSuccess);

            // Dos transacciones independientes liquidan la misma partida a la vez:
            // el bloqueo FOR UPDATE + la idempotencia evitan la doble aplicación.
            using var alcanceUno = _fixture.CrearScope();
            using var alcanceDos = _fixture.CrearScope();
            var intentoUno = LiquidacionDe(alcanceUno).EjecutarAsync(idPartida);
            var intentoDos = LiquidacionDe(alcanceDos).EjecutarAsync(idPartida);
            var resultados = await Task.WhenAll(intentoUno, intentoDos);

            Assert.All(resultados, r => Assert.True(r.IsSuccess));
            await VerificarLiquidacionAsync(db, idPartida, idBlanco, idNegro, esperadoBlancas: 1216, esperadoNegras: 1184);
            Assert.Equal(2, await db.HistorialesClasificacion.CountAsync(h => h.IdPartida == idPartida));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    private static LiquidarPartidaFin LiquidacionDe(IServiceScope scope) => new(
        new ActualizarClasificacionPartida(
            scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
            scope.ServiceProvider.GetRequiredService<IClasificacionRepository>()),
        scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>());

    private static async Task VerificarLiquidacionAsync(
        ChessDbContext db,
        int idPartida,
        int idBlanco,
        int idNegro,
        int esperadoBlancas,
        int esperadoNegras)
    {
        var clasificaciones = await db.ClasificacionesUsuario
            .Where(c => c.IdUsuario == idBlanco || c.IdUsuario == idNegro)
            .ToListAsync();
        Assert.Equal(2, clasificaciones.Count);
        Assert.Equal(esperadoBlancas, clasificaciones.Single(c => c.IdUsuario == idBlanco).Puntuacion);
        Assert.Equal(esperadoNegras, clasificaciones.Single(c => c.IdUsuario == idNegro).Puntuacion);

        var historial = await db.HistorialesClasificacion.Where(h => h.IdPartida == idPartida).ToListAsync();
        Assert.Equal(2, historial.Count);
        Assert.Contains(historial, h =>
            h.IdUsuario == idBlanco && h.PuntuacionAnterior == 1200 && h.PuntuacionNueva == esperadoBlancas);
        Assert.Contains(historial, h =>
            h.IdUsuario == idNegro && h.PuntuacionAnterior == 1200 && h.PuntuacionNueva == esperadoNegras);
    }

    private static async Task<(int IdPartida, int IdBlanco, int IdNegro, int IdConfiguracion)>
        PrepararPartidaAsync(IServiceScope scope, bool conReloj = false)
    {
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();

        var suf = PruebasDatos.SufijoUnico();
        var idBlanco = await PruebasDatos.CrearUsuarioAsync(db, $"c-blanco-{suf}@correo.dev");
        var idNegro = await PruebasDatos.CrearUsuarioAsync(db, $"c-negro-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        var creador = conReloj
            ? new CrearPartida(partidas, usuarios, transaccion,
                scope.ServiceProvider.GetRequiredService<IRelojPartidaRepository>())
            : new CrearPartida(partidas, usuarios, transaccion);

        var creada = await creador.EjecutarAsync(new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfig, 1));
        if (creada.IsFailure)
        {
            throw new InvalidOperationException(creada.Error!.Value.Message);
        }

        return (creada.Value!.IdPartida, idBlanco, idNegro, idConfig);
    }
}