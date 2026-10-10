using Chess.Application.Abstractions.Persistence;

namespace Chess.Application.CasosDeUso.Usuarios;

/// <summary>Cierra la sesión concreta identificada por el jti del token actual.</summary>
public sealed record CerrarSesionCommand(int IdUsuario, string Jti);

/// <summary>
/// Revoca una única sesión (el "logout" del dispositivo actual) marcándola como
/// inactiva. A partir de ahí la revalidación de cada petición rechaza ese token
/// aunque siga firmado y vigente. Devuelve las filas afectadas (idempotente: 0
/// si la sesión ya estaba cerrada).
/// </summary>
public sealed class CerrarSesion
{
    private readonly ISesionUsuarioRepository _sesiones;

    public CerrarSesion(ISesionUsuarioRepository sesiones) => _sesiones = sesiones;

    public Task<int> EjecutarAsync(CerrarSesionCommand cmd, CancellationToken ct = default) =>
        _sesiones.CerrarPorJtiAsync(cmd.Jti, cmd.IdUsuario, ct);
}
