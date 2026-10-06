namespace Chess.Api.Auth;

/// <summary>
/// Configuración JWT (sección <c>Jwt</c>). El secreto vive en la configuración
/// de ASP.NET Core, nunca en el código fuente: desarrollo en
/// <c>appsettings.Development.json</c>; producción debe proveerlo mediante
/// variable de entorno (<c>Jwt__Secret</c>) o Secret Manager.
/// </summary>
public sealed class JwtOptions
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "Jwt";

    /// <summary>HS256 requiere una clave de al menos 256 bits (32 bytes).</summary>
    public const int LongitudMinimaSecreto = 32;

    public string? Secret { get; set; }

    public string? Issuer { get; set; }

    public string? Audience { get; set; }

    /// <summary>Tiempo de vida del token (minutos).</summary>
    public int ExpirationMinutes { get; set; } = 60;
}