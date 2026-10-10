using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.CasosDeUso.Estadisticas;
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

    // Ids de los logros sembrados (Fase 18, T18.1) usados por las aserciones.
    private const int LogroJugarPrimera = 1;
    private const int LogroJugarDiez = 2;
    private const int LogroGanarPrimera = 3;
    private const int LogroRachaTres = 5;
    private const int LogroRachaCinco = 6;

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

    [Fact]
    public async Task La_liquidacion_proyecta_estadisticas_y_no_recontabiliza_al_repetir()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var estadisticas = scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);

        try
        {
            var liquidacion = LiquidacionDe(scope);
            var finalizador = new FinalizarPartida(
                scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
                scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>(),
                liquidacion);

            var fin = await finalizador.EjecutarAsync(new FinalizarPartidaCommand(
                idPartida, ResultadoPartida.VictoriaBlancas, MotivoFinalizacionPartida.Tablas, null));
            Assert.True(fin.IsSuccess);

            var ganador = await estadisticas.ObtenerEstadisticasUsuarioAsync(idBlanco);
            var perdedor = await estadisticas.ObtenerEstadisticasUsuarioAsync(idNegro);

            Assert.NotNull(ganador);
            Assert.Equal(1, ganador!.TotalPartidas);
            Assert.Equal(1, ganador.PartidasGanadas);
            Assert.Equal(0, ganador.PartidasPerdidas);
            Assert.Equal(1216, ganador.PuntuacionTotal);
            Assert.NotNull(ganador.UltimaPartida);

            Assert.NotNull(perdedor);
            Assert.Equal(1, perdedor!.TotalPartidas);
            Assert.Equal(0, perdedor.PartidasGanadas);
            Assert.Equal(1, perdedor.PartidasPerdidas);
            Assert.Equal(1184, perdedor.PuntuacionTotal);

            // Reintento idempotente: la proyección no se vuelve a contabilizar.
            var repetido = await liquidacion.EjecutarAsync(idPartida);
            Assert.True(repetido.IsSuccess);
            var ganadorTrasRepetir = await estadisticas.ObtenerEstadisticasUsuarioAsync(idBlanco);
            Assert.Equal(1, ganadorTrasRepetir!.TotalPartidas);
            Assert.Equal(1, ganadorTrasRepetir.PartidasGanadas);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Usuario_sin_partidas_devuelve_estadisticas_en_cero()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var estadisticas = scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>();
        var idUsuario = await PruebasDatos.CrearUsuarioAsync(
            db, $"sinpartidas-{PruebasDatos.SufijoUnico()}@test.local");

        try
        {
            var stats = await estadisticas.ObtenerEstadisticasUsuarioAsync(idUsuario);

            Assert.NotNull(stats);
            Assert.Equal(0, stats!.TotalPartidas);
            Assert.Equal(0, stats.PartidasGanadas);
            Assert.Equal(0, stats.PartidasEmpatadas);
            Assert.Equal(0, stats.PartidasPerdidas);
            Assert.Equal(0, stats.PuntuacionTotal);
            Assert.Null(stats.UltimaPartida);
            Assert.Empty(stats.Logros);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idUsuario]);
        }
    }

    [Fact]
    public async Task Usuario_inexistente_no_tiene_estadisticas()
    {
        using var scope = _fixture.CrearScope();
        var estadisticas = scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>();

        var stats = await estadisticas.ObtenerEstadisticasUsuarioAsync(int.MaxValue);

        Assert.Null(stats);
    }

    [Fact]
    public async Task El_ranking_ordena_por_puntuacion_y_numera_posiciones()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var estadisticas = scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>();
        var sufijo = PruebasDatos.SufijoUnico();
        var idAlto = await PruebasDatos.CrearUsuarioAsync(db, $"alto-{sufijo}@test.local");
        var idBajo = await PruebasDatos.CrearUsuarioAsync(db, $"bajo-{sufijo}@test.local");

        // Ratings altos para que ambos encabecen el ranking de forma determinista.
        db.ClasificacionesUsuario.AddRange(
            new ClasificacionUsuarioEntity
            {
                IdUsuario = idAlto, IdSistemaClasificacion = 1, Puntuacion = 2_000_000_001,
                FechaCreacion = DateTime.UtcNow, Estatus = 1, IdUsuarioCrea = 1,
            },
            new ClasificacionUsuarioEntity
            {
                IdUsuario = idBajo, IdSistemaClasificacion = 1, Puntuacion = 2_000_000_000,
                FechaCreacion = DateTime.UtcNow, Estatus = 1, IdUsuarioCrea = 1,
            });
        await db.SaveChangesAsync();

        try
        {
            var (items, total) = await estadisticas.ObtenerRankingCategoriaAsync("elo", page: 1, pageSize: 100);

            Assert.True(total >= 2);
            var alto = items.Single(i => i.IdUsuario == idAlto);
            var bajo = items.Single(i => i.IdUsuario == idBajo);
            Assert.True(alto.Posicion < bajo.Posicion);
            Assert.Equal(alto.Posicion + 1, bajo.Posicion);

            // La posición es 1-based y el item en esa posición es el esperado.
            Assert.Equal(alto.IdUsuario, items[alto.Posicion - 1].IdUsuario);
            Assert.NotNull(alto.NombreUsuario);

            // page/pageSize se normalizan (0 → 1/20) y el tipo desconocido no inventa datos.
            var (normalizado, _) = await estadisticas.ObtenerRankingCategoriaAsync("elo", page: 0, pageSize: 0);
            Assert.True(normalizado.Count <= 20);

            var (desconocido, totalDesconocido) = await estadisticas.ObtenerRankingCategoriaAsync("blitz", page: 1, pageSize: 20);
            Assert.Empty(desconocido);
            Assert.Equal(0, totalDesconocido);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idAlto, idBajo]);
        }
    }

    // ---------------------------------------------------------------------
    // Fase 18 (T18.6): logros y rachas.
    // ---------------------------------------------------------------------

    [Fact]
    public async Task Los_logros_avanzan_su_progreso_y_solo_se_desbloquean_una_vez()
    {
        using var setup = _fixture.CrearScope();
        var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
        var sufijo = PruebasDatos.SufijoUnico();
        var idJugador = await PruebasDatos.CrearUsuarioAsync(db, $"logro-jugador-{sufijo}@test.local");
        var idRival = await PruebasDatos.CrearUsuarioAsync(db, $"logro-rival-{sufijo}@test.local");
        var jugadas = new List<(int IdPartida, int IdConfiguracion)>();
        var fechaPrimerDesbloqueo = default(DateTime);

        try
        {
            // Primera victoria: desbloquea «Jugar la primera partida» y
            // «Ganar la primera partida» (ambas con Meta 1).
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));

            using (var trasPrimera = _fixture.CrearScope())
            {
                var db1 = trasPrimera.ServiceProvider.GetRequiredService<ChessDbContext>();
                var primera = await db1.LogrosUsuario.SingleAsync(lu =>
                    lu.IdUsuario == idJugador && lu.IdLogro == LogroGanarPrimera);
                Assert.Equal(1, primera.Progreso);
                Assert.NotNull(primera.FechaObtencion);
                fechaPrimerDesbloqueo = primera.FechaObtencion!.Value;
            }

            // Segunda victoria: el progreso avanza, pero el desbloqueo no se
            // registra dos veces y «Jugar 10 partidas» sigue pendiente.
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));

            using var verificacion = _fixture.CrearScope();
            var dbv = verificacion.ServiceProvider.GetRequiredService<ChessDbContext>();
            var logros = await dbv.LogrosUsuario
                .Where(lu => lu.IdUsuario == idJugador)
                .ToListAsync();

            var ganarPrimera = logros.Single(lu => lu.IdLogro == LogroGanarPrimera);
            Assert.Equal(2, ganarPrimera.Progreso);
            Assert.Equal(fechaPrimerDesbloqueo, ganarPrimera.FechaObtencion!.Value);
            Assert.Single(logros, lu => lu.IdLogro == LogroGanarPrimera);

            var jugarPrimera = logros.Single(lu => lu.IdLogro == LogroJugarPrimera);
            Assert.Equal(2, jugarPrimera.Progreso);
            Assert.NotNull(jugarPrimera.FechaObtencion);

            var jugarDiez = logros.Single(lu => lu.IdLogro == LogroJugarDiez);
            Assert.Equal(2, jugarDiez.Progreso);
            Assert.Null(jugarDiez.FechaObtencion);
        }
        finally
        {
            await LimpiarJugadasAsync(db, jugadas, [idJugador, idRival]);
        }
    }

    [Fact]
    public async Task La_racha_de_victorias_se_corta_con_tablas_y_se_reinicia()
    {
        using var setup = _fixture.CrearScope();
        var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
        var sufijo = PruebasDatos.SufijoUnico();
        var idJugador = await PruebasDatos.CrearUsuarioAsync(db, $"racha-jugador-{sufijo}@test.local");
        var idRival = await PruebasDatos.CrearUsuarioAsync(db, $"racha-rival-{sufijo}@test.local");
        var jugadas = new List<(int IdPartida, int IdConfiguracion)>();

        try
        {
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));
            await AssertRachaAsync(idJugador, valorActual: 2, valorMaximo: 2);

            // Unas tablas cortan la racha igual que una derrota.
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.Tablas));
            await AssertRachaAsync(idJugador, valorActual: 0, valorMaximo: 2);

            // Ganar de nuevo reinicia el contador actual sin perder el máximo.
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));
            await AssertRachaAsync(idJugador, valorActual: 1, valorMaximo: 2);
        }
        finally
        {
            await LimpiarJugadasAsync(db, jugadas, [idJugador, idRival]);
        }
    }

    [Fact]
    public async Task La_racha_maxima_se_conserva_y_desbloquea_su_logro()
    {
        using var setup = _fixture.CrearScope();
        var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
        var sufijo = PruebasDatos.SufijoUnico();
        var idJugador = await PruebasDatos.CrearUsuarioAsync(db, $"maxracha-jugador-{sufijo}@test.local");
        var idRival = await PruebasDatos.CrearUsuarioAsync(db, $"maxracha-rival-{sufijo}@test.local");
        var jugadas = new List<(int IdPartida, int IdConfiguracion)>();
        var fechaDesbloqueoRacha = default(DateTime);

        try
        {
            // Tres victorias consecutivas: desbloquea «Ganar 3 partidas
            // consecutivas» (Meta 3) pero no «Ganar 5» (Meta 5).
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaBlancas));
            await AssertRachaAsync(idJugador, valorActual: 3, valorMaximo: 3);

            using (var trasTres = _fixture.CrearScope())
            {
                var db3 = trasTres.ServiceProvider.GetRequiredService<ChessDbContext>();
                var logroTres = await db3.LogrosUsuario.SingleAsync(lu =>
                    lu.IdUsuario == idJugador && lu.IdLogro == LogroRachaTres);
                Assert.Equal(3, logroTres.Progreso);
                Assert.NotNull(logroTres.FechaObtencion);
                fechaDesbloqueoRacha = logroTres.FechaObtencion!.Value;

                var logroCinco = await db3.LogrosUsuario.SingleAsync(lu =>
                    lu.IdUsuario == idJugador && lu.IdLogro == LogroRachaCinco);
                Assert.Equal(3, logroCinco.Progreso);
                Assert.Null(logroCinco.FechaObtencion);
            }

            // La derrota reinicia la racha actual pero conserva el máximo y el
            // logro de racha ya desbloqueado.
            jugadas.Add(await JugarAsync(idJugador, idRival, ResultadoPartida.VictoriaNegras));
            await AssertRachaAsync(idJugador, valorActual: 0, valorMaximo: 3);

            using var verificacion = _fixture.CrearScope();
            var dbv = verificacion.ServiceProvider.GetRequiredService<ChessDbContext>();
            var logroTresFinal = await dbv.LogrosUsuario.SingleAsync(lu =>
                lu.IdUsuario == idJugador && lu.IdLogro == LogroRachaTres);
            Assert.Equal(3, logroTresFinal.Progreso);
            Assert.Equal(fechaDesbloqueoRacha, logroTresFinal.FechaObtencion!.Value);
        }
        finally
        {
            await LimpiarJugadasAsync(db, jugadas, [idJugador, idRival]);
        }
    }

    /// <summary>
    /// Crea y finaliza (con la ruta real de finalización y su liquidación) una
    /// partida entre los dos jugadores indicados, con su configuración.
    /// </summary>
    private async Task<(int IdPartida, int IdConfiguracion)> JugarAsync(
        int idBlanco,
        int idNegro,
        ResultadoPartida resultado)
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
        var idConfiguracion = await PruebasDatos.CrearConfiguracionAsync(db);

        var creador = new CrearPartida(
            partidas,
            scope.ServiceProvider.GetRequiredService<IUsuarioRepository>(),
            transaccion);
        var creada = await creador.EjecutarAsync(
            new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfiguracion, 1));
        if (creada.IsFailure)
        {
            throw new InvalidOperationException(creada.Error!.Value.Message);
        }

        var finalizador = new FinalizarPartida(partidas, transaccion, LiquidacionDe(scope));
        var fin = await finalizador.EjecutarAsync(new FinalizarPartidaCommand(
            creada.Value!.IdPartida, resultado, MotivoFinalizacionPartida.Tablas, null));
        if (fin.IsFailure)
        {
            throw new InvalidOperationException(fin.Error!.Value.Message);
        }

        return (creada.Value.IdPartida, idConfiguracion);
    }

    private async Task AssertRachaAsync(int idUsuario, int valorActual, int valorMaximo)
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var racha = await db.RachasUsuario.SingleAsync(r =>
            r.IdUsuario == idUsuario &&
            r.IdTipoRacha == (int)TipoRacha.VictoriasConsecutivas);
        Assert.Equal(valorActual, racha.ValorActual);
        Assert.Equal(valorMaximo, racha.ValorMaximo);
    }

    private static async Task LimpiarJugadasAsync(
        ChessDbContext db,
        IEnumerable<(int IdPartida, int IdConfiguracion)> jugadas,
        IEnumerable<int> idsUsuarios)
    {
        // Primero todas las partidas (cascada de participantes/movimientos),
        // después las configuraciones y por último los usuarios (FKs 1:N).
        foreach (var (idPartida, _) in jugadas)
        {
            await PruebasDatos.LimpiarAsync(db, idPartida: idPartida);
        }

        await PruebasDatos.LimpiarAsync(
            db,
            idsUsuarios: idsUsuarios,
            idsConfiguraciones: jugadas.Select(j => j.IdConfiguracion));
    }

    private static LiquidarPartidaFin LiquidacionDe(IServiceScope scope) => new(
        new ActualizarClasificacionPartida(
            scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
            scope.ServiceProvider.GetRequiredService<IClasificacionRepository>()),
        new ActualizarEstadisticasPartida(
            scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
            scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>()),
        new ActualizarRachasYLogrosPartida(
            scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
            scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>(),
            new DesbloquearLogro(scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>())),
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