namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Contrato de persistencia de emparejamiento orientado a los casos de uso:
/// solicitar, cancelar y consultar estado. El motor que empareja solicitudes
/// será un componente posterior.
/// </summary>
public interface IEmparejamientoRepository
{
    Task<SolicitudEmparejamientoDatos?> BuscarSolicitudPendienteAsync(int idUsuario, CancellationToken ct = default);

    Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudAsync(int idSolicitud, CancellationToken ct = default);

    /// <summary>Crea la solicitud y devuelve el Id asignado.</summary>
    Task<int> AgregarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default);

    Task ActualizarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default);

    /// <summary>Emparejamiento que envolvió una solicitud (para saber la partida).</summary>
    Task<EmparejamientoDatos?> BuscarEmparejamientoPorSolicitudAsync(int idSolicitud, CancellationToken ct = default);
}