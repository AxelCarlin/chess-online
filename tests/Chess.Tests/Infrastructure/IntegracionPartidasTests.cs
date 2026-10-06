using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Historial;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

[Collection("Postgres")]
public class IntegracionPartidasTests
{
    private readonly FixturePostgres _fixture;

    public IntegracionPartidasTests(FixturePostgres fixture) => _fixture = fixture;

    // FENs validados con el motor en Fase 7 (secuencia real del mate del pastor).
    private const string DespuesE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";
    private const string MatePastorFinal = "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3";

    [Fact]
    public async Task Crear_partida_persiste_partida_participantes_y_aparece_en_historial()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();

        var suf = PruebasDatos.SufijoUnico();
        var idBlanco = await PruebasDatos.CrearUsuarioAsync(db, $"blanco-{suf}@correo.dev");
        var idNegro = await PruebasDatos.CrearUsuarioAsync(db, $"negro-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
        var caso = new CrearPartida(partidas, usuarios, transaccion);
        int? idPartida = null;
        try
        {
            var resultado = await caso.EjecutarAsync(
                new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfig, 1));

            Assert.True(resultado.IsSuccess);
            idPartida = resultado.Value!.IdPartida;
            Assert.Matches("^[0-9a-f]{8}$", resultado.Value.Codigo);
            Assert.Equal(Fen.Initial, resultado.Value.Fen);
            Assert.Equal(EstadoPartida.EnCurso, resultado.Value.Estado);

            var partida = await partidas.ObtenerPorIdAsync(idPartida.Value);
            Assert.NotNull(partida);
            Assert.Equal(EstadoPartida.EnCurso, partida!.Estado);
            Assert.Equal(resultado.Value.Codigo, partida.Codigo);

            var blanco = await partidas.ObtenerParticipanteAsync(idPartida.Value, idBlanco);
            var negro = await partidas.ObtenerParticipanteAsync(idPartida.Value, idNegro);
            Assert.Equal(Color.White, blanco!.Color);
            Assert.Equal(Color.Black, negro!.Color);

            var historial = await new ConsultarPartidasUsuario(partidas)
                .EjecutarAsync(new ConsultarPartidasUsuarioCommand(idBlanco));
            Assert.True(historial.IsSuccess);
            var partidaHistorial = Assert.Single(historial.Value!);
            Assert.Equal(idPartida.Value, partidaHistorial.IdPartida);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(
                db, idPartida,
                idsUsuarios: [idBlanco, idNegro],
                idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Movimiento_persiste_con_uci_casillas_y_fen_y_mantiene_partida_en_curso()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var movimientos = scope.ServiceProvider.GetRequiredService<IMovimientoRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();

        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);
        try
        {
            var caso = new RealizarMovimiento(partidas, movimientos, transaccion);
            var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idBlanco, "e2", "e4"));

            Assert.True(resultado.IsSuccess);
            Assert.Equal(DespuesE4, resultado.Value!.PartidaEstado.Fen);
            Assert.Equal(EstadoPartida.EnCurso, resultado.Value.PartidaEstado.Estado);
            Assert.False(resultado.Value.PartidaEstado.Terminada);

            var guardado = Assert.Single(await movimientos.ObtenerPorIdPartidaAsync(idPartida));
            Assert.Equal("e2e4", guardado.Notacion);
            Assert.Equal(DespuesE4, guardado.Fen);
            Assert.Equal("e2", guardado.CasillaOrigen);
            Assert.Equal("e4", guardado.CasillaDestino);
            Assert.Equal(Color.White, guardado.Color);
            Assert.Equal(TipoMovimiento.Normal, guardado.TipoMovimiento);

