using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chess.Infrastructure.Persistence;
using Chess.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Api;

/// <summary>
/// Host de prueba de la API real (Program.cs) contra PostgreSQL con claves de
/// test propias (secreto/emisor/audiencia deterministas, cadena de la BD real).
/// </summary>
public class ApiPruebaFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Chess", FixturePostgres.CadenaConexion);
        builder.UseSetting("Jwt:Secret", "secreto-de-tests-ajedrez-online-2026-abcdef0123456789");
        builder.UseSetting("Jwt:Issuer", "https://ajedrez.test");
        builder.UseSetting("Jwt:Audience", "ajedrez-test-clientes");
        builder.UseSetting("Jwt:ExpirationMinutes", "60");
    }
}

/// <summary>
/// Flujo HTTP real del registro → login → endpoint protegido, contra la API
/// compuesta en Program.cs. La identidad autenticada debe proceder del JWT.
/// </summary>
[Collection("Postgres")]
public sealed class AuthEndpointsTests : IClassFixture<ApiPruebaFactory>
{
    private const string PrefijoCorreos = "it-api-";

    private readonly ApiPruebaFactory _fabrica;

    public AuthEndpointsTests(ApiPruebaFactory fabrica) => _fabrica = fabrica;

    private HttpClient CrearCliente() => _fabrica.CreateClient();

    private static string CorreoUnico() => $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev";

    private static object DatosRegistro(string correo) =>
        new { nombre = "Ana", correo, contrasena = "clave-#Segura1" };

    [Fact]
    public async Task Register_crea_usuario_y_no_devuelve_el_hash()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            var respuesta = await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            var usuario = cuerpo.GetProperty("usuario");
            var idRegistrado = usuario.GetProperty("id").GetInt32();
            Assert.True(idRegistrado > 0);
            Assert.Equal("Ana", usuario.GetProperty("nombre").GetString());
            Assert.Equal(correo, usuario.GetProperty("correo").GetString());

            // El hash de la contraseña jamás se devuelve al cliente.
            Assert.False(cuerpo.TryGetProperty("contrasenaHash", out _));
            Assert.DoesNotContain("pbkdf2", cuerpo.GetRawText(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Register_con_correo_duplicado_devuelve_conflict()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            var primero = await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            Assert.Equal(HttpStatusCode.Created, primero.StatusCode);

            var duplicado = await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));

            Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Register_con_entrada_invalida_devuelve_bad_request()
    {
        using var cliente = CrearCliente();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/register",
            new { nombre = "A", correo = "no-es-un-correo", contrasena = "corta" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Login_con_credenciales_correctas_devuelve_token_jwt()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));

