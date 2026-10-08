using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia de movimientos sobre <c>Movimiento</c>. El FEN viaja con cada
/// movimiento (decisión Fase 6): la última posición se reconstruye leyendo el
/// último registro. Las casillas se guardan por id (<c>Mapeos</c>) y se devuelven
/// por nombre algebraico como esperan los casos de uso.
/// </summary>
public sealed class MovimientoRepository : IMovimientoRepository
{
    private readonly ChessDbContext _db;

    public MovimientoRepository(ChessDbContext db) => _db = db;

    public async Task<MovimientoDatos?> ObtenerUltimoAsync(int idPartida, CancellationToken ct = default)
    {
        var entidad = await _db.Movimientos
            .AsNoTracking()
            .Where(m => m.IdPartida == idPartida)
            .OrderByDescending(m => m.Numero)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        return entidad is null ? null : AMovimientoDatos(entidad);
    }

    public async Task<List<MovimientoDatos>> ObtenerPorIdPartidaAsync(int idPartida, CancellationToken ct = default)
    {
        var filas = await _db.Movimientos
            .AsNoTracking()
            .Where(m => m.IdPartida == idPartida)
            .OrderBy(m => m.Numero)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return filas.Select(AMovimientoDatos).ToList();
    }

    public async Task<MovimientoDatos?> ObtenerPorNumeroAsync(int idPartida, int numero, CancellationToken ct = default)
    {
        var entidad = await _db.Movimientos
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.IdPartida == idPartida && m.Numero == numero, ct)
            .ConfigureAwait(false);

        return entidad is null ? null : AMovimientoDatos(entidad);
    }

    public async Task AgregarAsync(MovimientoDatos movimiento, CancellationToken ct = default)
    {
        var entidad = new MovimientoEntity
        {
            IdPartida = movimiento.IdPartida,
            Numero = movimiento.Numero,
            Notacion = movimiento.Notacion,
            FEN = movimiento.Fen,
            IdUsuario = movimiento.IdUsuario,
            IdColorPieza = Mapeos.ColorAId(movimiento.Color),
            IdTipoMovimiento = (int)movimiento.TipoMovimiento,
            IdCasillaOrigen = Mapeos.CasillaAId(movimiento.CasillaOrigen),
            IdCasillaDestino = Mapeos.CasillaAId(movimiento.CasillaDestino),
            IdTipoPiezaPromocion = movimiento.Promocion is { } promocion ? Mapeos.PiezaAId(promocion) : null,
            FechaMovimiento = DateTime.UtcNow,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = movimiento.IdUsuario,
        };

        _db.Movimientos.Add(entidad);
        try
        {
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (EsConflictoDeNumero(ex))
        {
            // Defense-in-depth: la serialización FOR UPDATE de la pieza evita
            // llegar aquí, pero la restricción única (IdPartida, Numero) es la
            // última línea; si se violó, es un conflicto de concurrencia.
            throw new ConflictoConcurrenciaException(
                "La persistencia del movimiento colisionó por concurrencia (mismo número en la partida).", ex);
        }
    }

    private static bool EsConflictoDeNumero(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: "23505" }
        && (ex.InnerException as PostgresException)?.ConstraintName?.StartsWith("Movimiento_IdPartida_Numero", StringComparison.Ordinal) == true;

    private static MovimientoDatos AMovimientoDatos(MovimientoEntity e) =>
        new(
            e.IdPartida,
            e.Numero,
            e.Notacion,
            e.FEN,
            e.IdUsuario,
            Mapeos.IdAColor(e.IdColorPieza),
            (TipoMovimiento)e.IdTipoMovimiento,
            Mapeos.IdACasilla(e.IdCasillaOrigen),
            Mapeos.IdACasilla(e.IdCasillaDestino),
            Mapeos.IdAPieza(e.IdTipoPiezaPromocion),
            e.FechaMovimiento);
}