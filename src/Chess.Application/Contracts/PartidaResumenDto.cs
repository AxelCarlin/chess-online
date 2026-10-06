using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.Contracts;

/// <summary>Resumen de una partida para el historial del usuario.</summary>
public sealed record PartidaResumenDto(
    int IdPartida,
    string Codigo,
    EstadoPartida Estado,
    ResultadoPartida? Resultado,
    DateTime? FechaInicio,
    DateTime? FechaFin,
    Color ColorDelUsuario);