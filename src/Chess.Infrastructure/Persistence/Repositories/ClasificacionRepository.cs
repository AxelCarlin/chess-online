using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia de la clasificación Elo sobre el esquema existente
/// (<c>ClasificacionUsuario</c> / <c>HistorialClasificacion</c>).
/// </summary>
/// <remarks>
/// Fase 0 (estabilización): lecturas y CRUD mecánico. La liquidación
/// transaccional posterior a una partida (cálculo Elo, bloqueo pesimista,
/// empate y límites de rating) se implementa en la Fase 16.
/// </remarks>
public sealed class ClasificacionRepository : IClasificacionRepository
{
    private const int SistemaClasificacionElo = 1;

    private readonly ChessDbContext _db;

    public ClasificacionRepository(ChessDbContext db) => _db = db;

    public async Task<ClasificacionUsuarioDatos?> ObtenerPorIdAsync(
        int idUsuario,
        int idSistemaClasificacion = SistemaClasificacionElo,
        CancellationToken ct = default)
    {
        var entity = await _db.ClasificacionesUsuario
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.IdUsuario == idUsuario &&
                c.IdSistemaClasificacion == idSistemaClasificacion &&
                c.Estatus == 1, ct);

        return entity is null ? null : Mapear(entity);
    }

    public async Task CrearAsync(ClasificacionUsuarioDatos entidad, CancellationToken ct = default)
    {
        _db.ClasificacionesUsuario.Add(new ClasificacionUsuarioEntity
        {
            IdUsuario = entidad.IdUsuario,
            IdSistemaClasificacion = SistemaClasificacionElo,
            Puntuacion = entidad.Puntuacion,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = entidad.IdUsuario,
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task ActualizarAsync(ClasificacionUsuarioDatos entidad, CancellationToken ct = default)
    {
        var entity = await _db.ClasificacionesUsuario.FirstOrDefaultAsync(c =>
            c.IdUsuario == entidad.IdUsuario &&
            c.IdSistemaClasificacion == SistemaClasificacionElo, ct);

        if (entity is null)
        {
            return;
        }

        entity.Puntuacion = entidad.Puntuacion;
        entity.FechaModificacion = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
    }

    public async Task<(List<ClasificacionUsuarioDatos> Items, int Total)> ObtenerPaginadoAsync(
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var query = _db.ClasificacionesUsuario
            .AsNoTracking()
            .Where(c => c.Estatus == 1);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(c => c.Puntuacion)
            .ThenBy(c => c.IdUsuario)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ClasificacionUsuarioDatos
            {
                IdUsuario = c.IdUsuario,
                Puntuacion = c.Puntuacion,
                FechaCreacion = c.FechaCreacion,
                FechaModificacion = c.FechaModificacion,
                Estatus = c.Estatus,
            })
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<bool> ExisteHistorialParaPartidaAsync(
        int idPartida,
        int idSistemaClasificacion = SistemaClasificacionElo,
        CancellationToken ct = default)
        => _db.HistorialesClasificacion.AnyAsync(h =>
            h.IdPartida == idPartida &&
            h.IdSistemaClasificacion == idSistemaClasificacion, ct);

    private static ClasificacionUsuarioDatos Mapear(ClasificacionUsuarioEntity entity) => new()
    {
        IdUsuario = entity.IdUsuario,
        Puntuacion = entity.Puntuacion,
        FechaCreacion = entity.FechaCreacion,
        FechaModificacion = entity.FechaModificacion,
        Estatus = entity.Estatus,
    };
}
