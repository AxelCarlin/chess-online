namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Datos de usuario que los casos de uso necesitan leer/guardar. Forma de
/// frontera con la persistencia (NO es una entidad EF ni un DTO de API).
/// </summary>
public sealed record UsuarioDatos(
    int Id,
    string Nombre,
    string Correo,
    string ContrasenaHash,
    int IdEstadoUsuario,
    int IdUsuarioCrea,
    int Estatus = 1);