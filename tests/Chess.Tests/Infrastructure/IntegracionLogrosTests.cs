using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Chess.Tests.Infrastructure;

/// <summary>
/// Integración del repositorio de logros/rachas (mejora M1): el upsert de
/// <c>LogroUsuario</c> es idempotente y seguro en concurrencia fuera del lock
/// de la liquidación Elo.
/// </summary>
[Collection("Postgres")]
public class IntegracionLogrosTests
{
    // Ids de los logros sembrados usados por las aserciones.
    private const int LogroJugarPrimera = 1;
    private const int LogroGanarPrimera = 3;
    private const int LogroGanarDiez = 4;

    private readonly FixturePostgres _fixture;

    public IntegracionLogrosTests(FixturePostgres fixture) => _fixture = fixture;

    [Fact]
    public async Task Aplicar_logros_es_idempotente_y_no_retrocede_el_progreso()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>();
        var idUsuario = await PrepararJugadorAsync(db, jugadas: 2, ganadas: 2, rachaMaxima: 2);

        try
        {
            await repo.AplicarLogrosAsync(idUsuario);

            DateTime? fechaDesbloqueo;
            using (var lectura = _fixture.CrearScope())
            {
                var d = lectura.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.Equal(6, await d.LogrosUsuario.CountAsync(lu => lu.IdUsuario == idUsuario));

                var primero = await d.LogrosUsuario.SingleAsync(lu =>
                    lu.IdUsuario == idUsuario && lu.IdLogro == LogroGanarPrimera);
                Assert.Equal(2, primero.Progreso);
                Assert.NotNull(primero.FechaObtencion);
                fechaDesbloqueo = primero.FechaObtencion;

                var diez = await d.LogrosUsuario.SingleAsync(lu =>
                    lu.IdUsuario == idUsuario && lu.IdLogro == LogroGanarDiez);
                Assert.Equal(2, diez.Progreso);
                Assert.Null(diez.FechaObtencion);
            }

            // Segunda evaluación: no duplica filas ni reescribe el desbloqueo.
            await repo.AplicarLogrosAsync(idUsuario);
            using (var lectura = _fixture.CrearScope())
            {
                var d = lectura.ServiceProvider.GetRequiredService<ChessDbContext>();
                Assert.Equal(6, await d.LogrosUsuario.CountAsync(lu => lu.IdUsuario == idUsuario));

                var primero = await d.LogrosUsuario.SingleAsync(lu =>
                    lu.IdUsuario == idUsuario && lu.IdLogro == LogroGanarPrimera);
                Assert.Equal(2, primero.Progreso);
                Assert.Equal(fechaDesbloqueo, primero.FechaObtencion);
            }

            // La proyección de estadísticas retrocede (dato viejo): el logro no.
            await db.EstadisticasJugador.Where(e => e.IdUsuario == idUsuario)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.PartidasGanadas, 1));

            await repo.AplicarLogrosAsync(idUsuario);
            using (var lectura = _fixture.CrearScope())
            {
                var d = lectura.ServiceProvider.GetRequiredService<ChessDbContext>();
                var primero = await d.LogrosUsuario.SingleAsync(lu =>
                    lu.IdUsuario == idUsuario && lu.IdLogro == LogroGanarPrimera);
                Assert.Equal(2, primero.Progreso);
            }
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idUsuario]);
        }
    }

    [Fact]
    public async Task Aplicar_logros_concurrente_conserva_el_estado()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idUsuario = await PrepararJugadorAsync(db, jugadas: 2, ganadas: 2, rachaMaxima: 2);

        try
        {
            // Ocho evaluaciones simultáneas del mismo usuario (fuera del lock Elo).
            await AplicarEnParaleloAsync(idUsuario, tareas: 8);

            DateTime? fechaUno;
            DateTime? fechaTres;
            using (var lectura = _fixture.CrearScope())
            {
                var d = lectura.ServiceProvider.GetRequiredService<ChessDbContext>();
                var filas = await d.LogrosUsuario.AsNoTracking()
                    .Where(lu => lu.IdUsuario == idUsuario)
                    .ToListAsync();

                // Sin violar el único: exactamente una fila por logro.
                Assert.Equal(6, filas.Count);
                Assert.Equal(6, filas.Select(f => f.IdLogro).Distinct().Count());

                // La semántica sobrevive a la concurrencia: el progreso refleja
                // la proyección y no se pierde.
                Assert.All(filas, f => Assert.Equal(2, f.Progreso));

                // Desbloqueo exacto: solo las metas alcanzadas (Meta 1 de jugar y ganar).
                var desbloqueados = filas
                    .Where(f => f.FechaObtencion is not null)
                    .Select(f => f.IdLogro)
                    .OrderBy(id => id)
                    .ToList();
                Assert.Equal(new[] { LogroJugarPrimera, LogroGanarPrimera }, desbloqueados);

                fechaUno = filas.Single(f => f.IdLogro == LogroJugarPrimera).FechaObtencion;
                fechaTres = filas.Single(f => f.IdLogro == LogroGanarPrimera).FechaObtencion;
            }

            // Una segunda tanda concurrente no re-fecha el desbloqueo.
            await AplicarEnParaleloAsync(idUsuario, tareas: 8);
            using (var lectura = _fixture.CrearScope())
            {
                var d = lectura.ServiceProvider.GetRequiredService<ChessDbContext>();
                var filas = await d.LogrosUsuario.AsNoTracking()
                    .Where(lu => lu.IdUsuario == idUsuario)
                    .ToListAsync();
                Assert.Equal(6, filas.Count);
                Assert.Equal(fechaUno, filas.Single(f => f.IdLogro == LogroJugarPrimera).FechaObtencion);
                Assert.Equal(fechaTres, filas.Single(f => f.IdLogro == LogroGanarPrimera).FechaObtencion);
            }
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idUsuario]);
        }
    }

    [Fact]
    public async Task Indice_unico_de_LogroUsuario_rechaza_duplicados()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idUsuario = await PrepararJugadorAsync(db, jugadas: 1, ganadas: 1, rachaMaxima: 1);

        try
        {
            // Dos escrituras que leen "sin fila" e insertan la misma tupla: el
            // índice único (IdUsuario, IdLogro) debe rechazar a la segunda. Es la
            // red de seguridad en la que se apoya el ON CONFLICT del upsert.
            using var alcanceA = _fixture.CrearScope();
            using var alcanceB = _fixture.CrearScope();
            var dbA = alcanceA.ServiceProvider.GetRequiredService<ChessDbContext>();
            var dbB = alcanceB.ServiceProvider.GetRequiredService<ChessDbContext>();

            var ahora = DateTime.UtcNow;
            dbA.LogrosUsuario.Add(NuevaFilaDeLogro(idUsuario, ahora));
            dbB.LogrosUsuario.Add(NuevaFilaDeLogro(idUsuario, ahora));
            await dbA.SaveChangesAsync();

            var excepcion = await Assert.ThrowsAsync<DbUpdateException>(() => dbB.SaveChangesAsync());
            Assert.True(ContieneSqlState(excepcion, PostgresErrorCodes.UniqueViolation));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idUsuario]);
        }
    }

    /// <summary>Ejecuta N evaluaciones de logros desde scopes independientes, en paralelo.</summary>
    private async Task AplicarEnParaleloAsync(int idUsuario, int tareas)
    {
        var alcances = Enumerable.Range(0, tareas).Select(_ => _fixture.CrearScope()).ToList();
        try
        {
            await Task.WhenAll(alcances.Select(a =>
                a.ServiceProvider.GetRequiredService<IEstadisticasRepository>()
                    .AplicarLogrosAsync(idUsuario)));
        }
        finally
        {
            foreach (var alcance in alcances)
            {
                alcance.Dispose();
            }
        }
    }

    private static LogroUsuarioEntity NuevaFilaDeLogro(int idUsuario, DateTime ahora) => new()
    {
        Progreso = 1,
        FechaObtencion = ahora,
        FechaCreacion = ahora,
        Estatus = 1,
        IdUsuarioCrea = 1,
        IdUsuario = idUsuario,
        IdLogro = LogroJugarPrimera,
    };

    /// <summary>Detecta un SQLSTATE concreto (p. ej. único 23505) en la cadena de excepciones.</summary>
    private static bool ContieneSqlState(Exception ex, string sqlState)
    {
        for (var actual = ex; actual is not null; actual = actual.InnerException)
        {
            if (actual is PostgresException postgres && postgres.SqlState == sqlState)
            {
                return true;
            }
        }

        return false;
    }


    [Fact]
    public async Task Obtener_logros_expone_meta_progreso_y_desbloqueo()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>();
        var idUsuario = await PrepararJugadorAsync(db, jugadas: 1, ganadas: 1, rachaMaxima: 1);

        try
        {
            await repo.AplicarLogrosAsync(idUsuario);
            var logros = await repo.ObtenerLogrosAsync(idUsuario);

            Assert.Equal(6, logros.Count);

            var ganarPrimera = logros.Single(l => l.Id == LogroGanarPrimera);
            Assert.Equal(1, ganarPrimera.Meta);
            Assert.Equal(1, ganarPrimera.Progreso);
            Assert.True(ganarPrimera.Desbloqueado);
            Assert.NotNull(ganarPrimera.FechaDesbloqueo);
            Assert.False(string.IsNullOrWhiteSpace(ganarPrimera.Descripcion));
            Assert.False(string.IsNullOrWhiteSpace(ganarPrimera.Tipo));

            var ganarDiez = logros.Single(l => l.Id == LogroGanarDiez);
            Assert.Equal(10, ganarDiez.Meta);
            Assert.Equal(1, ganarDiez.Progreso);
            Assert.False(ganarDiez.Desbloqueado);
            Assert.Null(ganarDiez.FechaDesbloqueo);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idUsuario]);
        }
    }

    /// <summary>Crea un usuario con su proyección de estadísticas y su racha.</summary>
    private static async Task<int> PrepararJugadorAsync(
        ChessDbContext db,
        int jugadas,
        int ganadas,
        int rachaMaxima)
    {
        var idUsuario = await PruebasDatos.CrearUsuarioAsync(
            db, $"logros-{PruebasDatos.SufijoUnico()}@test.local");

        db.EstadisticasJugador.Add(new EstadisticaJugadorEntity
        {
            PartidasJugadas = jugadas,
            PartidasGanadas = ganadas,
            PartidasTablas = 0,
            PartidasPerdidas = jugadas - ganadas,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = 1,
            IdUsuario = idUsuario,
        });

        db.RachasUsuario.Add(new RachaUsuarioEntity
        {
            ValorActual = rachaMaxima,
            ValorMaximo = rachaMaxima,
            FechaInicio = DateTime.UtcNow,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = 1,
            IdUsuario = idUsuario,
            IdTipoRacha = (int)TipoRacha.VictoriasConsecutivas,
        });

        await db.SaveChangesAsync().ConfigureAwait(false);
        return idUsuario;
    }
}
