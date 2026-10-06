using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Usuarios;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Usuarios;

public class IniciarSesionTests
{
    [Fact]
    public async Task Iniciar_sesion_con_credenciales_correctas_devuelve_el_usuario()
    {
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:secreto");
        var caso = new IniciarSesion(usuarios, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new IniciarSesionCommand("ANA@correo.dev", "secreto"));

        Assert.True(resultado.IsSuccess);
        Assert.Equal(7, resultado.Value!.Id);
        Assert.Equal("ana@correo.dev", resultado.Value.Correo);
    }

    [Fact]
    public async Task Iniciar_sesion_con_correo_inexistente_devuelve_usuario_inexistente()
    {
        var caso = new IniciarSesion(new FakeUsuarioRepository(), new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new IniciarSesionCommand("nadie@correo.dev", "secreto"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.UsuarioInexistente, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Iniciar_sesion_con_contrasena_incorrecta_devuelve_credenciales_invalidas()
    {
        var usuarios = new FakeUsuarioRepository().ConUsuario(7, "ana@correo.dev", "fake:secreto");
        var caso = new IniciarSesion(usuarios, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new IniciarSesionCommand("ana@correo.dev", "incorrecta"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.CredencialesInvalidas, resultado.Error!.Value.Code);
    }
}