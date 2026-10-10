using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Usuarios;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Usuarios;

/// <summary>
/// Ronda U: el registro de sesión del login purga oportunistamente las sesiones
/// expiradas del propio usuario (acota el crecimiento sin job en segundo plano)
/// y nunca toca las de otros usuarios.
/// </summary>
public class RegistrarSesionTests
{
    [Fact]
    public async Task Registrar_purga_las_expiradas_del_usuario_y_agrega_la_nueva()
    {
        var sesiones = new FakeSesionUsuarioRepository();
        var jtiExpirada = Guid.NewGuid().ToString();
        var jtiVigente = Guid.NewGuid().ToString();
        var jtiOtraDelMismoUsuario = Guid.NewGuid().ToString();
        await sesiones.AgregarAsync(new SesionUsuarioDatos(
            jtiExpirada, 7, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1), null, null));
        await sesiones.AgregarAsync(new SesionUsuarioDatos(
            jtiVigente, 7, DateTime.UtcNow, DateTime.UtcNow.AddHours(1), null, null));
        await sesiones.AgregarAsync(new SesionUsuarioDatos(
            jtiOtraDelMismoUsuario, 7, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(-1), null, null));

        var caso = new RegistrarSesion(sesiones);
        var jtiNueva = Guid.NewGuid().ToString();
        await caso.EjecutarAsync(new RegistrarSesionCommand(
            7, jtiNueva, DateTime.UtcNow, DateTime.UtcNow.AddHours(1), "203.0.113.7", "tests/1.0"));

        // Solo queda la vigente previa y la nueva; las expiradas desaparecen.
        Assert.Equal(2, sesiones.Sesiones.Count);
        Assert.DoesNotContain(sesiones.Sesiones, s => s.Token == jtiExpirada);
        Assert.DoesNotContain(sesiones.Sesiones, s => s.Token == jtiOtraDelMismoUsuario);
        Assert.True(await sesiones.SesionActivaAsync(jtiNueva, 7));

        // La nueva conserva los metadatos del cliente.
        var nueva = sesiones.Sesiones.Single(s => s.Token == jtiNueva);
        Assert.Equal("203.0.113.7", nueva.DireccionIp);
        Assert.Equal("tests/1.0", nueva.AgenteUsuario);
    }

    [Fact]
    public async Task Registrar_no_purga_las_expiradas_de_otros_usuarios()
    {
        var sesiones = new FakeSesionUsuarioRepository();
        var jtiOtroUsuario = Guid.NewGuid().ToString();
        await sesiones.AgregarAsync(new SesionUsuarioDatos(
            jtiOtroUsuario, 9, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow.AddHours(-1), null, null));

        var caso = new RegistrarSesion(sesiones);
        await caso.EjecutarAsync(new RegistrarSesionCommand(
            7, Guid.NewGuid().ToString(), DateTime.UtcNow, DateTime.UtcNow.AddHours(1), null, null));

        Assert.Contains(sesiones.Sesiones, s => s.Token == jtiOtroUsuario);
    }
}
