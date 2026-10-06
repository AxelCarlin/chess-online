using Chess.Application.Abstractions;

namespace Chess.Api.Auth;

/// <summary>
/// Implementación de <see cref="ICurrentUser"/> para la API: el identificador se
/// extrae del claim <c>sub</c> del token autenticado (JWT), nunca de datos que el
/// cliente envíe en la petición. La extracción del claim vive en
/// <see cref="ClaimsIdentityExtensions"/> (compartida con el hub de SignalR).
/// </summary>
public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _acceso;

    public HttpContextCurrentUser(IHttpContextAccessor acceso) => _acceso = acceso;

    public int? IdUsuario => _acceso.HttpContext?.User.ObtenerIdUsuario();
}