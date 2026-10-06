using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;

namespace Chess.Tests.Application.Fakes;

/// <summary>Datos de partida listos para sembrar fakes en los tests.</summary>
public static class DatosPartida
{
    public static PartidaDatos EnCurso(int id) => new(
        id,
        "CODIGO" + id,
        IdTipoPartida: 1,
        IdModalidadPartida: 1,
        IdConfiguracionPartida: 1,
        Estado: EstadoPartida.EnCurso,
        Resultado: null,
        MotivoFinalizacion: null,
        FechaInicio: DateTime.UtcNow,
        FechaFin: null,
        IdUsuarioCrea: 1);

    public static PartidaDatos Finalizada(int id) => EnCurso(id) with
    {
        Estado = EstadoPartida.Finalizada,
        Resultado = ResultadoPartida.VictoriaBlancas,
        MotivoFinalizacion = MotivoFinalizacionPartida.JaqueMate,
        FechaFin = DateTime.UtcNow,
    };
}