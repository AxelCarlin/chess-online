using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Clasificacion;

/// <summary>
/// Tests de la derivación de resultado y participantes en la liquidación
/// (Fase 16, T16.4). El repositorio fake aplica la política pura en memoria.
/// </summary>
public class ActualizarClasificacionPartidaTests
{
    private static PartidaDatos PartidaVictoriaBlancas(int id) =>
        DatosPartida.Finalizada(id); // VictoriaBlancas por defecto

    private static PartidaDatos PartidaTablas(int id) =>
        DatosPartida.Finalizada(id) with { Resultado = ResultadoPartida.Tablas };

    [Fact]
    public async Task Victoria_blancas_actualiza_elo_de_ambos_jugadores()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(PartidaVictoriaBlancas(1))
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(1, 20, Color.Black);
        var clasificaciones = new FakeClasificacionRepository();
        var caso = new ActualizarClasificacionPartida(partidas, clasificaciones);

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsSuccess);
        Assert.True(resultado.Value);
        var blanca = Assert.Single(clasificaciones.Clasificaciones, c => c.IdUsuario == 10);
        var negra = Assert.Single(clasificaciones.Clasificaciones, c => c.IdUsuario == 20);
        Assert.Equal(1216, blanca.Puntuacion);
        Assert.Equal(1184, negra.Puntuacion);
        Assert.Contains(1, clasificaciones.PartidasLiquidadas);
    }

    [Fact]
    public async Task Tablas_transfiere_elo_del_favorito_al_underdog()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(PartidaTablas(1))
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(1, 20, Color.Black);
        var clasificaciones = new FakeClasificacionRepository()
            .ConClasificacion(Clasificacion(10, 1400))
            .ConClasificacion(Clasificacion(20, 1000));
        var caso = new ActualizarClasificacionPartida(partidas, clasificaciones);

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsSuccess);
        // E(1400 vs 1000) ≈ 0.909: el favorito pierde 13, el underdog gana 13.
        Assert.Equal(1387, clasificaciones.Clasificaciones.Single(c => c.IdUsuario == 10).Puntuacion);
        Assert.Equal(1013, clasificaciones.Clasificaciones.Single(c => c.IdUsuario == 20).Puntuacion);
    }

    [Fact]
    public async Task Liquidacion_es_idempotente()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(PartidaVictoriaBlancas(1))
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(1, 20, Color.Black);
        var clasificaciones = new FakeClasificacionRepository();
        var caso = new ActualizarClasificacionPartida(partidas, clasificaciones);

        var primero = await caso.EjecutarAsync(1);
        var segundo = await caso.EjecutarAsync(1);

        Assert.True(primero.Value);
        Assert.True(segundo.IsSuccess);
        Assert.False(segundo.Value); // no-op idempotente
        var blanca = clasificaciones.Clasificaciones.Single(c => c.IdUsuario == 10);
        var negra = clasificaciones.Clasificaciones.Single(c => c.IdUsuario == 20);
        Assert.Equal(1216, blanca.Puntuacion);
        Assert.Equal(1184, negra.Puntuacion);
        Assert.Single(clasificaciones.PartidasLiquidadas);
    }

    [Fact]
    public async Task Partida_sin_resultado_no_es_liquidable()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(DatosPartida.EnCurso(1))
            .ConParticipante(1, 10, Color.White)
            .ConParticipante(1, 20, Color.Black);
        var caso = new ActualizarClasificacionPartida(partidas, new FakeClasificacionRepository());

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Partida_inexistente_devuelve_partida_no_encontrada()
    {
        var caso = new ActualizarClasificacionPartida(
            new FakePartidaRepository(),
            new FakeClasificacionRepository());

        var resultado = await caso.EjecutarAsync(999);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.PartidaNoEncontrada, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Sin_ambos_participantes_no_liquida()
    {
        var partidas = new FakePartidaRepository()
            .ConPartida(PartidaVictoriaBlancas(1))
            .ConParticipante(1, 10, Color.White);
        var caso = new ActualizarClasificacionPartida(partidas, new FakeClasificacionRepository());

        var resultado = await caso.EjecutarAsync(1);

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
    }

    private static ClasificacionUsuarioDatos Clasificacion(int idUsuario, int puntuacion) => new()
    {
        IdUsuario = idUsuario,
        Puntuacion = puntuacion,
        FechaCreacion = DateTime.UtcNow,
        Estatus = 1,
    };
}