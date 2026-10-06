using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

/// <summary>
/// Punto de entrada EF Core a la base existente (database-first).
/// Fase 3: solo conexión; las entidades de las 37 tablas se agregan
/// en la fase de mapeo database-first, no aquí.
/// </summary>
public class ChessDbContext(DbContextOptions<ChessDbContext> options) : DbContext(options)
{
}
