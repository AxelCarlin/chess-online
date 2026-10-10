using Chess.Application.Abstractions.Persistence;

namespace Chess.Application.CasosDeUso.Usuarios;

/// <summary>Cierra todas las sesiones del usuario ("cerrar sesión en todos los dispositivos").</summary>
public sealed record CerrarTodasLasSesionesCommand(int IdUsuario);

/// <summary>
/// Revoca todas las sesiones activas del usuario. Pensado para "cerrar sesión en
/// todos los dispositivos" y como base del cambio de contraseña (U3). Devuelve
/// el número de sesiones cerradas.
/// </summary>
public sealed class CerrarTodasLasSesiones
{
    private readonly ISesionUsuarioRepository _sesiones;

    public CerrarTodasLasSesiones(ISesionUsuarioRepository sesiones) => _sesiones = sesiones;

    public Task<int> EjecutarAsync(CerrarTodasLasSesionesCommand cmd, CancellationToken ct = default) =>
        _sesiones.CerrarTodasAsync(cmd.IdUsuario, ct);
}
