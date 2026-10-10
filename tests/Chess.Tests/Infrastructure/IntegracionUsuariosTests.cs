using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Usuarios;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

[Collection("Postgres")]
public class IntegracionUsuariosTests
{
    private readonly FixturePostgres _fixture;

    public IntegracionUsuariosTests(FixturePostgres fixture) => _fixture = fixture;

    [Fact]
    public async Task Registrar_y_iniciar_sesion_en_base_real()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IContrasenaHasher>();

        var correo = $"it-{PruebasDatos.SufijoUnico()}@correo.dev";
        var caso = new RegistrarUsuario(usuarios, hasher);
        var idRegistrado = 0;
        try
        {
            var resultado = await caso.EjecutarAsync(new RegistrarUsuarioCommand("Ana", correo, "clave-#Segura1"));
            Assert.True(resultado.IsSuccess);
            idRegistrado = resultado.Value!.Id;

            // El hash persistido es el real (PBKDF2), no un marcador.
            var persistido = await usuarios.BuscarPorCorreoAsync(correo);
            Assert.NotNull(persistido);
            Assert.StartsWith("pbkdf2-sha256$", persistido!.ContrasenaHash);
            Assert.DoesNotContain(correo, persistido.ContrasenaHash);

            // Login correcto en la misma base.
            var login = new IniciarSesion(usuarios, hasher);
            var sesion = await login.EjecutarAsync(new IniciarSesionCommand(correo, "clave-#Segura1"));
            Assert.True(sesion.IsSuccess);
            Assert.Equal(idRegistrado, sesion.Value!.Id);
            Assert.Equal("Ana", sesion.Value.Nombre);

            // Credenciales incorrectas.
            var fallido = await login.EjecutarAsync(new IniciarSesionCommand(correo, "otra-clave"));
            Assert.True(fallido.IsFailure);
            Assert.Equal(ErrorCode.CredencialesInvalidas, fallido.Error!.Value.Code);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idRegistrado]);
        }
    }

    [Fact]
    public async Task Correo_duplicado_se_rechaza_por_indice_unico_de_la_base()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IContrasenaHasher>();

        var correo = $"it-{PruebasDatos.SufijoUnico()}@correo.dev";
        var caso = new RegistrarUsuario(usuarios, hasher);

        var primero = await caso.EjecutarAsync(new RegistrarUsuarioCommand("Uno", correo, "clave-uno"));
        Assert.True(primero.IsSuccess);
        var idPrimero = primero.Value!.Id;

        try
        {
            // La capa de aplicación lo detecta antes de tocar la base…
            var duplicado = await caso.EjecutarAsync(new RegistrarUsuarioCommand("Dos", correo.ToUpper(), "clave-dos"));
            Assert.True(duplicado.IsFailure);
            Assert.Equal(ErrorCode.CorreoOcupado, duplicado.Error!.Value.Code);

            // …y el índice único de la base es la garantía final: una inserción
            // directa con el mismo correo viola la restricción.
            var ex = await Assert.ThrowsAsync<DbUpdateException>(
                () => PruebasDatos.CrearUsuarioAsync(db, correo));
            Assert.NotNull(ex);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [idPrimero]);
        }
    }

    [Fact]
    public async Task Login_de_usuario_inexistente_se_rechaza()
    {
        using var scope = _fixture.CrearScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IContrasenaHasher>();

        var login = new IniciarSesion(usuarios, hasher);
        var resultado = await login.EjecutarAsync(
            new IniciarSesionCommand($"it-no-existe-{PruebasDatos.SufijoUnico()}@correo.dev", "x"));

        Assert.True(resultado.IsFailure);
        // Fase 9: el fallo de login es genérico, no distingue correo inexistente.
        Assert.Equal(ErrorCode.CredencialesInvalidas, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task El_marcador_del_usuario_sistema_no_permite_login()
    {
        using var scope = _fixture.CrearScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IContrasenaHasher>();

        // El usuario 1 (sistema) está sembrado con un hash-marcador que el
        // hasher real debe rechazar: no hay contraseña válida para el sistema.
        var login = new IniciarSesion(usuarios, hasher);
        var resultado = await login.EjecutarAsync(new IniciarSesionCommand("sistema@nexsmart.com.mx", "cualquiera"));

        Assert.True(resultado.IsFailure);
        Assert.Equal(ErrorCode.CredencialesInvalidas, resultado.Error!.Value.Code);
    }

    [Fact]
    public async Task Login_de_cuenta_desactivada_o_borrada_es_credencial_invalida()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IContrasenaHasher>();

        var correo = $"it-{PruebasDatos.SufijoUnico()}@correo.dev";
        var id = 0;
        try
        {
            var registro = new RegistrarUsuario(usuarios, hasher);
            var alta = await registro.EjecutarAsync(new RegistrarUsuarioCommand("Ana", correo, "clave-#Segura1"));
            Assert.True(alta.IsSuccess);
            id = alta.Value!.Id;

            var login = new IniciarSesion(usuarios, hasher);

            // Activa: inicia sesión.
            Assert.True((await login.EjecutarAsync(new IniciarSesionCommand(correo, "clave-#Segura1"))).IsSuccess);

            // Inactiva (IdEstadoUsuario = 2): se rechaza con el error genérico.
            await db.Usuarios.Where(u => u.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.IdEstadoUsuario, 2));
            var inactiva = await login.EjecutarAsync(new IniciarSesionCommand(correo, "clave-#Segura1"));
            Assert.True(inactiva.IsFailure);
            Assert.Equal(ErrorCode.CredencialesInvalidas, inactiva.Error!.Value.Code);

            // Reactivada pero soft-deleted (Estatus = 0): se rechaza igual.
            await db.Usuarios.Where(u => u.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.IdEstadoUsuario, 1).SetProperty(u => u.Estatus, 0));
            var borrada = await login.EjecutarAsync(new IniciarSesionCommand(correo, "clave-#Segura1"));
            Assert.True(borrada.IsFailure);
            Assert.Equal(ErrorCode.CredencialesInvalidas, borrada.Error!.Value.Code);
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [id]);
        }
    }

    [Fact]
    public async Task EstaActivoAsync_refleja_el_estado_de_la_cuenta()
    {
        using var scope = _fixture.CrearScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var usuarios = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();

        var id = await PruebasDatos.CrearUsuarioAsync(db, $"it-{PruebasDatos.SufijoUnico()}@correo.dev");
        try
        {
            // Activa.
            Assert.True(await usuarios.EstaActivoAsync(id));

            // Inactiva (IdEstadoUsuario = 2).
            await db.Usuarios.Where(u => u.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.IdEstadoUsuario, 2));
            Assert.False(await usuarios.EstaActivoAsync(id));

            // Reactivada pero soft-deleted (Estatus = 0).
            await db.Usuarios.Where(u => u.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.IdEstadoUsuario, 1).SetProperty(u => u.Estatus, 0));
            Assert.False(await usuarios.EstaActivoAsync(id));

            // Inexistente.
            Assert.False(await usuarios.EstaActivoAsync(int.MaxValue));
        }
        finally
        {
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: [id]);
        }
    }
}