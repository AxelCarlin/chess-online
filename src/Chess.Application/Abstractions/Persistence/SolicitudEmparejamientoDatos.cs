using Chess.Application.Catalogos;

namespace Chess.Application.Abstractions.Persistence;

/// <summary>Solicitud de emparejamiento tal como la necesitan los casos de uso.</summary>
public sealed record SolicitudEmparejamientoDatos(
    int Id,
    int IdUsuario,
    int IdTipoPartida,
    int IdModalidadPartida,
    int IdConfiguracionPartida,
    EstadoSolicitudEmparejamiento Estado,
    DateTime FechaSolicitud,
    DateTime? FechaAtencion);

/// <summary>Datos mínimos del emparejamiento resultante de una solicitud.</summary>
public sealed record EmparejamientoDatos(int IdSolicitud, int IdPartida);

/// <summary>Emparejamiento recién cruzado: dos solicitudes y la partida creada.</summary>
public sealed record EmparejamientoNuevoDatos(
    int IdSolicitud1,
    int IdSolicitud2,
    int IdPartida,
    int IdUsuarioCrea);