            // El correo llega en mayúsculas: el login normaliza a minúsculas.
            var respuesta = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo = correo.ToUpperInvariant(), contrasena = "clave-#Segura1" });

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            var token = cuerpo.GetProperty("token").GetString();
            Assert.False(string.IsNullOrWhiteSpace(token));
            Assert.True(cuerpo.TryGetProperty("expiraEn", out _));
            Assert.Equal(correo, cuerpo.GetProperty("usuario").GetProperty("correo").GetString());
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Login_invalido_devuelve_401_generico_en_ambos_casos()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));

            // Contraseña incorrecta de un usuario que existe…
            var contrasenaIncorrecta = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo, contrasena = "clave-mal" });

            // …y correo que no existe.
            var correoInexistente = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo = $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev", contrasena = "clave-mal" });

            Assert.Equal(HttpStatusCode.Unauthorized, contrasenaIncorrecta.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, correoInexistente.StatusCode);

            // Respuesta idéntica: no revela cuál de las dos partes falló.
            var cuerpoA = await contrasenaIncorrecta.Content.ReadAsStringAsync();
            var cuerpoB = await correoInexistente.Content.ReadAsStringAsync();
            Assert.Equal(cuerpoA, cuerpoB);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    // ---- Ronda U: sesiones y revocación dirigida ----

    [Fact]
    public async Task Login_persiste_la_sesion_con_el_jti_del_token()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            var (id, token) = await RegistrarYLoginConIdAsync(cliente, correo);
            var jti = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler()
                .ReadJwtToken(token).Claims.First(c => c.Type == "jti").Value;

            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var sesion = await db.SesionesUsuario.AsNoTracking()
                .SingleAsync(s => s.IdUsuario == id && s.Token == jti);

            Assert.Equal((short)1, sesion.Estatus);
            Assert.True(sesion.FechaExpiracion > sesion.FechaInicio);
            // El JWT completo nunca se persiste: la columna Token guarda el jti.
            Assert.DoesNotContain(token, sesion.Token);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Token_con_sesion_cerrada_devuelve_401()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            var (id, token) = await RegistrarYLoginConIdAsync(cliente, correo);

            // Con la sesión activa, el endpoint responde.
            Assert.Equal(HttpStatusCode.OK, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);

            // Se cierra la sesión (mecanismo base de logout): el token sigue
            // firmado y vigente, pero deja de valer de inmediato.
            var cerradas = await CerrarSesionesAsync(id);
            Assert.Equal(1, cerradas);

            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Token_con_sesion_expirada_devuelve_401()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            var (id, token) = await RegistrarYLoginConIdAsync(cliente, correo);

            using (var scope = _fabrica.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                await db.SesionesUsuario.Where(s => s.IdUsuario == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.FechaExpiracion, DateTime.UtcNow.AddMinutes(-1)));
            }

            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    // ---- Ronda U: logout y cierre de todas las sesiones ----

    [Fact]
    public async Task Logout_invalida_el_token_actual()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            var token = await LoginAsync(cliente, correo);

            Assert.Equal(HttpStatusCode.OK, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);

            var logout = await PostConTokenAsync(cliente, "/api/auth/logout", token);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

            // El token sigue firmado y vigente, pero su sesión quedó cerrada.
            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Logout_no_afecta_a_otro_token_del_mismo_usuario()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            var token1 = await LoginAsync(cliente, correo);
            var token2 = await LoginAsync(cliente, correo);

            Assert.Equal(HttpStatusCode.NoContent, (await PostConTokenAsync(cliente, "/api/auth/logout", token1)).StatusCode);

            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", token1)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await ConTokenAsync(cliente, "/api/auth/me", token2)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Logout_todo_invalida_todos_los_tokens_del_usuario()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            var token1 = await LoginAsync(cliente, correo);
            var token2 = await LoginAsync(cliente, correo);

            Assert.Equal(HttpStatusCode.NoContent, (await PostConTokenAsync(cliente, "/api/auth/logout-todo", token1)).StatusCode);

            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", token1)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", token2)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Logout_todo_no_afecta_a_otro_usuario()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correoA));
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correoB));
            var tokenA = await LoginAsync(cliente, correoA);
            var tokenB = await LoginAsync(cliente, correoB);

            Assert.Equal(HttpStatusCode.NoContent, (await PostConTokenAsync(cliente, "/api/auth/logout-todo", tokenA)).StatusCode);

            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", tokenA)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await ConTokenAsync(cliente, "/api/auth/me", tokenB)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correoA, correoB);
        }
    }

    [Fact]
    public async Task Logout_sin_token_devuelve_401()
    {
        using var cliente = CrearCliente();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await cliente.PostAsync("/api/auth/logout", content: null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await cliente.PostAsync("/api/auth/logout-todo", content: null)).StatusCode);
    }

    // ---- Ronda U: cambio de contraseña ----

    [Fact]
    public async Task Cambiar_contrasena_con_actual_incorrecta_devuelve_400()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            var token = await LoginAsync(cliente, correo);

            var respuesta = await PostJsonConTokenAsync(cliente, "/api/auth/cambiar-contrasena", token,
                new { contrasenaActual = "no-es-la-actual", contrasenaNueva = "clave-Nueva#2" });

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            // El token actual sigue siendo válido: el cambio no ocurrió.
            Assert.Equal(HttpStatusCode.OK, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Cambiar_contrasena_con_nueva_invalida_devuelve_400()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            var token = await LoginAsync(cliente, correo);

            var respuesta = await PostJsonConTokenAsync(cliente, "/api/auth/cambiar-contrasena", token,
                new { contrasenaActual = "clave-#Segura1", contrasenaNueva = "corta" });

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Cambiar_contrasena_revoca_todos_los_tokens_y_emite_uno_nuevo()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            var viejo1 = await LoginAsync(cliente, correo);
            var viejo2 = await LoginAsync(cliente, correo);

            var respuesta = await PostJsonConTokenAsync(cliente, "/api/auth/cambiar-contrasena", viejo1,
                new { contrasenaActual = "clave-#Segura1", contrasenaNueva = "clave-Nueva#2" });
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var nuevo = (await respuesta.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("token").GetString();
            Assert.False(string.IsNullOrWhiteSpace(nuevo));

            // Los tokens anteriores (en ambos dispositivos) quedan revocados.
            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", viejo1)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", viejo2)).StatusCode);
            // El token nuevo del dispositivo actual funciona.
            Assert.Equal(HttpStatusCode.OK, (await ConTokenAsync(cliente, "/api/auth/me", nuevo!)).StatusCode);

            // La contraseña nueva permite iniciar sesión; la antigua ya no.
            var loginNueva = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo, contrasena = "clave-Nueva#2" });
            Assert.Equal(HttpStatusCode.OK, loginNueva.StatusCode);
            var loginVieja = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo, contrasena = "clave-#Segura1" });
            Assert.Equal(HttpStatusCode.Unauthorized, loginVieja.StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Cambiar_contrasena_sin_token_devuelve_401()
    {
        using var cliente = CrearCliente();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/cambiar-contrasena",
            new { contrasenaActual = "x", contrasenaNueva = "clave-Nueva#2" });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Me_sin_token_devuelve_401()
    {
        using var cliente = CrearCliente();

        var respuesta = await cliente.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Me_con_token_devuelve_identidad_del_token_no_del_query()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            var registro = await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            var idRegistrado = (await registro.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("usuario").GetProperty("id").GetInt32();

            var login = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo, contrasena = "clave-#Segura1" });
            var token = (await login.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("token").GetString();

            // El cliente intenta suplantar otra identidad con un query param…
            var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me?idUsuario=999");
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var respuesta = await cliente.SendAsync(peticion);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

            // …y la identidad sigue procediendo del token, no del query.
            Assert.Equal(idRegistrado, cuerpo.GetProperty("idUsuario").GetInt32());
            Assert.NotEqual(999, cuerpo.GetProperty("idUsuario").GetInt32());
            Assert.Equal("Ana", cuerpo.GetProperty("nombre").GetString());
            Assert.Equal(correo, cuerpo.GetProperty("correo").GetString());
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Login_de_cuenta_desactivada_devuelve_401_generico()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
            await DesactivarAsync(correo);

            // Cuenta existente pero inactiva…
            var inactiva = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo, contrasena = "clave-#Segura1" });

            // …y cuenta inexistente: mismo 401 y mismo cuerpo (Ronda T).
            var inexistente = await cliente.PostAsJsonAsync("/api/auth/login",
                new { correo = $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev", contrasena = "clave-#Segura1" });

            Assert.Equal(HttpStatusCode.Unauthorized, inactiva.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
            Assert.Equal(await inexistente.Content.ReadAsStringAsync(), await inactiva.Content.ReadAsStringAsync());
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Endpoint_protegido_con_cuenta_desactivada_devuelve_401()
    {
        var correo = CorreoUnico();
        using var cliente = CrearCliente();
        try
        {
            var token = await RegistrarYLoginAsync(cliente, correo);

            // Activa: el endpoint responde.
            Assert.Equal(HttpStatusCode.OK, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);

            // Desactivada después de emitir el token: se rechaza aunque el JWT
            // siga vigente (revalidación por petición, Ronda T).
            await DesactivarAsync(correo);
            Assert.Equal(HttpStatusCode.Unauthorized, (await ConTokenAsync(cliente, "/api/auth/me", token)).StatusCode);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    private async Task DesactivarAsync(string correo)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        await db.Usuarios
            .Where(u => u.Correo == correo)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IdEstadoUsuario, 2));
    }

    private static async Task<string> RegistrarYLoginAsync(HttpClient cliente, string correo)
    {
        await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
        var login = await cliente.PostAsJsonAsync("/api/auth/login",
            new { correo, contrasena = "clave-#Segura1" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    private static async Task<(int id, string token)> RegistrarYLoginConIdAsync(HttpClient cliente, string correo)
    {
        var registro = await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
        var id = (await registro.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("usuario").GetProperty("id").GetInt32();

        var login = await cliente.PostAsJsonAsync("/api/auth/login",
            new { correo, contrasena = "clave-#Segura1" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        return (id, token);
    }

    private static async Task<string> LoginAsync(HttpClient cliente, string correo)
    {
        var login = await cliente.PostAsJsonAsync("/api/auth/login",
            new { correo, contrasena = "clave-#Segura1" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    private static Task<HttpResponseMessage> PostConTokenAsync(HttpClient cliente, string ruta, string token)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Post, ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente.SendAsync(peticion);
    }

    private static Task<HttpResponseMessage> PostJsonConTokenAsync<T>(HttpClient cliente, string ruta, string token, T cuerpo)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Post, ruta) { Content = JsonContent.Create(cuerpo) };
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente.SendAsync(peticion);
    }

    private async Task<int> CerrarSesionesAsync(int idUsuario)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        return await db.SesionesUsuario
            .Where(s => s.IdUsuario == idUsuario)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Estatus, (short)0));
    }

    private static Task<HttpResponseMessage> ConTokenAsync(HttpClient cliente, string ruta, string token)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente.SendAsync(peticion);
    }

    private async Task LimpiarUsuariosAsync(params string[] correos)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var ids = await db.Usuarios
            .Where(u => correos.Contains(u.Correo))
            .Select(u => u.Id)
            .ToListAsync();
        await PruebasDatos.LimpiarAsync(db, idsUsuarios: ids);
    }
}