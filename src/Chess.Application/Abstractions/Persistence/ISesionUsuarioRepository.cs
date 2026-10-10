namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Contrato de persistencia de sesiones sobre la tabla existente
/// <c>SesionUsuario</c>, orientado a la revocación dirigida de tokens (Ronda U):
/// registrar la sesión al iniciar sesión, comprobar que sigue activa en cada
/// petición y cerrarla(s) explícitamente. No es un repositorio CRUD genérico.
/// </summary>
public interface ISesionUsuarioRepository
{
    /// <summary>Registra la sesión recién emitida (<c>Token</c> = jti del JWT).</summary>
    Task AgregarAsync(SesionUsuarioDatos sesion, CancellationToken ct = default);

    /// <summary>
    /// Verdadero si existe una sesión activa y vigente para el par
    /// (<paramref name="jti"/>, <paramref name="idUsuario"/>). Usa el índice único
    /// de <c>Token</c>, por lo que es un lookup barato por clave secundaria.
    /// </summary>
    Task<bool> SesionActivaAsync(string jti, int idUsuario, CancellationToken ct = default);

    /// <summary>
    /// Cierra (marca inactiva) la sesión identificada por su jti para el usuario.
    /// Devuelve el número de filas afectadas; idempotente.
    /// </summary>
    Task<int> CerrarPorJtiAsync(string jti, int idUsuario, CancellationToken ct = default);

    /// <summary>
    /// Cierra todas las sesiones activas del usuario (p. ej. cambio de contraseña
    /// o "cerrar sesión en todos los dispositivos"). Devuelve las filas afectadas.
    /// </summary>
    Task<int> CerrarTodasAsync(int idUsuario, CancellationToken ct = default);

    /// <summary>
    /// Elimina las sesiones ya expiradas del usuario. Purga oportunista para
    /// acotar el crecimiento de la tabla sin un job en segundo plano.
    /// </summary>
    Task<int> LimpiarExpiradasAsync(int idUsuario, DateTime ahora, CancellationToken ct = default);
}
