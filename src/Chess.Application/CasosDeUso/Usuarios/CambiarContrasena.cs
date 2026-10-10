using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Usuarios;

/// <summary>Cambio de contraseña del usuario autenticado (actual + nueva).</summary>
public sealed record CambiarContrasenaCommand(int IdUsuario, string ContrasenaActual, string ContrasenaNueva);

/// <summary>
/// Cambia la contraseña del usuario autenticado: verifica la contraseña actual,
/// valida y hashea la nueva y revoca TODAS las sesiones del usuario. Revocar
/// dentro del caso de uso garantiza que ningún llamador pueda olvidarlo. El
/// dispositivo que cambia la contraseña recibe un token nuevo en la capa API.
/// </summary>
public sealed class CambiarContrasena
{
    private readonly IUsuarioRepository _usuarios;
    private readonly ISesionUsuarioRepository _sesiones;
    private readonly IContrasenaHasher _hasher;

    public CambiarContrasena(
        IUsuarioRepository usuarios,
        ISesionUsuarioRepository sesiones,
        IContrasenaHasher hasher)
    {
        _usuarios = usuarios;
        _sesiones = sesiones;
        _hasher = hasher;
    }

    public async Task<Result<UsuarioDto>> EjecutarAsync(
        CambiarContrasenaCommand cmd,
        CancellationToken ct = default)
    {
        var nueva = cmd.ContrasenaNueva ?? string.Empty;
        if (nueva.Length is < 8 or > 128)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.OperacionInvalida,
                "La nueva contraseña debe tener entre 8 y 128 caracteres."));
        }

        var usuario = await _usuarios.BuscarPorIdAsync(cmd.IdUsuario, ct).ConfigureAwait(false);
        if (usuario is null)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.UsuarioInexistente,
                "El usuario no existe."));
        }

        if (!_hasher.VerificarContrasena(cmd.ContrasenaActual ?? string.Empty, usuario.ContrasenaHash))
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.ContrasenaActualIncorrecta,
                "La contraseña actual es incorrecta."));
        }

        await _usuarios.ActualizarHashAsync(usuario.Id, _hasher.HashContrasena(nueva), ct).ConfigureAwait(false);

        // Cambiar la contraseña invalida todas las sesiones: cualquier token
        // emitido antes deja de valer (el actual se reemitirá en la capa API).
        await _sesiones.CerrarTodasAsync(usuario.Id, ct).ConfigureAwait(false);

        return Result.Success(new UsuarioDto(usuario.Id, usuario.Nombre, usuario.Correo));
    }
}
