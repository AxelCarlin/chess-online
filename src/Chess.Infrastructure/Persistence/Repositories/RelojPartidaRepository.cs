using Chess.Application.Abstractions.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia del reloj de partida sobre <c>RelojPartida</c> y los actos en
/// <c>EventoReloj</c>. El reloj no se persiste como contador en tiempo real:
/// guarda tiempos restantes al último instante narrado + la fila queda anclada al
/// timestamp de su último evento. El cálculo del estado vigente lo hace
/// <see cref="Chess.Application.CasosDeUso.Partidas.EstadoReloj"/>.
/// </summary>
public sealed class RelojPartidaRepository : IRelojPartidaRepository
{
    private readonly ChessDbContext _db;

    public RelojPartidaRepository(ChessDbContext db) => _db = db;

    public async Task<int> AgregarAsync(RelojPartidaInicial reloj, CancellationToken ct = default)
    {
        var entidad = new RelojPartidaEntity
        {
            IdPartida = reloj.IdPartida,
            TiempoInicial = reloj.TiempoInicial,
            Incremento = reloj.Incremento,
            TiempoBlanco = reloj.TiempoInicial,
            TiempoNegro = reloj.TiempoInicial,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = reloj.IdUsuarioCrea,
        };

        _db.RelojesPartida.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entidad.Id;
    }

    public async Task<RelojPartidaDatos?> ObtenerPorIdPartidaAsync(int idPartida, CancellationToken ct = default)
    {
        var entidad = await _db.RelojesPartida
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.IdPartida == idPartida, ct)
            .ConfigureAwait(false);

        return entidad is null ? null : ADatos(entidad);
    }

    public async Task ActualizarTiemposAsync(int idRelojPartida, int tiempoBlanco, int tiempoNegro, CancellationToken ct = default)
    {
        var entidad = await _db.RelojesPartida
            .FirstAsync(r => r.Id == idRelojPartida, ct)
            .ConfigureAwait(false);

        entidad.TiempoBlanco = tiempoBlanco;
        entidad.TiempoNegro = tiempoNegro;
        entidad.FechaModificacion = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<int> AgregarEventoAsync(int idRelojPartida, EventoRelojNuevo evento, CancellationToken ct = default)
    {
        var entidad = new EventoRelojEntity
        {
            IdRelojPartida = idRelojPartida,
            IdUsuario = evento.IdUsuario,
            IdTipoEventoReloj = evento.IdTipoEventoReloj,
            TiempoRestante = evento.TiempoRestante,
            FechaEvento = evento.FechaEvento,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = evento.IdUsuario,
        };

        _db.EventosReloj.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entidad.Id;
    }

    public async Task<EventoRelojDatos?> ObtenerUltimoEventoAsync(int idRelojPartida, CancellationToken ct = default)
    {
        var entidad = await _db.EventosReloj
            .AsNoTracking()
            .Where(e => e.IdRelojPartida == idRelojPartida)
            .OrderByDescending(e => e.FechaEvento)
            .ThenByDescending(e => e.Id)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        return entidad is null
            ? null
            : new EventoRelojDatos(
                entidad.Id,
                entidad.IdRelojPartida,
                entidad.IdUsuario,
                entidad.IdTipoEventoReloj,
                entidad.TiempoRestante,
                entidad.FechaEvento);
    }

    private static RelojPartidaDatos ADatos(RelojPartidaEntity entidad) =>
        new(
            entidad.Id,
            entidad.IdPartida,
            entidad.TiempoInicial,
            entidad.Incremento,
            entidad.TiempoBlanco,
            entidad.TiempoNegro);
}
