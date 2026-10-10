using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

/// <summary>
/// Integración del repositorio de logros/rachas (mejora M1): el upsert de
/// <c>LogroUsuario</c> es idempotente y seguro en concurrencia fuera del lock
/// de la liquidación Elo, y <c>VerificarLogroAsync</c> resuelve por IdLogro.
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
    public async Task Aplicar_logros_concurrente_no_viola_el_unico()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idUsuario = await PrepararJugadorAsync(db, jugadas: 1, ganadas: 1, rachaMaxima: 1);

        try
        {
            using var alcanceUno = _fixture.CrearScope();
            using var alcanceDos = _fixture.CrearScope();
            var repoUno = alcanceUno.ServiceProvider.GetRequiredService<IEstadisticasRepository>();
            var repoDos = alcanceDos.ServiceProvider.GetRequiredService<IEstadisticasRepository>();

            // Dos evaluaciones simultáneas del mismo usuario (fuera del lock Elo).
            await Task.WhenAll(
                repoUno.AplicarLogrosAsync(idUsuario),
                repoDos.AplicarLogrosAsync(idUsuario));

            using var lectura = _fixture.CrearScope();
            var d = lectura.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Equal(6, await d.LogrosUsuario.CountAsync(lu => lu.IdUsuario == idUsuario));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idUsuario]);
        }
    }

    [Fact]
    public async Task Verificar_logro_resuelve_por_id()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<IEstadisticasRepository>();
        var idUsuario = await PrepararJugadorAsync(db, jugadas: 1, ganadas: 1, rachaMaxima: 1);

        try
        {
            await repo.AplicarLogrosAsync(idUsuario);

            Assert.True(await repo.VerificarLogroAsync(idUsuario, LogroJugarPrimera));
            Assert.True(await repo.VerificarLogroAsync(idUsuario, LogroGanarPrimera));
            Assert.False(await repo.VerificarLogroAsync(idUsuario, LogroGanarDiez));
            Assert.False(await repo.VerificarLogroAsync(idUsuario, 999));
            Assert.False(await repo.VerificarLogroAsync(int.MaxValue, LogroGanarPrimera));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idUsuario]);
        }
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
