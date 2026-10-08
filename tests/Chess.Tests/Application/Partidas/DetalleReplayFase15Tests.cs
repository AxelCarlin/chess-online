using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class DetalleReplayFase15Tests
{
    private const string DespuesE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";
    private const string DespuesE5 = "rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2";
    private const string FinalMate = "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3";

    [Fact]
    public async Task Detalle_participante_puede_consultar()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 10, Color.White);
        var movimientos = new FakeMovimientoRepository();
        var caso = new ObtenerDetallePartida(partidas, movimientos, new FakeCurrentUser(10));

        var resultado = await caso.EjecutarAsync(new ObtenerDetallePartidaCommand(1));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(1, resultado.Value!.IdPartida);
    }

    [Fact]
    public async Task Detalle_no_participante_no_puede_consultar()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 10, Color.White);
        var movimientos = new FakeMovimientoRepository();
        var caso = new ObtenerDetallePartida(partidas, movimientos, new FakeCurrentUser(20));

        var resultado = await caso.EjecutarAsync(new ObtenerDetallePartidaCommand(1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoParticipante, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Detalle_partida_inexistente()
    {
        var caso = new ObtenerDetallePartida(new FakePartidaRepository(), new FakeMovimientoRepository(), new FakeCurrentUser(10));
        var resultado = await caso.EjecutarAsync(new ObtenerDetallePartidaCommand(999));
        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Detalle_usuario_no_autenticado()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.Finalizada(1));
        var caso = new ObtenerDetallePartida(partidas, new FakeMovimientoRepository(), new FakeCurrentUser(null));
        var resultado = await caso.EjecutarAsync(new ObtenerDetallePartidaCommand(1));
        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Replay_partida_sin_movimientos_devuelve_posicion_inicial()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 10, Color.White);
        var movimientos = new FakeMovimientoRepository();
        var caso = new ObtenerReplayPartida(partidas, movimientos, new FakeCurrentUser(10));

        var resultado = await caso.EjecutarAsync(new ObtenerReplayPartidaCommand(1));

        Assert.True(resultado.IsSuccess);
        Assert.Empty(resultado.Value!.Movimientos);
        Assert.Equal(Fen.Initial, resultado.Value.FenInicial);
        Assert.Equal(Fen.Initial, resultado.Value.FenFinal);
    }

    [Fact]
    public async Task Replay_un_movimiento()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 10, Color.White);
        var movimientos = new FakeMovimientoRepository()
            .ConMovimiento(1, 1, "e2e4", DespuesE4, Color.White);
        var caso = new ObtenerReplayPartida(partidas, movimientos, new FakeCurrentUser(10));

        var resultado = await caso.EjecutarAsync(new ObtenerReplayPartidaCommand(1));

        Assert.True(resultado.IsSuccess);
        Assert.Single(resultado.Value!.Movimientos);
        Assert.Equal(DespuesE4, resultado.Value.Movimientos[0].Fen);
        Assert.Equal(DespuesE4, resultado.Value.FenFinal);
    }

    [Fact]
    public async Task Replay_multiples_movimientos_ordenados()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 10, Color.White);
        var movimientos = new FakeMovimientoRepository()
            .ConMovimiento(1, 1, "e2e4", DespuesE4, Color.White)
            .ConMovimiento(1, 2, "e7e5", DespuesE5, Color.Black);
        var caso = new ObtenerReplayPartida(partidas, movimientos, new FakeCurrentUser(10));

        var resultado = await caso.EjecutarAsync(new ObtenerReplayPartidaCommand(1));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(2, resultado.Value!.Movimientos.Count);
        Assert.Equal(new[] { 1, 2 }, resultado.Value.Movimientos.Select(m => m.Numero));
        Assert.Equal(DespuesE4, resultado.Value.Movimientos[0].Fen);
        Assert.Equal(DespuesE5, resultado.Value.Movimientos[1].Fen);
    }

    [Fact]
    public async Task Replay_usuario_a_no_accede_partida_b()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 10, Color.White);
        var movimientos = new FakeMovimientoRepository();
        var caso = new ObtenerReplayPartida(partidas, movimientos, new FakeCurrentUser(20));

        var resultado = await caso.EjecutarAsync(new ObtenerReplayPartidaCommand(1));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoParticipante, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Replay_usuario_no_autenticado()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.Finalizada(1));
        var caso = new ObtenerReplayPartida(partidas, new FakeMovimientoRepository(), new FakeCurrentUser(null));
        var resultado = await caso.EjecutarAsync(new ObtenerReplayPartidaCommand(1));
        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoAutenticado, resultado.Error!.Value.Code);
    }
}
