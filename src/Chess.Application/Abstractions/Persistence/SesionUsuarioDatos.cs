namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Datos de una sesión de usuario que los casos de uso entregan a la
/// persistencia. Forma de frontera (NO es una entidad EF ni un DTO de API).
/// <para>
/// <c>Token</c> transporta el <c>jti</c> del JWT (el identificador único de la
/// sesión), nunca el JWT completo: un volcado de la base de datos no entrega una
/// credencial usable.
/// </para>
/// </summary>
public sealed record SesionUsuarioDatos(
    string Token,
    int IdUsuario,
    DateTime FechaInicio,
    DateTime FechaExpiracion,
    string? DireccionIp,
    string? AgenteUsuario);