            // La reconstrucción de posición (FEN del último movimiento) también
            // funciona leyendo desde la base real.
            var ultimo = await movimientos.ObtenerUltimoAsync(idPartida);
            Assert.NotNull(ultimo);
            Assert.Equal(DespuesE4, ultimo!.Fen);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Mate_del_pastor_transita_partida_a_finalizada_con_resultado()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var movimientos = scope.ServiceProvider.GetRequiredService<IMovimientoRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();

        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);
        try
        {
            var caso = new RealizarMovimiento(partidas, movimientos, transaccion);

            // 1.f3 y 2.g4: partida sigue EN CURSO.
            var f3 = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idBlanco, "f2", "f3"));
            var e5 = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idNegro, "e7", "e5"));
            var g4 = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idBlanco, "g2", "g4"));
            Assert.All(new[] { f3, e5, g4 }, r => Assert.True(r.IsSuccess));
            Assert.Equal(EstadoPartida.EnCurso, g4.Value!.PartidaEstado.Estado);

            // 3.…Dh4#: el tablero decide fin de partida.
            var mate = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idNegro, "d8", "h4"));
            Assert.True(mate.IsSuccess);
            Assert.Equal(MatePastorFinal, mate.Value!.PartidaEstado.Fen);
            Assert.True(mate.Value.PartidaEstado.Terminada);
            Assert.Equal(EstadoPartida.Finalizada, mate.Value.PartidaEstado.Estado);
            Assert.Equal(ResultadoPartida.VictoriaNegras, mate.Value.PartidaEstado.Resultado);
            Assert.Equal(MotivoFinalizacionPartida.JaqueMate, mate.Value.PartidaEstado.Motivo);

            // La partida quedó finalizada en la base con resultado y motivo.
            var partida = await partidas.ObtenerPorIdAsync(idPartida);
            Assert.NotNull(partida);
            Assert.Equal(EstadoPartida.Finalizada, partida!.Estado);
            Assert.Equal(ResultadoPartida.VictoriaNegras, partida.Resultado);
            Assert.Equal(MotivoFinalizacionPartida.JaqueMate, partida.MotivoFinalizacion);
            Assert.NotNull(partida.FechaFin);

            // Cuatro movimientos persistidos; el FEN del último es el del mate.
            var registrados = await movimientos.ObtenerPorIdPartidaAsync(idPartida);
            Assert.Equal(4, registrados.Count);
            Assert.Equal(MatePastorFinal, registrados[^1].Fen);
            Assert.Equal("d8h4", registrados[^1].Notacion);

            // La transición EN CURSO → FINALIZADA bloquea nuevas jugadas.
            var bloqueado = await caso.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idNegro, "e7", "e6"));
            Assert.True(bloqueado.IsFailure);
            Assert.Equal(ErrorCode.PartidaTerminada, bloqueado.Error!.Value.Code);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Abandono_y_finalizacion_de_sistema_persisten_finalizada()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();

        var suf = PruebasDatos.SufijoUnico();
        var idBlanco = await PruebasDatos.CrearUsuarioAsync(db, $"blanco-{suf}@correo.dev");
        var idNegro = await PruebasDatos.CrearUsuarioAsync(db, $"negro-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);
        var creador = new CrearPartida(partidas, usuarios, transaccion);
        var creada = await creador.EjecutarAsync(new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfig, 1));
        var idPartida = creada.Value!.IdPartida;

        try
        {
            // Abandono de blancas → victoria de negras por abandono.
            var abandono = new AbandonarPartida(partidas);
            var resultado = await abandono.EjecutarAsync(new AbandonarPartidaCommand(idPartida, idBlanco));
            Assert.True(resultado.IsSuccess);

            var trasAbandono = await partidas.ObtenerPorIdAsync(idPartida);
            Assert.Equal(EstadoPartida.Finalizada, trasAbandono!.Estado);
            Assert.Equal(ResultadoPartida.VictoriaNegras, trasAbandono.Resultado);
            Assert.Equal(MotivoFinalizacionPartida.Abandono, trasAbandono.MotivoFinalizacion);

            // Un usuario que no participa no puede finalizar: se valida en una
            // partida EN CURSO (sobre la ya finalizada el caso devolvería
            // PartidaTerminada antes de comprobar al participante).
            var segunda = await creador.EjecutarAsync(new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfig, 1));
            var idSegunda = segunda.Value!.IdPartida;
            var ajeno = await PruebasDatos.CrearUsuarioAsync(db, $"ajeno-{suf}@correo.dev");
            var finalizador = new FinalizarPartida(partidas);
            try
            {
                var noParticipa = await finalizador.EjecutarAsync(new FinalizarPartidaCommand(
                    idSegunda, ResultadoPartida.Tablas, MotivoFinalizacionPartida.Tablas, ajeno));
                Assert.True(noParticipa.IsFailure);
                Assert.Equal(ErrorCode.UsuarioNoParticipante, noParticipa.Error!.Value.Code);

                // Adjudicación de sistema (IdUsuario null, p.ej. tiempo
                // agotado) sin exigir participante.
                var porTiempo = await finalizador.EjecutarAsync(new FinalizarPartidaCommand(
                    idSegunda, ResultadoPartida.Tablas, MotivoFinalizacionPartida.TiempoAgotado, null));
                Assert.True(porTiempo.IsSuccess);

                var trasTiempo = await partidas.ObtenerPorIdAsync(idSegunda);
                Assert.Equal(EstadoPartida.Finalizada, trasTiempo!.Estado);
                Assert.Equal(ResultadoPartida.Tablas, trasTiempo.Resultado);
                Assert.Equal(MotivoFinalizacionPartida.TiempoAgotado, trasTiempo.MotivoFinalizacion);
            }
            finally
            {
                await PruebasDatos.LimpiarAsync(db, idSegunda, idsUsuarios: [ajeno]);
            }
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Transaccion_revierte_el_movimiento_si_falla_la_actualizacion_de_partida()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var movimientos = scope.ServiceProvider.GetRequiredService<IMovimientoRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();

        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);
        try
        {
            // Primera escritura válida (movimiento); segunda que viola una FK de
            // la base. La transacción debe revertir ambas.
            await Assert.ThrowsAnyAsync<Exception>(() =>
                transaccion.EjecutarEnTransaccionAsync<object?>(async () =>
                {
                    await movimientos.AgregarAsync(new MovimientoDatos(
                        idPartida, 1, "e2e4", DespuesE4, idBlanco, Color.White,
                        TipoMovimiento.Normal, "e2", "e4", null));

                    await db.Database.ExecuteSqlRawAsync(
                        "UPDATE public.\"Partida\" SET \"IdEstadoPartida\" = 999 WHERE \"Id\" = {0}",
                        idPartida);
                    return null;
                }));

            // El movimiento no quedó persistido y la partida sigue intacta.
            Assert.Null(await movimientos.ObtenerUltimoAsync(idPartida));
            var partida = await partidas.ObtenerPorIdAsync(idPartida);
            Assert.NotNull(partida);
            Assert.Equal(EstadoPartida.EnCurso, partida!.Estado);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Dos_movimientos_concurrentes_no_duplican_numero_ni_corrompen()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var (idPartida, idBlanco, idNegro, idConfig) = await PrepararPartidaAsync(scope);
        try
        {
            // Dos contextos independientes intentan mover DOS jugadas distintas de
            // las blancas (mismo turno) de forma simultánea: el bloqueo FOR UPDATE
            // sobre Partida serializa el intento ganador y el otro falla limpio
            // (turno incorrecto después de observar el tablero actualizado).
            using var alcanceUno = _fixture.CrearScope();
            using var alcanceDos = _fixture.CrearScope();

            var intentoUno = CrearCasoMovimiento(alcanceUno, idBlanco);
            var intentoDos = CrearCasoMovimiento(alcanceDos, idBlanco);

            var r1 = intentoUno.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idBlanco, "e2", "e4"));
            var r2 = intentoDos.EjecutarAsync(new RealizarMovimientoCommand(idPartida, idBlanco, "e2", "e3"));
            var resultados = await Task.WhenAll(r1, r2);

            Assert.Single(resultados, r => r.IsSuccess);
            var fracaso = resultados.Single(r => r.IsFailure);
            Assert.Equal(ErrorCode.TurnoIncorrecto, fracaso.Error!.Value.Code);

            var movimientos = await db.Movimientos.Where(m => m.IdPartida == idPartida).ToListAsync();
            Assert.Single(movimientos);
            Assert.Equal(1, movimientos[0].Numero);
            Assert.Equal(idBlanco, movimientos[0].IdUsuario);

            // La última posición persistida coherente con la partida (Fase 6).
            var estado = await new ObtenerEstadoPartida(
                scope.ServiceProvider.GetRequiredService<IPartidaRepository>(),
                scope.ServiceProvider.GetRequiredService<IMovimientoRepository>())
                .EjecutarAsync(new ObtenerEstadoPartidaCommand(idPartida, idNegro));
            Assert.Equal(Color.Black, estado.Value!.Turno);
            Assert.Equal(EstadoPartida.EnCurso, estado.Value!.Estado);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Crear_partida_con_reloj_persiste_en_postgresql_y_movimiento_actualiza_tiempos_y_eventos()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
        var relojes = scope.ServiceProvider.GetRequiredService<IRelojPartidaRepository>();
        var movimientos = scope.ServiceProvider.GetRequiredService<IMovimientoRepository>();

        var suf = PruebasDatos.SufijoUnico();
        var idBlanco = await PruebasDatos.CrearUsuarioAsync(db, $"clk-b-{suf}@correo.dev");
        var idNegro = await PruebasDatos.CrearUsuarioAsync(db, $"clk-n-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db, tiempoInicial: 300, incremento: 2);

        int? idPartida = null;
        try
        {
            var casoCrear = new CrearPartida(partidas, usuarios, transaccion, relojes);
            var resultadoCrear = await casoCrear.EjecutarAsync(new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfig, 1));
            Assert.True(resultadoCrear.IsSuccess);
            idPartida = resultadoCrear.Value!.IdPartida;

            var relojBd = await db.RelojesPartida.FirstOrDefaultAsync(r => r.IdPartida == idPartida.Value);
            Assert.NotNull(relojBd);
            Assert.Equal(300, relojBd!.TiempoBlanco);
            Assert.Equal(300, relojBd.TiempoNegro);

            var eventosIniciales = await db.EventosReloj.Where(e => e.IdRelojPartida == relojBd.Id).ToListAsync();
            var eventoIni = Assert.Single(eventosIniciales);
            Assert.Equal((int)TipoEventoReloj.Iniciado, eventoIni.IdTipoEventoReloj);
            Assert.Equal(idBlanco, eventoIni.IdUsuario);

            // Mueve el blanco: e2e4
            var casoMover = new RealizarMovimiento(partidas, movimientos, transaccion, relojes);
            var resultadoMover = await casoMover.EjecutarAsync(new RealizarMovimientoCommand(idPartida.Value, idBlanco, "e2", "e4"));
            Assert.True(resultadoMover.IsSuccess);

            // Reloj actualizado en BD: tiempo consumido (0..2s) + 2 de incremento
            await db.Entry(relojBd).ReloadAsync();
            Assert.True(relojBd.TiempoBlanco >= 290 && relojBd.TiempoBlanco <= 302);

            var eventosDespues = await db.EventosReloj.Where(e => e.IdRelojPartida == relojBd.Id).OrderBy(e => e.Id).ToListAsync();
            Assert.Equal(3, eventosDespues.Count); // Iniciado (B), Pausado (B), Iniciado (N)
            Assert.Equal((int)TipoEventoReloj.Pausado, eventosDespues[1].IdTipoEventoReloj);
            Assert.Equal(idBlanco, eventosDespues[1].IdUsuario);
            Assert.Equal((int)TipoEventoReloj.Iniciado, eventosDespues[2].IdTipoEventoReloj);
            Assert.Equal(idNegro, eventosDespues[2].IdUsuario);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task FinalizarPartidaPorTiempo_persiste_fin_y_evento_tiempo_agotado()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();
        var relojes = scope.ServiceProvider.GetRequiredService<IRelojPartidaRepository>();
        var movimientos = scope.ServiceProvider.GetRequiredService<IMovimientoRepository>();

        var suf = PruebasDatos.SufijoUnico();
        var idBlanco = await PruebasDatos.CrearUsuarioAsync(db, $"tmo-b-{suf}@correo.dev");
        var idNegro = await PruebasDatos.CrearUsuarioAsync(db, $"tmo-n-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        int? idPartida = null;
        try
        {
            var casoCrear = new CrearPartida(partidas, usuarios, transaccion, relojes);
            var resultadoCrear = await casoCrear.EjecutarAsync(new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfig, 1));
            idPartida = resultadoCrear.Value!.IdPartida;

            // Simular agotamiento de tiempo para el blanco
            var relojBd = await db.RelojesPartida.FirstAsync(r => r.IdPartida == idPartida.Value);
            relojBd.TiempoBlanco = 1;
            var eventoIni = await db.EventosReloj.FirstAsync(e => e.IdRelojPartida == relojBd.Id);
            eventoIni.FechaEvento = DateTime.UtcNow.AddSeconds(-30);
            await db.SaveChangesAsync();

            var finalizador = new FinalizarPartidaPorTiempo(partidas, movimientos, transaccion, relojes);
            var resultadoFin = await finalizador.EjecutarAsync(idPartida.Value);

            Assert.True(resultadoFin.IsSuccess);
            Assert.Equal(EstadoPartida.Finalizada, resultadoFin.Value!.Estado);
            Assert.Equal(ResultadoPartida.VictoriaNegras, resultadoFin.Value.Resultado);
            Assert.Equal(MotivoFinalizacionPartida.TiempoAgotado, resultadoFin.Value.Motivo);

            // Re-ejecución no finaliza dos veces
            var resultadoSegundo = await finalizador.EjecutarAsync(idPartida.Value);
            Assert.False(resultadoSegundo.IsSuccess);
            Assert.Equal(ErrorCode.PartidaTerminada, resultadoSegundo.Error!.Value.Code);

            // Evento persistido
            var eventoAgotado = await db.EventosReloj.FirstOrDefaultAsync(e => e.IdRelojPartida == relojBd.Id && e.IdTipoEventoReloj == (int)TipoEventoReloj.TiempoAgotado);
            Assert.NotNull(eventoAgotado);
            Assert.Equal(idBlanco, eventoAgotado!.IdUsuario);
            Assert.Equal(0, eventoAgotado.TiempoRestante);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idPartida, idsUsuarios: [idBlanco, idNegro], idsConfiguraciones: [idConfig]);
        }
    }

    private static RealizarMovimiento CrearCasoMovimiento(IServiceScope alcance, int idUsuario) =>
        new(
            alcance.ServiceProvider.GetRequiredService<IPartidaRepository>(),
            alcance.ServiceProvider.GetRequiredService<IMovimientoRepository>(),
            alcance.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>(),
            alcance.ServiceProvider.GetRequiredService<IRelojPartidaRepository>());

    private static async Task<(int IdPartida, int IdBlanco, int IdNegro, int IdConfiguracion)>
        PrepararPartidaAsync(IServiceScope scope)
    {
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var partidas = scope.ServiceProvider.GetRequiredService<IPartidaRepository>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var transaccion = scope.ServiceProvider.GetRequiredService<ITransaccionBaseDatos>();

        var suf = PruebasDatos.SufijoUnico();
        var idBlanco = await PruebasDatos.CrearUsuarioAsync(db, $"p-blanco-{suf}@correo.dev");
        var idNegro = await PruebasDatos.CrearUsuarioAsync(db, $"p-negro-{suf}@correo.dev");
        var idConfig = await PruebasDatos.CrearConfiguracionAsync(db);

        var creada = await new CrearPartida(partidas, usuarios, transaccion)
            .EjecutarAsync(new CrearPartidaCommand(idBlanco, idNegro, 1, 1, idConfig, 1));
        if (creada.IsFailure)
        {
            throw new InvalidOperationException(creada.Error!.Value.Message);
        }

        return (creada.Value!.IdPartida, idBlanco, idNegro, idConfig);
    }
}