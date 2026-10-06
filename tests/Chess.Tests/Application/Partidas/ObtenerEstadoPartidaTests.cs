using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class ObtenerEstadoPartidaTests
{
    private const string DespuesE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";

    [Fact]
    public async Task Obtener_estado_sin_movimientos_devuelve_posicion_inicial()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = new ObtenerEstadoPartida(partidas, new FakeMovimientoRepository());

        var resultado = await caso.EjecutarAsync(new ObtenerEstadoPartidaCommand(1, 2));

        Assert.True(resultado.IsSuccess);
        Assert.Equal("CODIGO1", resultado.Value!.Codigo);
        Assert.Equal(EstadoPartida.EnCurso, resultado.Value.Estado);
        Assert.Equal(Color.White, resultado.Value.ColorDelUsuario);
        Assert.Equal(Color.White, resultado.Value.Turno);
        Assert.Equal(Fen.Initial, resultado.Value.Fen);
    }

    [Fact]
    public async Task Obtener_estado_con_movimientos_refleja_el_ultimo_fen()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var movimientos = new FakeMovimientoRepository().ConMovimiento(1, 1, "e2e4", DespuesE4, Color.White);
        var caso = new ObtenerEstadoPartida(partidas, movimientos);

        var resultado = await caso.EjecutarAsync(new ObtenerEstadoPartidaCommand(1, 2));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(DespuesE4, resultado.Value!.Fen);
        Assert.Equal(Color.Black, resultado.Value.Turno);
    }

    [Fact]
    public async Task Obtener_estado_de_partida_inexistente_devuelve_error()
    {
        var caso = new ObtenerEstadoPartida(new FakePartidaRepository(), new FakeMovimientoRepository());

        var resultado = await caso.EjecutarAsync(new ObtenerEstadoPartidaCommand(99, 2));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Obtener_estado_como_no_participante_devuelve_error()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White);
        var caso = new ObtenerEstadoPartida(partidas, new FakeMovimientoRepository());

        var resultado = await caso.EjecutarAsync(new ObtenerEstadoPartidaCommand(1, 9));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoParticipante, resultado.Error!.Value.Code);
    }
}