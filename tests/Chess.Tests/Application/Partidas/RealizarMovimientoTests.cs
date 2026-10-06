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
        FakeMovimientoRepository? movimientos = null,
        ITransaccionBaseDatos? transacciones = null) =>
        new(partidas, movimientos ?? new FakeMovimientoRepository(), transacciones ?? new FakeTransaccionBaseDatos());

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
        Assert.Equal(DespuesE4, resultado.Value!.Fen);
        Assert.Equal(Color.Black, resultado.Value.Turno);
        Assert.Equal(EstadoPartida.EnCurso, resultado.Value.Estado);
        Assert.False(resultado.Value.Terminada);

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
        Assert.Equal(MatePastorFinal, resultado.Value!.Fen);
        Assert.True(resultado.Value.Terminada);
        Assert.Equal(EstadoPartida.Finalizada, resultado.Value.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, resultado.Value.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.JaqueMate, resultado.Value.Motivo);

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
        Assert.Equal(PromocionFinal, resultado.Value!.Fen);

        var promocion = Assert.Single(movimientos.Movimientos, m => m.Numero == 2);
        Assert.Equal(TipoMovimiento.Promocion, promocion.TipoMovimiento);
        Assert.Equal(PieceType.Queen, promocion.Promocion);
        Assert.Equal("d7d8q", promocion.Notacion);
    }
}