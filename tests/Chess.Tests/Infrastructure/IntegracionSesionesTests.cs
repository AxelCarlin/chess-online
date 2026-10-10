using Chess.Application.Abstractions.Persistence;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

/// <summary>
/// Integración del repositorio de sesiones (Ronda U) contra PostgreSQL real:
/// registro, comprobación de vigencia/estado, cierre por jti, cierre total por
/// usuario y purga de expiradas sobre la tabla existente <c>SesionUsuario</c>.
/// </summary>
[Collection("Postgres")]
public class IntegracionSesionesTests
{
    private readonly FixturePostgres _fixture;

    public IntegracionSesionesTests(FixturePostgres fixture) => _fixture = fixture;

    [Fact]
    public async Task Sesion_activa_solo_con_estatus_y_vigencia_correctos()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var sesiones = scope.ServiceProvider.GetRequiredService<ISesionUsuarioRepository>();

        var id = await PruebasDatos.CrearUsuarioAsync(db, $"it-{PruebasDatos.SufijoUnico()}@correo.dev");
        var jti = Guid.NewGuid().ToString();
        try
        {
            await sesiones.AgregarAsync(new SesionUsuarioDatos(
                jti, id, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(60), "127.0.0.1", "tests"));

            Assert.True(await sesiones.SesionActivaAsync(jti, id));
            // Ni otro usuario ni otro jti pueden usar la sesión.
            Assert.False(await sesiones.SesionActivaAsync(jti, int.MaxValue));
            Assert.False(await sesiones.SesionActivaAsync(Guid.NewGuid().ToString(), id));

            // Cerrar por jti la desactiva (idempotente).
            Assert.Equal(1, await sesiones.CerrarPorJtiAsync(jti, id));
            Assert.False(await sesiones.SesionActivaAsync(jti, id));
            Assert.Equal(0, await sesiones.CerrarPorJtiAsync(jti, id));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [id]);
        }
    }

    [Fact]
    public async Task Sesion_expirada_no_esta_activa_y_la_purga_la_elimina()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var sesiones = scope.ServiceProvider.GetRequiredService<ISesionUsuarioRepository>();

        var id = await PruebasDatos.CrearUsuarioAsync(db, $"it-{PruebasDatos.SufijoUnico()}@correo.dev");
        var jti = Guid.NewGuid().ToString();
        try
        {
            await sesiones.AgregarAsync(new SesionUsuarioDatos(
                jti, id, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1), null, null));

            Assert.False(await sesiones.SesionActivaAsync(jti, id));
            Assert.Equal(1, await sesiones.LimpiarExpiradasAsync(id, DateTime.UtcNow));
            Assert.False(await db.SesionesUsuario.AnyAsync(s => s.Token == jti));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [id]);
        }
    }

    [Fact]
    public async Task CerrarTodas_cierra_las_del_usuario_y_solo_esas()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var sesiones = scope.ServiceProvider.GetRequiredService<ISesionUsuarioRepository>();

        var idA = await PruebasDatos.CrearUsuarioAsync(db, $"it-{PruebasDatos.SufijoUnico()}@correo.dev");
        var idB = await PruebasDatos.CrearUsuarioAsync(db, $"it-{PruebasDatos.SufijoUnico()}@correo.dev");
        var jtiA1 = Guid.NewGuid().ToString();
        var jtiA2 = Guid.NewGuid().ToString();
        var jtiB = Guid.NewGuid().ToString();
        try
        {
            var expira = DateTime.UtcNow.AddMinutes(60);
            await sesiones.AgregarAsync(new SesionUsuarioDatos(jtiA1, idA, DateTime.UtcNow, expira, null, null));
            await sesiones.AgregarAsync(new SesionUsuarioDatos(jtiA2, idA, DateTime.UtcNow, expira, null, null));
            await sesiones.AgregarAsync(new SesionUsuarioDatos(jtiB, idB, DateTime.UtcNow, expira, null, null));

            Assert.Equal(2, await sesiones.CerrarTodasAsync(idA));

            Assert.False(await sesiones.SesionActivaAsync(jtiA1, idA));
            Assert.False(await sesiones.SesionActivaAsync(jtiA2, idA));
            // Las sesiones de otro usuario no se tocan.
            Assert.True(await sesiones.SesionActivaAsync(jtiB, idB));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idA, idB]);
        }
    }
}
