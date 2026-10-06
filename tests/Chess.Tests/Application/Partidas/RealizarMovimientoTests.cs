using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class RealizarMovimientoTests
{
    private const string DespuesE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";

    // Mate del pastor: tras 1.f3 e5 2.g4, las negras rematan con Dd8-h4.
    // FENs validados con el motor (projecto de ref: /tmp/opencode/fentest).
    private const string MatePastorPrevia = "rnbqkbnr/pppp1ppp/8/4p3/6P1/5P2/PPPPP2P/RNBQKBNR b KQkq g3 0 2";
    private const string MatePastorFinal = "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3";

    private const string Ahogado = "7k/5Q2/6K1/8/8/8/8/8 b - - 0 1";

    private const string PromocionPrevia = "4k3/3P4/8/8/8/8/8/4K3 w - - 0 1";
    private const string PromocionFinal = "3Qk3/8/8/8/8/8/8/4K3 b - - 0 1";

    private static RealizarMovimiento CrearCaso(
        FakePartidaRepository partidas,
        IMovimientoRepository? movimientos = null,
        ITransaccionBaseDatos? transacciones = null,
        IRelojPartidaRepository? relojes = null) =>
        new(partidas, movimientos ?? new FakeMovimientoRepository(), transacciones ?? new FakeTransaccionBaseDatos(), relojes);

    // ── Fase 13: reloj de partida ──

    [Fact]
    public async Task Movimiento_con_reloj_consume_tiempo_del_activo_y_aplica_incremento()
    {
        var ahora = DateTime.UtcNow;
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var relojes = new FakeRelojPartidaRepository()
            .ConReloj(new RelojPartidaDatos(10, 1, 300, 2, 300, 300))
            .ConEvento(new EventoRelojDatos(5, 10, 2, (int)TipoEventoReloj.Iniciado, 300, ahora.AddSeconds(-10)));
        var caso = CrearCaso(partidas, null, null, relojes);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e2", "e4"));

        Assert.True(resultado.IsSuccess);
        Assert.NotNull(resultado.Value!.MovimientoAplicado);

        var reloj = Assert.Single(relojes.Relojes);
        Assert.Equal(292, reloj.TiempoBlanco); // 300 - 10 consumidos + 2 de incremento
        Assert.Equal(300, reloj.TiempoNegro);

        var pausado = Assert.Single(relojes.Eventos, e => e.IdTipoEventoReloj == (int)TipoEventoReloj.Pausado);
        Assert.Equal(2, pausado.IdUsuario);
        Assert.Equal(292, pausado.TiempoRestante);
        var iniciado = Assert.Single(relojes.Eventos, e => e.IdTipoEventoReloj == (int)TipoEventoReloj.Iniciado && e.IdUsuario == 3);
        Assert.Equal(300, iniciado.TiempoRestante);

        var relojDto = resultado.Value.PartidaEstado.Reloj;
        Assert.NotNull(relojDto);
        Assert.Equal(292, relojDto!.TiempoBlancoRestante);
        Assert.Equal(300, relojDto.TiempoNegroRestante);
        Assert.Equal("Black", relojDto.ColorActivo);
    }

    [Fact]
    public async Task Movimiento_con_tiempo_del_blanco_agotado_finaliza_por_tiempo()
    {
        var ahora = DateTime.UtcNow;
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var relojes = new FakeRelojPartidaRepository()
            .ConReloj(new RelojPartidaDatos(10, 1, 300, 0, 5, 300))
            .ConEvento(new EventoRelojDatos(5, 10, 2, (int)TipoEventoReloj.Iniciado, 5, ahora.AddSeconds(-30)));
        var caso = CrearCaso(partidas, null, null, relojes);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e2", "e4"));

        Assert.True(resultado.IsSuccess);
        Assert.Null(resultado.Value!.MovimientoAplicado);

        var estado = resultado.Value.PartidaEstado;
        Assert.Equal(EstadoPartida.Finalizada, estado.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, estado.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.TiempoAgotado, estado.Motivo);

        var reloj = Assert.Single(relojes.Relojes);
        Assert.Equal(0, reloj.TiempoBlanco);
        Assert.Equal(300, reloj.TiempoNegro);

        var agotado = Assert.Single(relojes.Eventos, e => e.IdTipoEventoReloj == (int)TipoEventoReloj.TiempoAgotado);
        Assert.Equal(2, agotado.IdUsuario);
        Assert.Equal(0, agotado.TiempoRestante);

        var partidaGuardada = Assert.Single(partidas.Partidas);
        Assert.Equal(EstadoPartida.Finalizada, partidaGuardada.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, partidaGuardada.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.TiempoAgotado, partidaGuardada.MotivoFinalizacion);
    }

    [Fact]
    public async Task Movimiento_con_tiempo_del_negro_agotado_finaliza_victoria_blancas()
    {
        var ahora = DateTime.UtcNow;
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        // Posición tras 1.e4: le toca mover al negro.
        var movimientos = new FakeMovimientoRepository()
            .ConMovimiento(1, 1, "e2e4", "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", Color.White);
        var relojes = new FakeRelojPartidaRepository()
            .ConReloj(new RelojPartidaDatos(10, 1, 300, 0, 300, 5))
            .ConEvento(new EventoRelojDatos(6, 10, 3, (int)TipoEventoReloj.Iniciado, 5, ahora.AddSeconds(-30)));
        var caso = CrearCaso(partidas, movimientos, null, relojes);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 3, "e7", "e5"));

        Assert.True(resultado.IsSuccess);
        Assert.Null(resultado.Value!.MovimientoAplicado);
        Assert.Equal(ResultadoPartida.VictoriaBlancas, resultado.Value!.PartidaEstado.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.TiempoAgotado, resultado.Value.PartidaEstado.Motivo);
        var agotado = Assert.Single(relojes.Eventos, e => e.IdTipoEventoReloj == (int)TipoEventoReloj.TiempoAgotado);
        Assert.Equal(3, agotado.IdUsuario);
    }

    [Fact]
    public async Task Movimiento_despues_de_timeout_devuelve_error_partida_terminada()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = CrearCaso(partidas);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e2", "e4"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaTerminada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Movimiento_sin_reloj_no_aplica_ni_consume_tiempo()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        // Sin IRelojPartidaRepository: modo sin reloj (compatibilidad).
        var caso = CrearCaso(partidas);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e2", "e4"));

        Assert.True(resultado.IsSuccess);
        Assert.Null(resultado.Value!.PartidaEstado.Reloj);
    }

    [Fact]
    public async Task Movimiento_valido_aplica_y_persiste_el_movimiento()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository();
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e2", "e4"));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(DespuesE4, resultado.Value!.PartidaEstado.Fen);
        Assert.Equal(Color.Black, resultado.Value.PartidaEstado.Turno);
        Assert.Equal(EstadoPartida.EnCurso, resultado.Value.PartidaEstado.Estado);
        Assert.False(resultado.Value.PartidaEstado.Terminada);

        var persistido = Assert.Single(movimientos.Movimientos);
        Assert.Equal(1, persistido.Numero);
        Assert.Equal("e2e4", persistido.Notacion);
        Assert.Equal(DespuesE4, persistido.Fen);
        Assert.Equal(Color.White, persistido.Color);
        Assert.Equal(TipoMovimiento.Normal, persistido.TipoMovimiento);
        Assert.Equal("e2", persistido.CasillaOrigen);
        Assert.Equal("e4", persistido.CasillaDestino);
    }

    [Fact]
    public async Task Movimiento_ilegal_se_rechaza_sin_persistir()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository();
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "g1", "e5"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.MovimientoIlegal, resultado.Error!.Value.Code);
        Assert.Empty(movimientos.Movimientos);
    }

    [Fact]
    public async Task Movimiento_fuera_de_turno_se_rechaza()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = CrearCaso(partidas);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 3, "e7", "e5"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.TurnoIncorrecto, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Movimiento_en_casilla_mal_formada_se_rechaza()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White);
        var caso = CrearCaso(partidas);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "z9", "e4"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.CasillaInvalida, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Movimiento_en_partida_inexistente_se_rechaza()
    {
        var caso = CrearCaso(new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(99, 2, "e2", "e4"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Movimiento_en_partida_finalizada_se_rechaza()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = CrearCaso(partidas);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e2", "e4"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaTerminada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Movimiento_de_quien_no_participa_se_rechaza()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = CrearCaso(partidas);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 9, "e2", "e4"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoParticipante, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Movimiento_sobre_tablero_ya_terminado_se_rechaza()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository().ConMovimiento(1, 1, "e7e6", Ahogado, Color.Black);
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 3, "e2", "e4"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaTerminada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Jaque_mate_finaliza_la_partida_con_resultado_y_motivo()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository().ConMovimiento(1, 3, "g2g4", MatePastorPrevia, Color.White);
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 3, "d8", "h4"));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(MatePastorFinal, resultado.Value!.PartidaEstado.Fen);
        Assert.True(resultado.Value.PartidaEstado.Terminada);
        Assert.Equal(EstadoPartida.Finalizada, resultado.Value.PartidaEstado.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, resultado.Value.PartidaEstado.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.JaqueMate, resultado.Value.PartidaEstado.Motivo);

        var guardada = Assert.Single(partidas.Partidas);
        Assert.Equal(EstadoPartida.Finalizada, guardada.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, guardada.Resultado);

        var remate = Assert.Single(movimientos.Movimientos, m => m.Numero == 4);
        Assert.Equal("d8h4", remate.Notacion);
        Assert.Equal(MatePastorFinal, remate.Fen);
        Assert.Equal(Color.Black, remate.Color);
    }

    [Fact]
    public async Task Promocion_se_persiste_con_tipo_promocion_y_pieza()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository().ConMovimiento(1, 1, "e7e6", PromocionPrevia, Color.Black);
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(
            new RealizarMovimientoCommand(1, 2, "d7", "d8", PieceType.Queen));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(PromocionFinal, resultado.Value!.PartidaEstado.Fen);

        var promocion = Assert.Single(movimientos.Movimientos, m => m.Numero == 2);
        Assert.Equal(TipoMovimiento.Promocion, promocion.TipoMovimiento);
        Assert.Equal(PieceType.Queen, promocion.Promocion);
        Assert.Equal("d7d8q", promocion.Notacion);
    }

    [Fact]
    public async Task Enroque_se_persiste_con_tipo_movimiento_enroque()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        // Posición con enroque disponible para las blancas.
        const string PreviaEnroque = "r3k2r/pppppppp/8/8/8/8/PPPPPPPP/R3K2R w KQkq - 0 1";
        var movimientos = new FakeMovimientoRepository().ConMovimiento(1, 1, "minuto", PreviaEnroque, Color.Black);
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e1", "g1"));

        Assert.True(resultado.IsSuccess);
        var enroque = Assert.Single(movimientos.Movimientos, m => m.Numero == 2);
        Assert.Equal(TipoMovimiento.Enroque, enroque.TipoMovimiento);
        Assert.Equal("e1g1", enroque.Notacion);
        Assert.Equal(resultado.Value!.PartidaEstado.Fen, enroque.Fen);
    }

    [Fact]
    public async Task Captura_al_paso_se_persiste_con_tipo_captura_al_paso()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        // Tras ...d7-d5, las blancas pueden comer al paso en d6.
        const string PreviaPaso = "rnbqkbnr/ppp1pppp/8/3pP3/8/8/PPPP1PPP/RNBQKBNR w KQkq d6 0 2";
        var movimientos = new FakeMovimientoRepository().ConMovimiento(1, 1, "d7d5", PreviaPaso, Color.Black);
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e5", "d6"));

        Assert.True(resultado.IsSuccess);
        var paso = Assert.Single(movimientos.Movimientos, m => m.Numero == 2);
        Assert.Equal(TipoMovimiento.CapturaAlPaso, paso.TipoMovimiento);
        Assert.Equal("e5d6", paso.Notacion);
    }

    [Fact]
    public async Task Ahogado_finaliza_la_partida_con_tablas_y_motivo_tablas()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        // Blancas mueven Qg2-g6 y dejan a las negras ahogadas.
        const string PreviaAhogado = "7k/5K2/8/8/8/8/6Q1/8 w - - 0 1";
        var movimientos = new FakeMovimientoRepository().ConMovimiento(1, 1, "x1", PreviaAhogado, Color.Black);
        var caso = CrearCaso(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "g2", "g6"));

        Assert.True(resultado.IsSuccess);
        Assert.True(resultado.Value!.PartidaEstado.Terminada);
        Assert.Equal(EstadoPartida.Finalizada, resultado.Value.PartidaEstado.Estado);
        Assert.Equal(ResultadoPartida.Tablas, resultado.Value.PartidaEstado.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.Tablas, resultado.Value.PartidaEstado.Motivo);
    }

    [Fact]
    public async Task Conflicto_de_concurrencia_se_mapea_a_resultado_de_negocio()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = CrearCaso(partidas, new MovimientoRepositoryFallaConflicto());

        var resultado = await caso.EjecutarAsync(new RealizarMovimientoCommand(1, 2, "e2", "e4"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.ConflictoConcurrencia, resultado.Error!.Value.Code);
    }

    /// <summary>IMovimientoRepository que falla con <see cref="ConflictoConcurrenciaException"/>.</summary>
    private sealed class MovimientoRepositoryFallaConflicto : IMovimientoRepository
    {
        public Task<MovimientoDatos?> ObtenerUltimoAsync(int idPartida, CancellationToken ct = default) =>
            Task.FromResult<MovimientoDatos?>(null);

        public Task<List<MovimientoDatos>> ObtenerPorIdPartidaAsync(int idPartida, CancellationToken ct = default) =>
            Task.FromResult(new List<MovimientoDatos>());

        public Task<MovimientoDatos?> ObtenerPorNumeroAsync(int idPartida, int numero, CancellationToken ct = default) =>
            Task.FromResult<MovimientoDatos?>(null);

        public Task AgregarAsync(MovimientoDatos movimiento, CancellationToken ct = default) =>
            throw new ConflictoConcurrenciaException("Colisión simulada de número.");
    }
}