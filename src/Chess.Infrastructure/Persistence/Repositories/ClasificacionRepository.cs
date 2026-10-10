using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Clasificacion;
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
/// La liquidación (<see cref="ActualizarDespuesDePartidaAsync"/>) es
/// idempotente y serializable: da de alta las filas que falten, las bloquea con
/// <c>SELECT … FOR UPDATE</c> en orden de <c>IdUsuario</c>, recalcula con la
/// política pura <see cref="CalculoElo"/> y registra el historial. Debe correr
/// dentro de una transacción (lo garantiza <c>LiquidarPartidaFin</c>).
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
                c.Estatus == 1, ct)
            .ConfigureAwait(false);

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
            IdUsuarioCrea = ParametrosAplicacion.IdUsuarioSistema,
        });

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task ActualizarAsync(ClasificacionUsuarioDatos entidad, CancellationToken ct = default)
    {
        var entity = await _db.ClasificacionesUsuario.FirstOrDefaultAsync(c =>
            c.IdUsuario == entidad.IdUsuario &&
            c.IdSistemaClasificacion == SistemaClasificacionElo, ct).ConfigureAwait(false);

        if (entity is null)
        {
            return;
        }

        entity.Puntuacion = entidad.Puntuacion;
        entity.FechaModificacion = DateTime.UtcNow;
        entity.IdUsuarioModifica = ParametrosAplicacion.IdUsuarioSistema;

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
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

        var total = await query.CountAsync(ct).ConfigureAwait(false);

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
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return (items, total);
    }

    public Task<bool> ExisteHistorialParaPartidaAsync(
        int idPartida,
        int idSistemaClasificacion = SistemaClasificacionElo,
        CancellationToken ct = default)
        => _db.HistorialesClasificacion.AnyAsync(h =>
            h.IdPartida == idPartida &&
            h.IdSistemaClasificacion == idSistemaClasificacion, ct);

    public async Task<bool> ActualizarDespuesDePartidaAsync(
        int idPartida,
        int idUsuarioBlancas,
        int idUsuarioNegras,
        ResultadoElo resultadoBlancas,
        int idSistemaClasificacion = SistemaClasificacionElo,
        CancellationToken ct = default)
    {
        if (idUsuarioBlancas == idUsuarioNegras)
        {
            // No es una partida válida entre dos jugadores distintos.
            return false;
        }

        // 1) Garantiza que existan las filas a bloquear (alta con rating inicial
        //    y ON CONFLICT para no romper la transacción si otra la creó a la vez).
        await AsegurarClasificacionAsync(idUsuarioBlancas, idSistemaClasificacion, ct).ConfigureAwait(false);
        await AsegurarClasificacionAsync(idUsuarioNegras, idSistemaClasificacion, ct).ConfigureAwait(false);

        // 2) Bloquea ambas filas en orden determinista (evita deadlocks).
        var ids = new[] { idUsuarioBlancas, idUsuarioNegras }.OrderBy(x => x).ToArray();
        var filas = await _db.ClasificacionesUsuario
            .FromSqlInterpolated($@"SELECT * FROM ""ClasificacionUsuario""
                                   WHERE ""IdUsuario"" = ANY({ids})
                                     AND ""IdSistemaClasificacion"" = {idSistemaClasificacion}
                                   ORDER BY ""IdUsuario"" FOR UPDATE")
            .ToListAsync(ct)
            .ConfigureAwait(false);

        if (filas.Count != 2)
        {
            throw new InvalidOperationException(
                "No se pudieron bloquear las dos clasificaciones implicadas en la partida.");
        }

        // 3) Idempotencia bajo el bloqueo: si ya se liquidó, no se recalcula.
        var yaLiquidada = await _db.HistorialesClasificacion
            .AnyAsync(h =>
                h.IdPartida == idPartida &&
                h.IdSistemaClasificacion == idSistemaClasificacion, ct)
            .ConfigureAwait(false);
        if (yaLiquidada)
        {
            return false;
        }

        var porUsuario = filas.ToDictionary(f => f.IdUsuario);
        var filaBlancas = porUsuario[idUsuarioBlancas];
        var filaNegras = porUsuario[idUsuarioNegras];

        var ratingBlancas = filaBlancas.Puntuacion;
        var ratingNegras = filaNegras.Puntuacion;
        var nuevoBlancas = CalculoElo.CalcularNuevoRating(ratingBlancas, ratingNegras, resultadoBlancas);
        var nuevoNegras = CalculoElo.CalcularNuevoRating(
            ratingNegras, ratingBlancas, CalculoElo.Invertir(resultadoBlancas));

        var ahora = DateTime.UtcNow;

        filaBlancas.Puntuacion = nuevoBlancas;
        filaBlancas.FechaModificacion = ahora;
        filaBlancas.IdUsuarioModifica = ParametrosAplicacion.IdUsuarioSistema;

        filaNegras.Puntuacion = nuevoNegras;
        filaNegras.FechaModificacion = ahora;
        filaNegras.IdUsuarioModifica = ParametrosAplicacion.IdUsuarioSistema;

        _db.HistorialesClasificacion.Add(CrearHistorial(
            idPartida, idUsuarioBlancas, idSistemaClasificacion, ratingBlancas, nuevoBlancas, ahora));
        _db.HistorialesClasificacion.Add(CrearHistorial(
            idPartida, idUsuarioNegras, idSistemaClasificacion, ratingNegras, nuevoNegras, ahora));

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return true;
    }

    /// <summary>Da de alta la clasificación del usuario si aún no existe (idempotente).</summary>
    private async Task AsegurarClasificacionAsync(
        int idUsuario,
        int idSistemaClasificacion,
        CancellationToken ct)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO ""ClasificacionUsuario""
                (""Puntuacion"", ""FechaCreacion"", ""Estatus"", ""IdUsuarioCrea"", ""IdUsuario"", ""IdSistemaClasificacion"")
            VALUES ({CalculoElo.RatingInicial}, {DateTime.UtcNow}, 1,
                    {ParametrosAplicacion.IdUsuarioSistema}, {idUsuario}, {idSistemaClasificacion})
            ON CONFLICT (""IdUsuario"", ""IdSistemaClasificacion"") DO NOTHING", ct)
            .ConfigureAwait(false);
    }

    private static HistorialClasificacionEntity CrearHistorial(
        int idPartida,
        int idUsuario,
        int idSistemaClasificacion,
        int puntuacionAnterior,
        int puntuacionNueva,
        DateTime ahora) => new()
    {
        PuntuacionAnterior = puntuacionAnterior,
        PuntuacionNueva = puntuacionNueva,
        FechaCambio = ahora,
        FechaCreacion = ahora,
        Estatus = 1,
        IdUsuarioCrea = ParametrosAplicacion.IdUsuarioSistema,
        IdUsuario = idUsuario,
        IdPartida = idPartida,
        IdSistemaClasificacion = idSistemaClasificacion,
    };

    private static ClasificacionUsuarioDatos Mapear(ClasificacionUsuarioEntity entity) => new()
    {
        IdUsuario = entity.IdUsuario,
        Puntuacion = entity.Puntuacion,
        FechaCreacion = entity.FechaCreacion,
        FechaModificacion = entity.FechaModificacion,
        Estatus = entity.Estatus,
    };
}
