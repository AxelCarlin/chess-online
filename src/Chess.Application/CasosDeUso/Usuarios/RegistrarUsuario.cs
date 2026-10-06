using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Usuarios;

public sealed record RegistrarUsuarioCommand(string Nombre, string Correo, string Contrasena);

/// <summary>
/// Registra un usuario. Como el esquema exige <c>IdUsuarioCrea</c> y no existe
/// quién lo haya creado, la nueva fila la firma el usuario sistema (decisión
/// de Fase 2). No emite tokens: la autenticación real es responsabilidad de API.
/// </summary>
public sealed class RegistrarUsuario
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IContrasenaHasher _hasher;

    public RegistrarUsuario(IUsuarioRepository usuarios, IContrasenaHasher hasher)
    {
        _usuarios = usuarios;
        _hasher = hasher;
    }

    public async Task<Result<UsuarioDto>> EjecutarAsync(
        RegistrarUsuarioCommand cmd,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cmd.Nombre) ||
            string.IsNullOrWhiteSpace(cmd.Correo) ||
            string.IsNullOrWhiteSpace(cmd.Contrasena))
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.OperacionInvalida,
                "Nombre, correo y contraseña son obligatorios."));
        }

        var correo = cmd.Correo.Trim().ToLowerInvariant();
        var existente = await _usuarios.BuscarPorCorreoAsync(correo, ct).ConfigureAwait(false);
        if (existente is not null)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.CorreoOcupado,
                $"El correo '{correo}' ya está registrado."));
        }

        var id = await _usuarios.AgregarAsync(new UsuarioDatos(
            Id: 0,
            Nombre: cmd.Nombre.Trim(),
            Correo: correo,
            ContrasenaHash: _hasher.HashContrasena(cmd.Contrasena),
            IdEstadoUsuario: ParametrosAplicacion.IdEstadoUsuarioActivo,
            IdUsuarioCrea: ParametrosAplicacion.IdUsuarioSistema), ct).ConfigureAwait(false);

        return Result.Success(new UsuarioDto(id, cmd.Nombre.Trim(), correo));
    }
}