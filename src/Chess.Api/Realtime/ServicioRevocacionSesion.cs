using Chess.Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Realtime;

/// <summary>
/// Implementa <see cref="IServicioRevocacionSesion"/> sobre el estado en memoria
/// del proceso: localiza las conexiones activas (registro), notifica al cliente
/// con <see cref="IHubContext{THub}"/> y fuerza el cierre con
/// <see cref="IAbortadorConexiones"/>. Se notifica antes de abortar para que al
/// cliente le llegue el motivo; si la notificación falla, se aborta igualmente
/// (el cierre es la garantía de seguridad, la notificación es cortesía).
/// </summary>
public sealed class ServicioRevocacionSesion : IServicioRevocacionSesion
{
    private readonly IRegistroConexionesActivas _registro;
    private readonly IAbortadorConexiones _abortador;
    private readonly IHubContext<ChessHub> _hub;
    private readonly ILogger<ServicioRevocacionSesion> _log;

    public ServicioRevocacionSesion(
        IRegistroConexionesActivas registro,
        IAbortadorConexiones abortador,
        IHubContext<ChessHub> hub,
        ILogger<ServicioRevocacionSesion> log)
    {
        _registro = registro;
        _abortador = abortador;
        _hub = hub;
        _log = log;
    }

    public async Task CerrarSesionAsync(int idUsuario, string jti, string motivo, CancellationToken ct = default)
    {
        foreach (var connectionId in _registro.ObtenerConnectionIdsPorJti(idUsuario, jti))
        {
            await NotificarYCerrarAsync(connectionId, motivo, ct).ConfigureAwait(false);
        }
    }

    public async Task CerrarTodasAsync(int idUsuario, string motivo, CancellationToken ct = default)
    {
        foreach (var connectionId in _registro.ObtenerConnectionIds(idUsuario))
        {
            await NotificarYCerrarAsync(connectionId, motivo, ct).ConfigureAwait(false);
        }
    }

    private async Task NotificarYCerrarAsync(string connectionId, string motivo, CancellationToken ct)
    {
        try
        {
            await _hub.Clients.Client(connectionId)
                .SendAsync("SesionRevocada", new SesionRevocadaEvento(motivo, DateTime.UtcNow), ct)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // El transporte puede haberse caído entre la lectura del registro y
            // el envío: se registra y se continúa con el cierre.
            _log.LogDebug(ex, "No se pudo notificar la revocación a la conexión {ConnectionId}.", connectionId);
        }

        _abortador.Abortar(connectionId);
    }
}
