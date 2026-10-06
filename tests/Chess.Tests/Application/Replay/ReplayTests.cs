using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Replay;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Replay;

public class ReplayTests
{
    private const string DespuesE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";
    private const string DespuesE5 = "rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2";

    private static (FakePartidaRepository partidas, FakeMovimientoRepository movimientos) Semilla()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.EnCurso(1));
        var movimientos = new FakeMovimientoRepository()
            .ConMovimiento(1, 1, "e2e4", DespuesE4, Color.White)
            .ConMovimiento(1, 2, "e7e5", DespuesE5, Color.Black);
        return (partidas, movimientos);
    }

    [Fact]
    public async Task Obtener_movimientos_devuelve_la_lista_en_orden()
    {
        var (partidas, movimientos) = Semilla();
        var caso = new ObtenerMovimientosPartida(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new ObtenerMovimientosPartidaCommand(1));

        Assert.True(resultado.IsSuccess);
        var lista = resultado.Value!;
        Assert.Equal(2, lista.Count);
        Assert.Equal(new[] { 1, 2 }, lista.Select(m => m.Numero));
        Assert.Equal("e2e4", lista[0].Notacion);
        Assert.Equal(DespuesE4, lista[0].Fen);
        Assert.Equal("e7e5", lista[1].Notacion);
        Assert.Equal(DespuesE5, lista[1].Fen);
    }

    [Fact]
    public async Task Obtener_estado_por_movimiento_devuelve_su_fen()
    {
        var (partidas, movimientos) = Semilla();
        var caso = new ObtenerEstadoPorMovimiento(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new ObtenerEstadoPorMovimientoCommand(1, 1));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(1, resultado.Value!.Numero);
        Assert.Equal(DespuesE4, resultado.Value.Fen);
        Assert.Equal(Color.White, resultado.Value.Color);
    }

    [Fact]
    public async Task Obtener_estado_de_movimiento_inexistente_devuelve_error()
    {
        var (partidas, movimientos) = Semilla();
        var caso = new ObtenerEstadoPorMovimiento(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new ObtenerEstadoPorMovimientoCommand(1, 99));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.MovimientoNoEncontrado, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Replay_de_partida_inexistente_devuelve_error()
    {
        var caso = new ObtenerMovimientosPartida(new FakePartidaRepository(), new FakeMovimientoRepository());

        var resultado = await caso.EjecutarAsync(new ObtenerMovimientosPartidaCommand(99));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }
}