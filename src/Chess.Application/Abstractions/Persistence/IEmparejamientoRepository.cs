namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Contrato de persistencia del matchmaking orientado a los casos de uso:
/// solicitar, cancelar, cruzar solicitudes compatibles y consultar estado.
/// Las operaciones de cruce asumen que quien las llama corre dentro de la
/// transacción (delimitada por <see cref="ITransaccionBaseDatos"/>); la
/// implementación de Infrastructure las protege con bloqueo de filas.
/// </summary>
public interface IEmparejamientoRepository
{
    Task<SolicitudEmparejamientoDatos?> BuscarSolicitudPendienteAsync(int idUsuario, CancellationToken ct = default);

    Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudAsync(int idSolicitud, CancellationToken ct = default);

    /// <summary>Solicitud más reciente de un usuario (para el estado actual).</summary>
    Task<SolicitudEmparejamientoDatos?> BuscarUltimaSolicitudAsync(int idUsuario, CancellationToken ct = default);

    /// <summary>Crea la solicitud y devuelve el Id asignado.</summary>
    Task<int> AgregarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default);

    Task ActualizarSolicitudAsync(SolicitudEmparejamientoDatos solicitud, CancellationToken ct = default);

    /// <summary>Emparejamiento que envolvió una solicitud (para saber la partida).</summary>
    Task<EmparejamientoDatos?> BuscarEmparejamientoPorSolicitudAsync(int idSolicitud, CancellationToken ct = default);

    /// <summary>
    /// Bloquea (FOR UPDATE) la fila de la solicitud dentro de la transacción
    /// para serializar el cruce: dos intentos concurrentes sobre la misma
    /// solicitud quedan en fila y el segundo observa la solicitud ya procesada.
    /// </summary>
    Task<SolicitudEmparejamientoDatos?> ObtenerSolicitudParaEmparejarAsync(int idSolicitud, CancellationToken ct = default);

    /// <summary>
    /// Busca la solicitud pendiente compatible más antigua (menor FechaSolicitud,
    /// desempate por Id) de otro usuario, bloqueándola (FOR UPDATE SKIP LOCKED).
    /// Devuelve null si no hay candidata disponible en este momento.
    /// </summary>
    Task<SolicitudEmparejamientoDatos?> BuscarSolicitudCompatiblePendienteAsync(
        int idSolicitud,
        int idUsuario,
        int idTipoPartida,
        int idModalidadPartida,
        int idConfiguracionPartida,
        CancellationToken ct = default);

    /// <summary>Valida que los catálogos de tipo/modalidad/configuración existan y estén activos.</summary>
    Task<bool> ParametrosPartidaValidosAsync(
        int idTipoPartida,
        int idModalidadPartida,
        int idConfiguracionPartida,
        CancellationToken ct = default);

    /// <summary>Crea el emparejamiento que une dos solicitudes con su partida.</summary>
    Task AgregarEmparejamientoAsync(EmparejamientoNuevoDatos emparejamiento, CancellationToken ct = default);
}