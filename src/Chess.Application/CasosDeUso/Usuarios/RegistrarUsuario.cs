using System.Net.Mail;
using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Usuarios;

public sealed record RegistrarUsuarioCommand(string Nombre, string Correo, string Contrasena);

/// <summary>
/// Registra un usuario con los datos validados y la contraseña hasheada (PBKDF2)
/// a través de <see cref="IContrasenaHasher"/>; nunca se almacena en texto plano.
/// Como el esquema exige <c>IdUsuarioCrea</c> y no existe quién lo haya creado,
/// la nueva fila la firma el usuario sistema (decisión de Fase 2). No emite
/// tokens: la emisión del token tras el login corresponde a la capa API.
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
        // Defensivo: la API puede llegar con campos nulos si el cliente omite propiedades.
        var nombre = cmd.Nombre?.Trim() ?? string.Empty;
        var correo = cmd.Correo?.Trim().ToLowerInvariant() ?? string.Empty;
        var contrasena = cmd.Contrasena ?? string.Empty;

        if (nombre.Length is < 2 or > 100)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.OperacionInvalida,
                "El nombre debe tener entre 2 y 100 caracteres."));
        }

        if (correo.Length is 0 or > 150 || !MailAddress.TryCreate(correo, out _))
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.OperacionInvalida,
                "El correo no tiene un formato válido."));
        }

        if (contrasena.Length is < 8 or > 128)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.OperacionInvalida,
                "La contraseña debe tener entre 8 y 128 caracteres."));
        }

        var existente = await _usuarios.BuscarPorCorreoAsync(correo, ct).ConfigureAwait(false);
        if (existente is not null)
        {
            return Result.Failure<UsuarioDto>(new(
                ErrorCode.CorreoOcupado,
                $"El correo '{correo}' ya está registrado."));
        }

        var id = await _usuarios.AgregarAsync(new UsuarioDatos(
            Id: 0,
            Nombre: nombre,
            Correo: correo,
            ContrasenaHash: _hasher.HashContrasena(contrasena),
            IdEstadoUsuario: ParametrosAplicacion.IdEstadoUsuarioActivo,
            IdUsuarioCrea: ParametrosAplicacion.IdUsuarioSistema), ct).ConfigureAwait(false);

        return Result.Success(new UsuarioDto(id, nombre, correo));
    }
}