namespace Chess.Application.Contracts;

/// <summary>Datos expuestos de un usuario (registro e inicio de sesión).</summary>
public sealed record UsuarioDto(int Id, string Nombre, string Correo);