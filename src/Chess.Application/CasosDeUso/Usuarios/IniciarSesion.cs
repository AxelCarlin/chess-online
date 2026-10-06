using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Usuarios;

public sealed record IniciarSesionCommand(string Correo, string Contrasena);

/// <summary>
/// Valida credenciales contra el hash almacenado. Devuelve la identidad del
/// usuario; la emisión de un token/establecimiento de sesión corresponde a la
/// capa API (autenticación real queda fuera de esta fase). Un correo que no
/// existe se reporta distinto a una contraseña incorrecta para poder debuggear.
/// </summary>
public sealed class IniciarSesion
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IContrasenaHasher _hasher;

    public IniciarSesion(IUsuarioRepository usuarios, IContrasenaHasher hasher)
    {
        _usuarios = usuarios;
        _hasher = hasher;
    }

    public async Task<Result<UsuarioDto>> EjecutarAsync(
        IniciarSesionCommand cmd,
        CancellationToken ct = default)
    {
        var usuario = await _usuarios.BuscarPorCorreoAsync(
            cmd.Correo.Trim().ToLowerInvariant(), ct).ConfigureAwait(false);
        if (usuario is null)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.UsuarioInexistente,
                "El usuario no existe."));
        }

        if (!_hasher.VerificarContrasena(cmd.Contrasena, usuario.ContrasenaHash))
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.CredencialesInvalidas,
                "Credenciales inválidas."));
        }

        return Result.Success(new UsuarioDto(usuario.Id, usuario.Nombre, usuario.Correo));
    }
}