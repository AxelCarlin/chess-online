using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Usuarios;

public sealed record IniciarSesionCommand(string Correo, string Contrasena);

/// <summary>
/// Valida credenciales contra el hash almacenado y devuelve la identidad del
/// usuario; la emisión del token/establecimiento de sesión corresponde a la
/// capa API. El fallo es genérico (Fase 9): un correo inexistente y una
/// contraseña incorrecta producen exactamente el mismo error para no revelar
/// qué parte de las credenciales falló y evitar enumeración de usuarios.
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
            cmd.Correo?.Trim().ToLowerInvariant() ?? string.Empty, ct).ConfigureAwait(false);

        // Respuesta idéntica para correo inexistente, contraseña incorrecta o
        // cuenta borrada/inactiva: el cliente no debe poder distinguir el motivo.
        // La comprobación de estado (Ronda T) impide que una cuenta desactivada
        // obtenga un token nuevo.
        var contrasena = cmd.Contrasena ?? string.Empty;
        if (usuario is null
            || !_hasher.VerificarContrasena(contrasena, usuario.ContrasenaHash)
            || usuario.Estatus != 1
            || usuario.IdEstadoUsuario != ParametrosAplicacion.IdEstadoUsuarioActivo)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.CredencialesInvalidas,
                "Correo o contraseña incorrectos."));
        }

        return Result.Success(new UsuarioDto(usuario.Id, usuario.Nombre, usuario.Correo));
    }
}