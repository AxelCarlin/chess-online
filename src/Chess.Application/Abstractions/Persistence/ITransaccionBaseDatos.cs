namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Ejecuta una operación dentro de una transacción de base de datos. Es una
/// ayuda concreta para operaciones que persisten varias escrituras de forma
/// atómica (p. ej. RealizarMovimiento: movimiento + finalización de partida).
/// NO es un unit-of-work: no administra repositorios ni cambios pendientes;
/// solo delinea el límite transaccional que Infrastructure materializa con la
/// transacción de su proveedor (BeginTransaction de EF Core).
/// </summary>
public interface ITransaccionBaseDatos
{
    /// <summary>Ejecuta <paramref name="operacion"/> en una transacción; si
    /// falla, ninguna de sus escrituras queda persistida.</summary>
    Task<T> EjecutarEnTransaccionAsync<T>(Func<Task<T>> operacion, CancellationToken ct = default);
}