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

        var resultado = await caso.EjecutarAsync(new RegistrarUsuarioCommand("Ana", "ANA@correo.dev", "clave-secreta"));

        Assert.True(resultado.IsSuccess);
        Assert.True(resultado.Value!.Id > 0);
        Assert.Equal("Ana", resultado.Value.Nombre);
        Assert.Equal("ana@correo.dev", resultado.Value.Correo);

        var creado = Assert.Single(usuarios.Usuarios);
        Assert.Equal("fake:clave-secreta", creado.ContrasenaHash);
        Assert.Equal(1, creado.IdUsuarioCrea); // usuario sistema (decisión Fase 2)
    }

    [Fact]
    public async Task Registrar_correo_duplicado_devuelve_error()
    {
        var usuarios = new FakeUsuarioRepository().ConUsuario(1, "ana@correo.dev", "fake:otra");
        var caso = new RegistrarUsuario(usuarios, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new RegistrarUsuarioCommand("Ana 2", "ANA@correo.dev", "clave-secreta"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.CorreoOcupado, resultado.Error!.Value.Code);
        Assert.DoesNotContain(usuarios.Usuarios, u => u.Id > 1);
    }

    [Theory]
    [InlineData("A", "ana@correo.dev", "clave-secreta")]             // nombre demasiado corto
    [InlineData("Ana", "no-es-un-correo", "clave-secreta")]          // correo con formato inválido
    [InlineData("Ana", "ana@correo.dev", "corta")]                   // contraseña demasiado corta
    [InlineData("Ana", "ana@correo.dev", "clave-secreta-y-larga")]  // válido (control)
    public async Task Registrar_datos_de_entrada_validados(
        string nombre, string correo, string contrasena)
    {
        var usuarios = new FakeUsuarioRepository();
        var caso = new RegistrarUsuario(usuarios, new FakeContrasenaHasher());

        var resultado = await caso.EjecutarAsync(new RegistrarUsuarioCommand(nombre, correo, contrasena));

        var valido = nombre.Length is >= 2 and <= 100
            && correo == "ana@correo.dev"
            && contrasena.Length is >= 8 and <= 128;
        Assert.Equal(valido, resultado.IsSuccess);
        if (valido)
        {
            Assert.Equal("fake:" + contrasena, Assert.Single(usuarios.Usuarios).ContrasenaHash);
        }
        else
        {
            Assert.Equal(ErrorCode.OperacionInvalida, resultado.Error!.Value.Code);
            Assert.DoesNotContain(usuarios.Usuarios, u => u.Id > 0);
        }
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