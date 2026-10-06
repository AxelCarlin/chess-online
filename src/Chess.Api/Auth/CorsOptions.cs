namespace Chess.Api.Auth;

/// <summary>
/// Configuración CORS (sección <c>Cors</c>). Configuración temporal: el
/// frontend Vue todavía no tiene URL definitiva; por defecto se permite el
/// origen de desarrollo de Vite. Cuando exista la URL real de despliegue se
/// ajustará la lista — nunca se abre CORS con <c>AllowAnyOrigin</c>.
/// </summary>
public sealed class CorsOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "Cors";

    /// <summary>Nombre de la política CORS registrada.</summary>
    public const string NombrePolitica = "AjedrezOnline";

    /// <summary>Orígenes permitidos (con protocolo y puerto).</summary>
    public string[] OriginsPermitidos { get; set; } =
    [
        // Escenario real de desarrollo: servidor Vite de la SPA Vue.
        "http://localhost:5173",
    ];
}