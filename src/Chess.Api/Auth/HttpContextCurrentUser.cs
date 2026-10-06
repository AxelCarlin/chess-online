using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;

namespace Chess.Api.Auth;

/// <summary>
/// Implementación de <see cref="ICurrentUser"/> para la API: el identificador se
/// extrae del claim <c>sub</c> del token autenticado (JWT), nunca de datos que el
/// cliente envíe en la petición.
/// </summary>
public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _acceso;

    public HttpContextCurrentUser(IHttpContextAccessor acceso) => _acceso = acceso;

    public int? IdUsuario
    {
        get
        {
            var principal = _acceso.HttpContext?.User;
            var sub = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(sub, out var id) ? id : null;
        }
    }
}