using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Usuarios;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Usuarios;

public class CambiarContrasenaTests
{
    private static async Task<(FakeUsuarioRepository usuarios, FakeSesionUsuarioRepository sesiones)> PrepararAsync()
    {
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:vieja");
        var sesiones = new FakeSesionUsuarioRepository();
        await sesiones.AgregarAsync(new SesionUsuarioDatos(
            "jti-1", 7, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(60), null, null));
        await sesiones.AgregarAsync(new SesionUsuarioDatos(
            "jti-2", 7, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(60), null, null));
        return (usuarios, sesiones);
    }

    [Fact]
    public async Task Cambiar_con_actual_incorrecta_no_actualiza_ni_revoca()
    {
        var (usuarios, sesiones) = await PrepararAsync();
        var caso = new CambiarContrasena(usuarios, sesiones, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new CambiarContrasenaCommand(7, "mala", "nueva-#Segura1"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.ContrasenaActualIncorrecta, resultado.Error!.Value.Code);
        Assert.Equal("fake:vieja", usuarios.Usuarios.Single().ContrasenaHash);
        // Las sesiones siguen activas: nada se revocó.
        Assert.True(await sesiones.SesionActivaAsync("jti-1", 7));
        Assert.True(await sesiones.SesionActivaAsync("jti-2", 7));
    }

    [Fact]
    public async Task Cambiar_con_nueva_invalida_devuelve_operacion_invalida()
    {
        var (usuarios, sesiones) = await PrepararAsync();
        var caso = new CambiarContrasena(usuarios, sesiones, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new CambiarContrasenaCommand(7, "vieja", "corta"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
        Assert.Equal("fake:vieja", usuarios.Usuarios.Single().ContrasenaHash);
    }

    [Fact]
    public async Task Cambiar_exitoso_actualiza_el_hash_y_revoca_todas_las_sesiones()
    {
        var (usuarios, sesiones) = await PrepararAsync();
        var caso = new CambiarContrasena(usuarios, sesiones, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new CambiarContrasenaCommand(7, "vieja", "nueva-#Segura1"));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(7, resultado.Value!.Id);
        // El nuevo hash es el de la contraseña nueva (verificable con el hasher).
        Assert.Equal("fake:nueva-#Segura1", usuarios.Usuarios.Single().ContrasenaHash);
        // Todas las sesiones previas quedan revocadas.
        Assert.False(await sesiones.SesionActivaAsync("jti-1", 7));
        Assert.False(await sesiones.SesionActivaAsync("jti-2", 7));
    }

    [Fact]
    public async Task Cambiar_de_usuario_inexistente_devuelve_usuario_inexistente()
    {
        var caso = new CambiarContrasena(new FakeUsuarioRepository(), new FakeSesionUsuarioRepository(), new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new CambiarContrasenaCommand(99, "x", "nueva-#Segura1"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioInexistente, resultado.Error!.Value.Code);
    }
}
