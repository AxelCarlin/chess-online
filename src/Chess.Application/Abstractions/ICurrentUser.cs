namespace Chess.Application.Abstractions;

/// <summary>
/// Acceso al usuario autenticado de la petición actual. La identidad se deriva
/// del contexto de autenticación establecido por el host (en la API, los claims
/// del JWT), nunca de datos que el cliente envíe en el cuerpo, query o cabeceras.
/// La implementación concreta vive en la capa API (HttpContext → claims).
/// </summary>
public interface ICurrentUser
{
    /// <summary>Id del usuario autenticado, o <c>null</c> si la petición es anónima.</summary>
    int? IdUsuario { get; }
}