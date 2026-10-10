namespace Chess.Api.Realtime;

/// <summary>
/// Registra, por conexión SignalR, la acción que la fuerza a cerrarse desde el
/// servidor (<c>HubCallerContext.Abort</c>). Es la pieza que permite materializar
/// la revocación de sesión sobre conexiones <b>ya establecidas</b>: la
/// autenticación JWT solo se evalúa en el handshake, no en cada invocación del
/// hub, así que un token revocado seguiría operando mientras la conexión siga
/// viva.
///
/// Estado exclusivamente en memoria del proceso (igual que las conexiones): no
/// se persiste. Con un backplane de escalado horizontal haría falta propagar el
/// cierre entre nodos (fuera de alcance).
/// </summary>
public interface IAbortadorConexiones
{
    /// <summary>
    /// Asocia a una conexión la acción que la aborta. La acción la provee el hub
    /// en <c>OnConnectedAsync</c> (su <c>Context</c>); se invoca luego desde
    /// fuera del hub.
    /// </summary>
    void Registrar(string connectionId, Action abortar);

    /// <summary>Olvida la conexión (al desconectar), evitando retener el delegado.</summary>
    void Quitar(string connectionId);

    /// <summary>
    /// Aborta la conexión si estaba registrada. Devuelve <c>true</c> si se
    /// encontró y se ejecutó la acción. Idempotente: un segundo intento
    /// devuelve <c>false</c> sin efecto.
    /// </summary>
    bool Abortar(string connectionId);
}
