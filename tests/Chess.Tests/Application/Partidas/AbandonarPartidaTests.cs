using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class AbandonarPartidaTests
{
    [Fact]
    public async Task Abandono_del_blanco_da_victoria_a_las_negras()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = new AbandonarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new AbandonarPartidaCommand(1, 2));

        Assert.True(resultado.IsSuccess);
        var guardada = Assert.Single(partidas.Partidas);
        Assert.Equal(EstadoPartida.Finalizada, guardada.Estado);
        Assert.Equal(ResultadoPartida.VictoriaNegras, guardada.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.Abandono, guardada.MotivoFinalizacion);
        Assert.NotNull(guardada.FechaFin);
    }

    [Fact]
    public async Task Abandono_del_negro_da_victoria_a_las_blancas()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White)
            .ConParticipante(1, 3, Color.Black);
        var caso = new AbandonarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new AbandonarPartidaCommand(1, 3));

        Assert.True(resultado.IsSuccess);
        var guardada = Assert.Single(partidas.Partidas);
        Assert.Equal(ResultadoPartida.VictoriaBlancas, guardada.Resultado);
    }

    [Fact]
    public async Task Abandono_de_partida_inexistente_devuelve_error()
    {
        var caso = new AbandonarPartida(new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(new AbandonarPartidaCommand(99, 2));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Abandono_de_partida_finalizada_devuelve_error()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1))
            .ConParticipante(1, 2, Color.White);
        var caso = new AbandonarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new AbandonarPartidaCommand(1, 2));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaTerminada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Abandono_de_quien_no_participa_devuelve_error()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White);
        var caso = new AbandonarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new AbandonarPartidaCommand(1, 9));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoParticipante, resultado.Error!.Value.Code);
    }
}