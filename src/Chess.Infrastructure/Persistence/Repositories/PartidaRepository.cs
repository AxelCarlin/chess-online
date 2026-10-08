using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Domain;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Persistencia de partidas y participantes sobre <c>Partida</c> y
/// <c>ParticipantePartida</c>. Las operaciones de escritura de un mismo caso de
/// uso (crear + participantes, movimiento + finalización) corren dentro de la
/// transacción que delimita <see cref="ITransaccionBaseDatos"/>; cada método
/// guarda sus propios cambios dentro de esa transacción compartida.
/// </summary>
public sealed class PartidaRepository : IPartidaRepository
{
    private readonly ChessDbContext _db;

    public PartidaRepository(ChessDbContext db) => _db = db;

    public async Task<PartidaDatos?> ObtenerPorIdAsync(int idPartida, CancellationToken ct = default)
    {
        var entidad = await _db.Partidas
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == idPartida, ct)
            .ConfigureAwait(false);

        return entidad is null ? null : APartidaDatos(entidad);
    }

    public async Task<PartidaDatos?> ObtenerPorIdConBloqueoAsync(int idPartida, CancellationToken ct = default)
    {
        // SELECT … FOR UPDATE: bloqueo de la fila dentro de la transacción del
        // llamador (mismo patrón que la Fase 10 en Emparejamiento). Dos
        // movimientos simultáneos sobre la misma partida quedan serializados:
        // el segundo espera aquí y, al despertar, lee la partida ya con el
        // último movimiento persistido, por lo que no puede producir el mismo
        // Numero.
        var entidad = await _db.Partidas
            .FromSqlInterpolated($"SELECT * FROM \"Partida\" WHERE \"Id\" = {idPartida} FOR UPDATE")
            .AsNoTracking()
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        return entidad is null ? null : APartidaDatos(entidad);
    }

    public async Task<int> AgregarAsync(PartidaDatos partida, CancellationToken ct = default)
    {
        var entidad = new PartidaEntity
        {
            Codigo = partida.Codigo,
            FechaInicio = partida.FechaInicio,
            FechaFin = partida.FechaFin,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = partida.IdUsuarioCrea,
            IdTipoPartida = partida.IdTipoPartida,
            IdModalidadPartida = partida.IdModalidadPartida,
            IdEstadoPartida = (int)partida.Estado,
            IdResultadoPartida = partida.Resultado is null ? null : (int)partida.Resultado,
            IdMotivoFinalizacionPartida = partida.MotivoFinalizacion is null ? null : (int)partida.MotivoFinalizacion,
            IdConfiguracionPartida = partida.IdConfiguracionPartida,
        };

        _db.Partidas.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return entidad.Id;
    }

    public async Task ActualizarAsync(PartidaDatos partida, CancellationToken ct = default)
    {
        // Se carga con tracking para modificar la entidad y persistir con un
        // único SaveChanges (las columnas de auditoría las administra el
        // repositorio; IdUsuarioModifica usa al creador mientras no exista
        // identidad real — decisión que se revisa con la fase de API/auth).
        var entidad = await _db.Partidas.FirstAsync(p => p.Id == partida.Id, ct).ConfigureAwait(false);

        entidad.FechaInicio = partida.FechaInicio;
        entidad.FechaFin = partida.FechaFin;
        entidad.IdEstadoPartida = (int)partida.Estado;
        entidad.IdResultadoPartida = partida.Resultado is null ? null : (int)partida.Resultado;
        entidad.IdMotivoFinalizacionPartida = partida.MotivoFinalizacion is null ? null : (int)partida.MotivoFinalizacion;
        entidad.FechaModificacion = DateTime.UtcNow;
        entidad.IdUsuarioModifica = partida.IdUsuarioCrea;

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task AgregarParticipanteAsync(ParticipantePartidaDatos participante, CancellationToken ct = default)
    {
        var entidad = new ParticipantePartidaEntity
        {
            IdPartida = participante.IdPartida,
            IdUsuario = participante.IdUsuario,
            IdColorPieza = Mapeos.ColorAId(participante.Color),
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = participante.IdUsuario,
        };

        _db.ParticipantesPartida.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<ParticipantePartidaDatos?> ObtenerParticipanteAsync(
        int idPartida,
        int idUsuario,
        CancellationToken ct = default)
    {
        var entidad = await _db.ParticipantesPartida
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPartida == idPartida && p.IdUsuario == idUsuario, ct)
            .ConfigureAwait(false);

        return entidad is null
            ? null
            : new ParticipantePartidaDatos(entidad.IdPartida, entidad.IdUsuario, Mapeos.IdAColor(entidad.IdColorPieza));
    }

    public async Task<ParticipantePartidaDatos?> ObtenerParticipantePorColorAsync(
        int idPartida,
        Color color,
        CancellationToken ct = default)
    {
        var entidad = await _db.ParticipantesPartida
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPartida == idPartida && p.IdColorPieza == Mapeos.ColorAId(color), ct)
            .ConfigureAwait(false);

        return entidad is null
            ? null
            : new ParticipantePartidaDatos(entidad.IdPartida, entidad.IdUsuario, Mapeos.IdAColor(entidad.IdColorPieza));
    }

    public async Task<List<int>> ObtenerIdsEnCursoAsync(CancellationToken ct = default)
    {
        return await _db.Partidas
            .AsNoTracking()
            .Where(p => p.IdEstadoPartida == (int)EstadoPartida.EnCurso && p.Estatus == 1)
            .Select(p => p.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<ConfiguracionPartidaDatos?> BuscarConfiguracionPartidaAsync(
        int idConfiguracionPartida,
        CancellationToken ct = default)
    {
        var entidad = await _db.ConfiguracionesPartida
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == idConfiguracionPartida, ct)
            .ConfigureAwait(false);

        return entidad is null
            ? null
            : new ConfiguracionPartidaDatos(entidad.Id, entidad.TiempoInicial, entidad.Incremento, entidad.IdModalidadTiempo);
    }

    public async Task<List<ParticipacionPartidaDatos>> ObtenerParticipacionesPorUsuarioAsync(
        int idUsuario,
        CancellationToken ct = default)
    {
        var filas = await (from pp in _db.ParticipantesPartida.AsNoTracking()
                           join p in _db.Partidas.AsNoTracking() on pp.IdPartida equals p.Id
                           where pp.IdUsuario == idUsuario
                           orderby p.Id descending
                           select new { Partida = p, Participante = pp })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return filas
            .Select(f => new ParticipacionPartidaDatos(
                APartidaDatos(f.Partida),
                Mapeos.IdAColor(f.Participante.IdColorPieza)))
            .ToList();
    }

    public async Task AgregarEventoPartidaAsync(EventoPartidaDatos evento, CancellationToken ct = default)
    {
        var entidad = new EventoPartidaEntity
        {
            IdPartida = evento.IdPartida,
            IdUsuario = evento.IdUsuario,
            IdTipoEventoPartida = (int)evento.TipoEvento,
            Descripcion = evento.Descripcion,
            FechaEvento = evento.FechaEvento,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = evento.IdUsuario ?? ParametrosAplicacion.IdUsuarioSistema,
        };

        _db.EventosPartida.Add(entidad);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<List<EventoPartidaDatos>> ObtenerEventosPartidaAsync(int idPartida, CancellationToken ct = default)
    {
        return await _db.EventosPartida
            .AsNoTracking()
            .Where(e => e.IdPartida == idPartida)
            .OrderBy(e => e.Id)
            .Select(e => new EventoPartidaDatos(
                e.IdPartida,
                e.IdUsuario,
                (TipoEventoPartida)e.IdTipoEventoPartida,
                e.Descripcion,
                e.FechaEvento))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    private static PartidaDatos APartidaDatos(PartidaEntity e) =>
        new(
            e.Id,
            e.Codigo,
            e.IdTipoPartida,
            e.IdModalidadPartida,
            e.IdConfiguracionPartida,
            (EstadoPartida)e.IdEstadoPartida,
            e.IdResultadoPartida is null ? null : (ResultadoPartida)e.IdResultadoPartida,
            e.IdMotivoFinalizacionPartida is null ? null : (MotivoFinalizacionPartida)e.IdMotivoFinalizacionPartida,
            e.FechaInicio,
            e.FechaFin,
            e.IdUsuarioCrea);

    public async Task<(List<ParticipacionConConfiguracion> Items, int Total)> ObtenerParticipacionesTerminadasPaginadasAsync(
        int idUsuario,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var skip = (page <= 0 ? 0 : page - 1) * pageSize;
        var consulta = from pp in _db.ParticipantesPartida.AsNoTracking()
                       join p in _db.Partidas.AsNoTracking() on pp.IdPartida equals p.Id
                       where pp.IdUsuario == idUsuario && p.IdEstadoPartida == (int)EstadoPartida.Finalizada
                       orderby p.FechaFin descending, p.Id descending
                       select new { Partida = p, Participante = pp };

        var total = await consulta.CountAsync(ct).ConfigureAwait(false);

        var filas = await consulta
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var resultados = new List<ParticipacionConConfiguracion>(filas.Count);
        // Fetch configuraciones in a single query, using the same pattern the original code uses
        // for individual lookups, but batched together.
        // Collect distinct partida IDs from the paginated results that have a config.
        var partidaIdsConCfg = filas
            .Where(f => f.Partida.IdConfiguracionPartida != null)
            .Select(f => f.Partida.Id)
            .Distinct()
            .ToList();
        // Fetch all configuraciones for these partidas in one query,
        // using the same where-clause pattern the original code uses per-item.
        var cfgEntities = await _db.ConfiguracionesPartida
            .AsNoTracking()
            .Where(c => partidaIdsConCfg.Contains(c.Id))
            .ToListAsync(ct)
            .ConfigureAwait(false);
        // Build a lookup: partida Id -> configuracion
        var cfgLookup = cfgEntities.ToDictionary(c => c.Id, c => new ConfiguracionPartidaDatos(c.Id, c.TiempoInicial, c.Incremento, c.IdModalidadTiempo));
        foreach (var f in filas)
        {
            ConfiguracionPartidaDatos? cfg = null;
            if (f.Partida.IdConfiguracionPartida != null && cfgLookup.ContainsKey(f.Partida.IdConfiguracionPartida))
            {
                cfg = cfgLookup[f.Partida.IdConfiguracionPartida];
            }
            resultados.Add(new ParticipacionConConfiguracion(
                APartidaDatos(f.Partida),
                Mapeos.IdAColor(f.Participante.IdColorPieza),
                cfg));
        }
        return (resultados, total);
    }

}