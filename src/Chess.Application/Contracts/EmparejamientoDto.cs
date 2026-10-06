using Chess.Domain;

namespace Chess.Application.Contracts;

/// <summary>
/// Resultado de un cruce con éxito: la partida creada, el oponente y el color
/// con que juega el usuario de la solicitud que se procesó.
/// </summary>
public sealed record EmparejamientoEncontradoDto(
    int IdPartida,
    int IdOponente,
    Color ColorDelUsuario);

/// <summary>
/// Respuesta de solicitar emparejamiento: el estado de la solicitud y, si el
/// cruce fue inmediato, el emparejamiento encontrado (null mientras quede
/// pendiente por falta de oponente).
/// </summary>
public sealed record SolicitudEmparejamientoSolicitadaDto(
    SolicitudEmparejamientoEstadoDto Solicitud,
    EmparejamientoEncontradoDto? Emparejamiento);