using Chess.Application.Catalogos;

namespace Chess.Application.Contracts;

/// <summary>Estado consultable de una solicitud de emparejamiento.</summary>
public sealed record SolicitudEmparejamientoEstadoDto(
    int IdSolicitud,
    EstadoSolicitudEmparejamiento Estado,
    DateTime FechaSolicitud,
    DateTime? FechaAtencion,
    int? IdPartida);