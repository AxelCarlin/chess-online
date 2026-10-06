using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Partidas;

public class FinalizarPartidaTests
{
    [Fact]
    public async Task Finalizar_por_sistema_con_tiempo_agotado_cierra_la_partida()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.EnCurso(1));
        var caso = new FinalizarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new FinalizarPartidaCommand(
            1,
            ResultadoPartida.Tablas,
            MotivoFinalizacionPartida.TiempoAgotado,
            IdUsuario: null));

        Assert.True(resultado.IsSuccess);
        var guardada = Assert.Single(partidas.Partidas);
        Assert.Equal(EstadoPartida.Finalizada, guardada.Estado);
        Assert.Equal(ResultadoPartida.Tablas, guardada.Resultado);
        Assert.Equal(MotivoFinalizacionPartida.TiempoAgotado, guardada.MotivoFinalizacion);
    }

    [Fact]
    public async Task Finalizar_por_participante_es_valido()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White);
        var caso = new FinalizarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new FinalizarPartidaCommand(
            1,
            ResultadoPartida.VictoriaNegras,
            MotivoFinalizacionPartida.Abandono,
            IdUsuario: 2));

        Assert.True(resultado.IsSuccess);
    }

    [Fact]
    public async Task Finalizar_por_quien_no_participa_devuelve_error()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 2, Color.White);
        var caso = new FinalizarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new FinalizarPartidaCommand(
            1,
            ResultadoPartida.Tablas,
            MotivoFinalizacionPartida.Tablas,
            IdUsuario: 9));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioNoParticipante, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Finalizar_partida_inexistente_devuelve_error()
    {
        var caso = new FinalizarPartida(new FakePartidaRepository());

        var resultado = await caso.EjecutarAsync(new FinalizarPartidaCommand(
            99,
            ResultadoPartida.Tablas,
            MotivoFinalizacionPartida.Tablas));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Finalizar_partida_ya_finalizada_devuelve_error()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.Finalizada(1));
        var caso = new FinalizarPartida(partidas);

        var resultado = await caso.EjecutarAsync(new FinalizarPartidaCommand(
            1,
            ResultadoPartida.Tablas,
            MotivoFinalizacionPartida.Tablas));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaTerminada, resultado.Error!.Value.Code);
    }
}