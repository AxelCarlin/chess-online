using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Usuarios;
using Chess.Tests.Application.Fakes;

namespace Chess.Tests.Application.Usuarios;

public class RegistrarUsuarioTests
{
    [Fact]
    public async Task Registrar_usuario_valido_crea_el_usuario_con_hash()
    {
        var usuarios = new FakeUsuarioRepository();
        var caso = new RegistrarUsuario(usuarios, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new RegistrarUsuarioCommand("Ana", "ANA@correo.dev", "secreto"));

        Assert.True(resultado.IsSuccess);
        Assert.True(resultado.Value!.Id > 0);
        Assert.Equal("Ana", resultado.Value.Nombre);
        Assert.Equal("ana@correo.dev", resultado.Value.Correo);

        var creado = Assert.Single(usuarios.Usuarios);
        Assert.Equal("fake:secreto", creado.ContrasenaHash);
        Assert.Equal(1, creado.IdUsuarioCrea); // usuario sistema (decisión Fase 2)
    }

    [Fact]
    public async Task Registrar_correo_duplicado_devuelve_error()
    {
        var usuarios = new FakeUsuarioRepository().ConUsuario(1, "ana@correo.dev", "fake:otra");
        var caso = new RegistrarUsuario(usuarios, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new RegistrarUsuarioCommand("Ana 2", "ANA@correo.dev", "secreto"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.CorreoOcupado, resultado.Error!.Value.Code);
        Assert.DoesNotContain(usuarios.Usuarios, u => u.Id > 1);
    }

    [Fact]
    public async Task Registrar_con_datos_vacios_devuelve_error()
    {
        var caso = new RegistrarUsuario(new FakeUsuarioRepository(), new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new RegistrarUsuarioCommand("", "", ""));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
    }
}