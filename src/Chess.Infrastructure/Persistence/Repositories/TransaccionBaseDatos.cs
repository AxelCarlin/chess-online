using Chess.Application.Abstractions.Persistence;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Materializa <see cref="ITransaccionBaseDatos"/> con la transacción relacional
/// de EF Core (BeginTransactionAsync sobre el mismo <see cref="ChessDbContext"/>
/// scoped que comparten los repositorios). Si la operación lanza una excepción,
/// el using la revierte: ninguna escritura queda persistida.
///
/// Cuando ya hay una transacción activa en el mismo DbContext (llamada anidada,
/// p. ej. EmparejarSolicitudes dentro de SolicitarEmparejamiento, o CrearPartida
/// dentro del cruce), se reutiliza en lugar de abrir una nueva: así varias
/// operaciones pueden compartir un único límite transaccional sin cambiar el
/// contrato (una sola operación por llamada; no es un unit-of-work).
/// </summary>
public sealed class TransaccionBaseDatos : ITransaccionBaseDatos
{
    private readonly ChessDbContext _db;

    public TransaccionBaseDatos(ChessDbContext db) => _db = db;

    public async Task<T> EjecutarEnTransaccionAsync<T>(
        Func<Task<T>> operacion,
        CancellationToken ct = default)
    {
        if (_db.Database.CurrentTransaction is not null)
        {
            // El llamador ya abrió una transacción sobre este DbContext: ejecutar
            // en ella (el cierre/confirmación lo realiza el llamador poseedor).
            return await operacion().ConfigureAwait(false);
        }

        await using var transaccion = await _db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        var resultado = await operacion().ConfigureAwait(false);
        await transaccion.CommitAsync(ct).ConfigureAwait(false);
        return resultado;
    }
}