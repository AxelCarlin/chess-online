namespace Chess.Api.Realtime;

/// <summary>
/// Motivos de revocación propagados al cliente en el evento <c>SesionRevocada</c>.
/// Son valores estables (contrato con el frontend), no cadenas ad-hoc.
/// </summary>
public static class MotivoRevocacionSesion
{
    public const string SesionCerrada = "sesion-cerrada";
    public const string TodasLasSesiones = "todas-las-sesiones";
    public const string ContrasenaCambiada = "contrasena-cambiada";
}

/// <summary>Evento que recibe el cliente justo antes de cerrarse su conexión.</summary>
public sealed record SesionRevocadaEvento(string Motivo, DateTime FechaServidor);

/// <summary>
/// Propaga la revocación de una sesión (ya efectiva en PostgreSQL) a las
/// conexiones SignalR vivas: notifica al cliente y fuerza el cierre del
/// servidor. Sin esto, un token revocado en la API REST seguiría pudiendo
/// invocar métodos del hub hasta que el transporte cayera por sí solo.
/// </summary>
public interface IServicioRevocacionSesion
{
    /// <summary>Cierra las conexiones asociadas a una sesión (jti) concreta de un usuario.</summary>
    Task CerrarSesionAsync(int idUsuario, string jti, string motivo, CancellationToken ct = default);

    /// <summary>Cierra todas las conexiones activas de un usuario.</summary>
    Task CerrarTodasAsync(int idUsuario, string motivo, CancellationToken ct = default);
}
