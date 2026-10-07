namespace Chess.Api.Realtime;

/// <summary>Registro en memoria de la desconexión pendiente de un participante de partida.</summary>
public sealed record DesconexionPartida(
    int IdPartida,
    int IdUsuario,
    DateTime FechaDesconexion,
    DateTime FechaLimite);

/// <summary>
/// Control de desconexiones y período de gracia para partidas activas.
/// Mantiene en memoria las desconexiones temporales sin saturar PostgreSQL;
/// el BackgroundService Watchdog evalúa periódicamente las expiraciones.
/// </summary>
public interface IGestorDesconexionesPartida
{
    int GraciaSegundosPorDefecto { get; }

    void RegistrarDesconexion(int idPartida, int idUsuario, TimeSpan? gracia = null);

    bool CancelarDesconexion(int idPartida, int idUsuario);

    bool EstaDesconectado(int idPartida, int idUsuario);

    DesconexionPartida? ObtenerDesconexion(int idPartida, int idUsuario);

    IReadOnlyList<DesconexionPartida> ObtenerDesconexionesExpiradas(DateTime ahora);

    void RemoverDesconexion(int idPartida, int idUsuario);

    void Limpiar();
}
