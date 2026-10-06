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

    /// <summary>Crea el usuario y devuelve el Id asignado.</summary>
    Task<int> AgregarAsync(UsuarioDatos usuario, CancellationToken ct = default);
}