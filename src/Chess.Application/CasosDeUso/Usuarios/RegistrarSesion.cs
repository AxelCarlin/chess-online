using Chess.Application.Abstractions.Persistence;

namespace Chess.Application.CasosDeUso.Usuarios;

/// <summary>
/// Sesión recién emitida por el login: el jti del JWT más los metadatos del
/// cliente (IP y agente). La emisión del token corresponde a la capa API.
/// </summary>
public sealed record RegistrarSesionCommand(
    int IdUsuario,
    string Jti,
    DateTime FechaInicio,
    DateTime FechaExpiracion,
    string? DireccionIp,
    string? AgenteUsuario);

/// <summary>
/// Registra la sesión emitida al iniciar sesión para habilitar su revocación
/// dirigida (Ronda U). Antes de insertar purga las sesiones ya expiradas del
/// usuario: acota el crecimiento de <c>SesionUsuario</c> sin un job en segundo
/// plano. No decide autenticación: solo persiste el vínculo jti → usuario.
/// </summary>
public sealed class RegistrarSesion
{
    private readonly ISesionUsuarioRepository _sesiones;

    public RegistrarSesion(ISesionUsuarioRepository sesiones) => _sesiones = sesiones;

    public async Task EjecutarAsync(RegistrarSesionCommand cmd, CancellationToken ct = default)
    {
        await _sesiones.LimpiarExpiradasAsync(cmd.IdUsuario, DateTime.UtcNow, ct).ConfigureAwait(false);

        await _sesiones.AgregarAsync(
            new SesionUsuarioDatos(
                cmd.Jti,
                cmd.IdUsuario,
                cmd.FechaInicio,
                cmd.FechaExpiracion,
                cmd.DireccionIp,
                cmd.AgenteUsuario),
            ct).ConfigureAwait(false);
    }
}
