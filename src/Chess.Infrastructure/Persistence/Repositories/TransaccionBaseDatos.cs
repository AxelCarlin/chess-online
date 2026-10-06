using Chess.Application.Abstractions.Persistence;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Materializa <see cref="ITransaccionBaseDatos"/> con la transacción relacional
/// de EF Core (BeginTransactionAsync sobre el mismo <see cref="ChessDbContext"/>
/// scoped que comparten los repositorios). Si la operación lanza una excepción,
/// el using la revierte: ninguna escritura queda persistida.
/// </summary>
public sealed class TransaccionBaseDatos : ITransaccionBaseDatos
{
    private readonly ChessDbContext _db;

    public TransaccionBaseDatos(ChessDbContext db) => _db = db;

    public async Task<T> EjecutarEnTransaccionAsync<T>(
        Func<Task<T>> operacion,
        CancellationToken ct = default)
    {
        await using var transaccion = await _db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        var resultado = await operacion().ConfigureAwait(false);
        await transaccion.CommitAsync(ct).ConfigureAwait(false);
        return resultado;
    }
}