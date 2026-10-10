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

        // Logros desbloqueados y en progreso (Fase 18).
        var logros = await ObtenerLogrosAsync(idUsuario, ct).ConfigureAwait(false);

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
        => _db.LogrosUsuario.AsNoTracking().AnyAsync(lu =>
            lu.IdUsuario == idUsuario &&
            lu.FechaObtencion != null &&
            lu.IdLogroNavigation.Descripcion == tipoLogro, ct);

    public Task<List<LogroDatos>> ObtenerLogrosAsync(
        int idUsuario,
        CancellationToken ct = default)
        => _db.LogrosUsuario.AsNoTracking()
            .Where(lu => lu.IdUsuario == idUsuario)
            .OrderBy(lu => lu.IdLogro)
            .Select(lu => new LogroDatos
            {
                Tipo = lu.IdLogroNavigation.IdTipoLogroNavigation.Descripcion,
                Descripcion = lu.IdLogroNavigation.Descripcion,
                FechaDesbloqueo = lu.FechaObtencion,
                EstaActivo = lu.Estatus == 1,
            })
            .ToListAsync(ct);

    public async Task ActualizarRachaVictoriasAsync(
        int idUsuario,
        bool gano,
        CancellationToken ct = default)
    {
        var idTipoRacha = (int)TipoRacha.VictoriasConsecutivas;
        var ahora = DateTime.UtcNow;

        if (gano)
        {
            // Alta de la racha o incremento con actualización del máximo histórico.
            await _db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO ""RachaUsuario""
                    (""ValorActual"", ""ValorMaximo"", ""FechaInicio"", ""FechaFin"",
                     ""FechaCreacion"", ""Estatus"", ""IdUsuarioCrea"", ""IdUsuario"", ""IdTipoRacha"")
                VALUES (1, 1, {ahora}, NULL, {ahora}, 1,
                        {ParametrosAplicacion.IdUsuarioSistema}, {idUsuario}, {idTipoRacha})
                ON CONFLICT (""IdUsuario"", ""IdTipoRacha"") DO UPDATE SET
                    ""ValorActual"" = ""RachaUsuario"".""ValorActual"" + 1,
                    ""ValorMaximo"" = GREATEST(""RachaUsuario"".""ValorMaximo"", ""RachaUsuario"".""ValorActual"" + 1),
                    ""FechaInicio"" = COALESCE(""RachaUsuario"".""FechaInicio"", {ahora}),
                    ""FechaFin"" = NULL,
                    ""FechaModificacion"" = {ahora},
                    ""IdUsuarioModifica"" = {ParametrosAplicacion.IdUsuarioSistema}", ct)
                .ConfigureAwait(false);
            return;
        }

        // Derrota o tablas: la racha se corta y se reinicia.
        await _db.Database.ExecuteSqlInterpolatedAsync($@"
            UPDATE ""RachaUsuario""
            SET ""ValorActual"" = 0,
                ""FechaFin"" = {ahora},
                ""FechaModificacion"" = {ahora},
                ""IdUsuarioModifica"" = {ParametrosAplicacion.IdUsuarioSistema}
            WHERE ""IdUsuario"" = {idUsuario} AND ""IdTipoRacha"" = {idTipoRacha}", ct)
            .ConfigureAwait(false);
    }

    public async Task AplicarLogrosAsync(int idUsuario, CancellationToken ct = default)
    {
        var jugador = await _db.EstadisticasJugador.AsNoTracking()
            .FirstOrDefaultAsync(e => e.IdUsuario == idUsuario, ct)
            .ConfigureAwait(false);

        var racha = await _db.RachasUsuario.AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.IdUsuario == idUsuario &&
                r.IdTipoRacha == (int)TipoRacha.VictoriasConsecutivas, ct)
            .ConfigureAwait(false);

        var progresoPorTipo = new Dictionary<int, int>
        {
            [(int)TipoLogro.PartidasJugadas] = jugador?.PartidasJugadas ?? 0,
            [(int)TipoLogro.Victorias] = jugador?.PartidasGanadas ?? 0,
            [(int)TipoLogro.RachaVictorias] = racha?.ValorMaximo ?? 0,
        };

        var logros = await _db.Logros.AsNoTracking()
            .Where(l => l.Estatus == 1)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var existentes = await _db.LogrosUsuario
            .Where(lu => lu.IdUsuario == idUsuario)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var ahora = DateTime.UtcNow;

        foreach (var logro in logros)
        {
            if (!progresoPorTipo.TryGetValue(logro.IdTipoLogro, out var progreso))
            {
                continue;
            }

            var alcanzado = progreso >= logro.Meta;
            var fila = existentes.FirstOrDefault(lu => lu.IdLogro == logro.Id);

            if (fila is null)
            {
                _db.LogrosUsuario.Add(new LogroUsuarioEntity
                {
                    Progreso = progreso,
                    FechaObtencion = alcanzado ? ahora : null,
                    FechaCreacion = ahora,
                    Estatus = 1,
                    IdUsuarioCrea = ParametrosAplicacion.IdUsuarioSistema,
                    IdUsuario = idUsuario,
                    IdLogro = logro.Id,
                });
                continue;
            }

            if (progreso > fila.Progreso)
            {
                fila.Progreso = progreso;
            }

            // Desbloqueo único: la fecha se registra una sola vez.
            if (alcanzado && fila.FechaObtencion is null)
            {
                fila.FechaObtencion = ahora;
                fila.FechaModificacion = ahora;
                fila.IdUsuarioModifica = ParametrosAplicacion.IdUsuarioSistema;
            }
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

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