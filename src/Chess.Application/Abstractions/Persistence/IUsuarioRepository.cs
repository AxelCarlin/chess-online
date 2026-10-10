namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Contrato de persistencia de usuarios, orientado SOLO a las necesidades de
/// los casos de uso actuales: registrar, iniciar sesión y validar existencia.
/// No es un repositorio CRUD genérico.
/// </summary>
public interface IUsuarioRepository
{
    Task<UsuarioDatos?> BuscarPorCorreoAsync(string correo, CancellationToken ct = default);

    Task<UsuarioDatos?> BuscarPorIdAsync(int idUsuario, CancellationToken ct = default);

    /// <summary>
    /// Indica si la cuenta existe y está operativa (no borrada ni inactiva). La
    /// usan la revalidación de cada petición autenticada y el propio login para no
    /// aceptar tokens/credenciales de cuentas dadas de baja.
    /// </summary>
    Task<bool> EstaActivoAsync(int idUsuario, CancellationToken ct = default);

    /// <summary>
    /// Actualiza el hash de la contraseña del usuario y su fecha de modificación.
    /// No valida la contraseña anterior: esa regla vive en el caso de uso.
    /// </summary>
    Task ActualizarHashAsync(int idUsuario, string nuevoHash, CancellationToken ct = default);

    /// <summary>Crea el usuario y devuelve el Id asignado.</summary>
    Task<int> AgregarAsync(UsuarioDatos usuario, CancellationToken ct = default);
}