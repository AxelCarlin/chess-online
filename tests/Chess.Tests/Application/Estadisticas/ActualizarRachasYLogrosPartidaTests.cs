using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Estadisticas;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Estadisticas;

/// <summary>
/// Orquestación de rachas y logros (mejora M2): ramas de error, derivación del
/// ganador y evaluación de logros para ambos jugadores.
/// </summary>
public class ActualizarRachasYLogrosPartidaTests
{
    private static ActualizarRachasYLogrosPartida Caso(
        FakePartidaRepository partidas,
        FakeEstadisticasRepository estadisticas) =>
        new(partidas, estadisticas, new DesbloquearLogro(estadisticas));

    [Fact]
    public async Task Partida_inexistente_devuelve_no_encontrada()
    {
        var caso = Caso(new FakePartidaRepository(), new FakeEstadisticasRepository());

        var resultado = await caso.EjecutarAsync(999);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Partida_sin_resultado_devuelve_operacion_invalida()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.EnCurso(1));

        var resultado = await Caso(partidas, new FakeEstadisticasRepository()).EjecutarAsync(1);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Partida_sin_participantes_devuelve_operacion_invalida()
    {
        var partidas = new FakePartidaRepository().ConPartida(DatosPartida.Finalizada(1));

        var resultado = await Caso(partidas, new FakeEstadisticasRepository()).EjecutarAsync(1);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Victoria_de_blancas_actualiza_rachas_y_evalua_logros_de_ambos()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.Finalizada(1)) // VictoriaBlancas por defecto
            .ConParticipante(1, idUsuario: 10, Color.White)
            .ConParticipante(1, idUsuario: 20, Color.Black);
        var estadisticas = new FakeEstadisticasRepository();

        var resultado = await Caso(partidas, estadisticas).EjecutarAsync(1);

        Assert.True(resultado.IsSuccess);

        // Blancas ganó; negras no. Se evaluaron logros de ambos.
        Assert.Contains((10, true), estadisticas.Rachas);
        Assert.Contains((20, false), estadisticas.Rachas);
        Assert.Contains(10, estadisticas.AplicacionesDeLogros);
        Assert.Contains(20, estadisticas.AplicacionesDeLogros);
    }
}
