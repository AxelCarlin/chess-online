using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Chess.Api.Auth;

/// <summary>
/// Extracción del identificador de usuario desde los claims del principal
/// autenticado. Fuente única de verdad compartida por la capa HTTP
/// (<see cref="HttpContextCurrentUser"/>) y por el hub de SignalR (que lee
/// <c>HubCallerContext.User</c>, el mismo ClaimsPrincipal que produce el JWT).
/// </summary>
internal static class ClaimsIdentityExtensions
{
    /// <summary>
    /// Id del usuario desde el claim <c>sub</c> del JWT, o <c>null</c> si el
    /// principal es anónimo o el claim no es un entero. Nunca se confía en datos
    /// que el cliente envíe en el body, query o cabeceras.
    /// </summary>
    public static int? ObtenerIdUsuario(this ClaimsPrincipal? principal)
    {
        var sub = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(sub, out var id) ? id : null;
    }

    /// <summary>
    /// Identificador de la sesión (<c>jti</c>) del JWT, o <c>null</c> si el
    /// principal es anónimo o el claim no está presente (p. ej. un token emitido
    /// antes de la Ronda U). Se usa para validar/revocar la sesión concreta.
    /// </summary>
    public static string? ObtenerJti(this ClaimsPrincipal? principal) =>
        principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
}