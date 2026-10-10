using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repositorio de estadísticas, rankings y verificación de logros (Fase 17,
/// T17.1–T17.3). Las estadísticas se leen de la proyección
/// <c>EstadisticaJugador</c> mantenida por la liquidación y no se recomputan
/// desde <c>Partida</c>; la puntuación total sale de <c>ClasificacionUsuario</c>
/// (Elo) y el historial de partidas se sirve por el repositorio de la Fase 15.
/// </summary>
/// <remarks>
/// El upsert de la proyección (<see cref="ActualizarDespuesDePartidaAsync"/>)
/// exige el índice único sobre <c>"EstadisticaJugador" ("IdUsuario")</c>
/// (cambio aditivo, decisión D1). Solo debe invocarse cuando la liquidación Elo
/// se aplicó, para no contabilizar la partida dos veces.
/// </remarks>
public sealed class EstadisticasRepository : IEstadisticasRepository
{
    private const int SistemaClasificacionElo = 1;

    private readonly ChessDbContext _db;

    public EstadisticasRepository(ChessDbContext db) => _db = db;

    public async Task<EstadisticasUsuarioDatos?> ObtenerEstadisticasUsuarioAsync(
        int idUsuario,
        CancellationToken ct = default)
    {
        var existeUsuario = await _db.Usuarios.AsNoTracking()
            .AnyAsync(u => u.Id == idUsuario, ct)
            .ConfigureAwait(false);

        if (!existeUsuario)
        {
            // «null» significa «el usuario no existe»: el caso de uso responde 404.
            // Un usuario existente sin partidas devuelve totales a cero.
            return null;
        }

        var jugador = await _db.EstadisticasJugador.AsNoTracking()
            .FirstOrDefaultAsync(e => e.IdUsuario == idUsuario, ct)
            .ConfigureAwait(false);

        // Puntuación total = rating Elo actual (0 = sin rating todavía).
        var puntuacion = await _db.ClasificacionesUsuario.AsNoTracking()
            .Where(c =>
                c.IdUsuario == idUsuario &&
                c.IdSistemaClasificacion == SistemaClasificacionElo &&
                c.Estatus == 1)
            .Select(c => (int?)c.Puntuacion)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        // Fecha de la última partida finalizada (FechaFin solo se fija al finalizar).
        var ultimaPartida = await _db.ParticipantesPartida.AsNoTracking()
            .Where(pp => pp.IdUsuario == idUsuario && pp.IdPartidaNavigation.FechaFin != null)
            .Select(pp => pp.IdPartidaNavigation.FechaFin)
            .OrderByDescending(f => f)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);

        // Rachas registradas (se pueblan en la Fase 18): sin filas, 0.
        var rachas = await _db.RachasUsuario.AsNoTracking()
            .Where(r => r.IdUsuario == idUsuario)
            .Select(r => new { r.ValorActual, r.ValorMaximo })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        // Logros desbloqueados (se pueblan en la Fase 18): sin filas, lista vacía.
        var logros = await _db.LogrosUsuario.AsNoTracking()
            .Where(lu => lu.IdUsuario == idUsuario)
            .OrderBy(lu => lu.IdLogro)
            .Select(lu => new LogroDatos
            {
                Tipo = lu.IdLogroNavigation.IdTipoLogroNavigation.Descripcion,
                Descripcion = lu.IdLogroNavigation.Descripcion,
                FechaDesbloqueo = lu.FechaObtencion,
                EstaActivo = lu.Estatus == 1,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return new EstadisticasUsuarioDatos
        {
            IdUsuario = idUsuario,
            TotalPartidas = jugador?.PartidasJugadas ?? 0,
            PartidasGanadas = jugador?.PartidasGanadas ?? 0,
            PartidasEmpatadas = jugador?.PartidasTablas ?? 0,
            PartidasPerdidas = jugador?.PartidasPerdidas ?? 0,
            PuntuacionTotal = puntuacion ?? 0,
            UltimaPartida = ultimaPartida,
            MejorRachaActual = rachas.Count == 0 ? 0 : rachas.Max(r => r.ValorActual),
            MejorRachaHistorial = rachas.Count == 0 ? 0 : rachas.Max(r => r.ValorMaximo),
            Logros = logros,
        };
    }

    public async Task<(List<RankingCategoriaDatos> Items, int Total)> ObtenerRankingCategoriaAsync(
        string tipo,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var idSistema = MapearTipoASistema(tipo);
        if (idSistema is null)
        {
            // No existe otro sistema de clasificación sembrado: no se inventan datos.
            return (new List<RankingCategoriaDatos>(), 0);
        }

        var query = _db.ClasificacionesUsuario.AsNoTracking()
            .Where(c => c.IdSistemaClasificacion == idSistema && c.Estatus == 1);

        var total = await query.CountAsync(ct).ConfigureAwait(false);

        var items = await query
            .OrderByDescending(c => c.Puntuacion)
            .ThenBy(c => c.IdUsuario)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.IdUsuario,
                c.Puntuacion,
                NombreUsuario = c.IdUsuarioNavigation.Nombre,
            })
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var resultado = items
            .Select((x, i) => new RankingCategoriaDatos
            {
                Posicion = (page - 1) * pageSize + i + 1,
                IdUsuario = x.IdUsuario,
                Puntuacion = x.Puntuacion,
                NombreUsuario = x.NombreUsuario,
            })
            .ToList();

        return (resultado, total);
    }

    public Task<bool> VerificarLogroAsync(
        int idUsuario,
        string tipoLogro,
        CancellationToken ct = default)
        => throw new NotImplementedException(
            "La verificación de logros se implementa en la Fase 18.");

    public async Task ActualizarDespuesDePartidaAsync(
        int idPartida,
        int idUsuarioBlancas,
        int idUsuarioNegras,
        ResultadoPartida resultado,
        CancellationToken ct = default)
    {
        if (idUsuarioBlancas == idUsuarioNegras)
        {
            return;
        }

        var (ganadasBlancas, perdidasBlancas, tablas) = resultado switch
        {
            ResultadoPartida.VictoriaBlancas => (1, 0, 0),
            ResultadoPartida.VictoriaNegras => (0, 1, 0),
            ResultadoPartida.Tablas => (0, 0, 1),
            _ => (0, 0, 0),
        };

        var ahora = DateTime.UtcNow;
        await ProyectarPartidaJugadorAsync(
            idUsuarioBlancas, ganadasBlancas, perdidasBlancas, tablas, ahora, ct).ConfigureAwait(false);
        await ProyectarPartidaJugadorAsync(
            idUsuarioNegras, perdidasBlancas, ganadasBlancas, tablas, ahora, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Upsert atómico de la proyección por <c>IdUsuario</c>: suma una partida
    /// jugada y los contadores según el resultado.
    /// </summary>
    private async Task ProyectarPartidaJugadorAsync(
        int idUsuario,
        int ganadas,
        int perdidas,
        int tablas,
        DateTime ahora,
        CancellationToken ct)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT INTO ""EstadisticaJugador""
                (""PartidasJugadas"", ""PartidasGanadas"", ""PartidasPerdidas"", ""PartidasTablas"",
                 ""FechaCreacion"", ""Estatus"", ""IdUsuarioCrea"", ""IdUsuario"")
            VALUES (1, {ganadas}, {perdidas}, {tablas},
                    {ahora}, 1, {ParametrosAplicacion.IdUsuarioSistema}, {idUsuario})
            ON CONFLICT (""IdUsuario"") DO UPDATE SET
                ""PartidasJugadas"" = ""EstadisticaJugador"".""PartidasJugadas"" + 1,
                ""PartidasGanadas"" = ""EstadisticaJugador"".""PartidasGanadas"" + {ganadas},
                ""PartidasPerdidas"" = ""EstadisticaJugador"".""PartidasPerdidas"" + {perdidas},
                ""PartidasTablas"" = ""EstadisticaJugador"".""PartidasTablas"" + {tablas},
                ""FechaModificacion"" = {ahora},
                ""IdUsuarioModifica"" = {ParametrosAplicacion.IdUsuarioSistema}", ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Traduce la categoría del ranking a un sistema de clasificación. Solo Elo
    /// está sembrado; cualquier otro tipo devuelve <c>null</c> (ranking vacío).
    /// </summary>
    private static int? MapearTipoASistema(string tipo) =>
        tipo.Trim().ToLowerInvariant() switch
        {
            "" or "elo" => SistemaClasificacionElo,
            _ => null,
        };
}