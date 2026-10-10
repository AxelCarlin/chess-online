using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Chess.Api.Hubs;
using Chess.Api.Realtime;
using Chess.Infrastructure.Persistence;
using Chess.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Api;

/// <summary>
/// Infraestructura SignalR (Fase 11) contra la API real (Program.cs + JWT +
/// PostgreSQL): la identidad de la conexión debe provenir única y
/// exclusivamente del access token del handshake; nunca de parámetros del
/// cliente. Se usa el cliente oficial (Microsoft.AspNetCore.SignalR.Client) con
/// transporte LongPolling a través del TestServer (WebApplicationFactory).
/// </summary>
[Collection("Postgres")]
public sealed class SignalRConexionTests : IClassFixture<ApiPruebaFactory>
{
    private const string PrefijoCorreos = "it-api-signalr-";

    // Mismos valores que configura ApiPruebaFactory.
    private const string SecretoTest = "secreto-de-tests-ajedrez-online-2026-abcdef0123456789";
    private const string IssuerTest = "https://ajedrez.test";
    private const string AudienceTest = "ajedrez-test-clientes";

    private readonly ApiPruebaFactory _fabrica;

    public SignalRConexionTests(ApiPruebaFactory fabrica) => _fabrica = fabrica;

    private static string CorreoUnico() => $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev";

    private static object DatosRegistro(string correo) =>
        new { nombre = "Ana", correo, contrasena = "clave-#Segura1" };

    private static async Task<(int id, string token)> RegistrarYAutenticarAsync(HttpClient cliente, string correo)
    {
        await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
        var login = await cliente.PostAsJsonAsync("/api/auth/login", new { correo, contrasena = "clave-#Segura1" });
        var cuerpo = await login.Content.ReadFromJsonAsync<JsonElement>();
        return (cuerpo.GetProperty("usuario").GetProperty("id").GetInt32(),
            cuerpo.GetProperty("token").GetString()!);
    }

    private static string GenerarTokenExpirado(int idUsuario)
    {
        // El constructor de JwtSecurityToken exige Expires > NotBefore, así que se
        // firma manualmente el mismo JWT (misma clave/emisor/audiencia) con una
        // vida ya vencida: NotBefore hace 1 hora, Expires hace 5 minutos.
        var ahora = DateTime.UtcNow;
        var claims = new[]
        {
            new System.Security.Claims.Claim("sub", idUsuario.ToString()),
            new System.Security.Claims.Claim("email", "expirado@correo.dev"),
            new System.Security.Claims.Claim("name", "Expirado"),
            new System.Security.Claims.Claim("jti", Guid.NewGuid().ToString()),
        };

        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
            issuer: IssuerTest,
            audience: AudienceTest,
            claims: claims,
            notBefore: ahora.AddHours(-1),
            expires: ahora.AddMinutes(-5),
            signingCredentials: new Microsoft.IdentityModel.Tokens.SigningCredentials(
                new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                    System.Text.Encoding.UTF8.GetBytes(SecretoTest)),
                Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256));

        return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
    }

    private IRegistroConexionesActivas ResolverRegistro() =>
        _fabrica.Services.GetRequiredService<IRegistroConexionesActivas>();

    /// <summary>Segundo (o enésimo) login del mismo usuario: otra sesión con jti distinto.</summary>
    private static async Task<string> LoginAsync(HttpClient cliente, string correo)
    {
        var login = await cliente.PostAsJsonAsync("/api/auth/login",
            new { correo, contrasena = "clave-#Segura1" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    private async Task<HttpResponseMessage> PostConTokenAsync(
        HttpClient cliente, string ruta, string token, object? cuerpo = null)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Post, ruta)
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
        };
        if (cuerpo is not null)
        {
            peticion.Content = JsonContent.Create(cuerpo);
        }

        return await cliente.SendAsync(peticion);
    }

    /// <summary>
    /// Cliente oficial de SignalR sobre el TestServer (transporte LongPolling,
    /// el mismo protocolo y autenticación que en WebSocket). El token viaja como
    /// cabecera Authorization en negotiate y como access_token en el handshake.
    /// </summary>
    private HubConnection CrearConexion(string? token, string? queryExtra = null)
    {
        var baseUri = _fabrica.Server.BaseAddress.ToString().TrimEnd('/');
        var url = baseUri + ChessHub.Ruta;
        if (queryExtra is not null)
        {
            url += "?" + queryExtra;
        }

        return new HubConnectionBuilder()
            .WithUrl(url, opciones =>
            {
                opciones.Transports = HttpTransportType.LongPolling;
                opciones.HttpMessageHandlerFactory = _ => _fabrica.Server.CreateHandler();
                opciones.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
    }

    private static async Task EsperarHastaAsync(Func<bool> condicion, TimeSpan? tiempo = null)
    {
        var limite = DateTime.UtcNow + (tiempo ?? TimeSpan.FromSeconds(3));
        while (DateTime.UtcNow < limite)
        {
            if (condicion())
            {
                return;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException("La condición no se cumplió a tiempo.");
    }

    private async Task LimpiarAsync(
        int? idPartida = null,
        IEnumerable<string>? correos = null,
        IEnumerable<int>? idsSolicitudes = null,
        IEnumerable<int>? idsConfiguraciones = null)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idsUsuarios = correos is null
            ? null
            : await db.Usuarios.Where(u => correos.Contains(u.Correo)).Select(u => u.Id).ToListAsync();
        await PruebasDatos.LimpiarAsync(db, idPartida, idsSolicitudes, idsUsuarios, idsConfiguraciones);
    }

    private async Task<int> CrearConfiguracionAsync()
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        return await PruebasDatos.CrearConfiguracionAsync(db);
    }

    // ---- Respuestas del hub serializadas (JSON camelCase) ----

    public sealed record PingRepuesta(int idUsuario, string connectionId, string[] grupos);

    public sealed record GrupoRepuesta(bool exito, string? error, string? grupo);

    // ---- Autenticación del handshake ----

    [Fact]
    public async Task Negotiate_sin_token_devuelve_401_sin_detalles_sensibles()
    {
        using var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.PostAsync(
            "/hubs/chess/negotiate?negotiateVersion=1",
            new StringContent("[]", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        // El 401 no revela información del sistema (cuerpo vacío).
        Assert.Equal(string.Empty, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Negotiate_con_token_invalido_devuelve_401()
    {
        using var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "no-es-un-jwt");

        var respuesta = await cliente.PostAsync(
            "/hubs/chess/negotiate?negotiateVersion=1",
            new StringContent("[]", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Negotiate_con_token_expirado_devuelve_401()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, _) = await RegistrarYAutenticarAsync(cliente, correo);
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", GenerarTokenExpirado(id));

            var respuesta = await cliente.PostAsync(
                "/hubs/chess/negotiate?negotiateVersion=1",
                new StringContent("[]", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Negotiate_con_cuenta_inactiva_devuelve_401()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token) = await RegistrarYAutenticarAsync(cliente, correo);

            // La cuenta se desactiva después de emitir el token: la revalidación
            // (Ronda T) corta también el handshake de SignalR, no solo la API REST.
            using (var scope = _fabrica.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                await db.Usuarios.Where(u => u.Id == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(u => u.IdEstadoUsuario, 2));
            }

            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var respuesta = await cliente.PostAsync(
                "/hubs/chess/negotiate?negotiateVersion=1",
                new StringContent("[]", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Negotiate_con_token_valido_devuelve_200_con_token_de_conexion()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (_, token) = await RegistrarYAutenticarAsync(cliente, correo);
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var respuesta = await cliente.PostAsync(
                "/hubs/chess/negotiate?negotiateVersion=1",
                new StringContent("[]", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(string.IsNullOrWhiteSpace(cuerpo.GetProperty("connectionToken").GetString()));
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Negotiate_acepta_el_access_token_en_el_query_string_del_hub()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (_, token) = await RegistrarYAutenticarAsync(cliente, correo);

            // Convención estándar de ASP.NET Core para WebSockets: el token viaja
            // como "access_token" en el query string de la ruta del hub.
            var respuesta = await cliente.PostAsync(
                $"/hubs/chess/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}",
                new StringContent("[]", Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Conexion_sin_token_no_se_establece()
    {
        var conexion = CrearConexion(null);
        await Assert.ThrowsAnyAsync<Exception>(() => conexion.StartAsync());
        await conexion.DisposeAsync();
    }

    [Fact]
    public async Task Conexion_con_token_invalido_no_se_establece()
    {
        var conexion = CrearConexion("token-invalido");
        await Assert.ThrowsAnyAsync<Exception>(() => conexion.StartAsync());
        await conexion.DisposeAsync();
    }

    [Fact]
    public async Task Conexion_con_token_expirado_no_se_establece()
    {
        var idSolo = 1; // No hace falta insertar en BD: un token expirado se rechaza antes de usar la identidad.
        var conexion = CrearConexion(GenerarTokenExpirado(idSolo));
        await Assert.ThrowsAnyAsync<Exception>(() => conexion.StartAsync());
        await conexion.DisposeAsync();
    }

    // ---- Identidad de la conexión ----

    [Fact]
    public async Task Conexion_autenticada_recibe_la_identidad_del_jwt()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token) = await RegistrarYAutenticarAsync(cliente, correo);
            await using var conexion = CrearConexion(token);
            await conexion.StartAsync();

            var ping = await conexion.InvokeAsync<PingRepuesta>("PingAsync");

            Assert.Equal(id, ping.idUsuario);
            Assert.False(string.IsNullOrWhiteSpace(ping.connectionId));
            Assert.Empty(ping.grupos);
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task El_cliente_no_puede_cambiar_su_identidad_con_un_IdUsuario_ajeno()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (idA, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (idB, _) = await RegistrarYAutenticarAsync(cliente, correoB);

            // El cliente intenta presentarse como idB en la URL del hub.
            await using var conexion = CrearConexion(tokenA, queryExtra: $"idUsuario={idB}");
            await conexion.StartAsync();

            var ping = await conexion.InvokeAsync<PingRepuesta>("PingAsync");

            // La identidad sigue siendo la del token (A); idB es ignorado.
            Assert.Equal(idA, ping.idUsuario);
            Assert.NotEqual(idB, ping.idUsuario);
        }
        finally
        {
            await LimpiarAsync(correos: [correoA, correoB]);
        }
    }

    // ---- Conexiones: varias por usuario ----

    [Fact]
    public async Task Un_usuario_puede_tener_varias_conexiones_y_desconectar_una_no_elimina_las_demas()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token) = await RegistrarYAutenticarAsync(cliente, correo);
            var registro = ResolverRegistro();

            var c1 = CrearConexion(token);
            var c2 = CrearConexion(token);
            await c1.StartAsync();
            await c2.StartAsync();

            // StartAsync resuelve con el handshake; OnConnectedAsync del servidor
            // puede completarse un instante después → esperamos el registro.
            await EsperarHastaAsync(() => registro.ObtenerConnectionIds(id).Count == 2);
            Assert.Equal(2, registro.ObtenerConnectionIds(id).Count);
            Assert.True(registro.TieneConexiones(id));

            // Desconectar la primera no retira la segunda.
            await c1.DisposeAsync();
            await EsperarHastaAsync(() => registro.ObtenerConnectionIds(id).Count == 1);
            Assert.Single(registro.ObtenerConnectionIds(id));

            await c2.DisposeAsync();
            await EsperarHastaAsync(() => !registro.TieneConexiones(id));
            Assert.False(registro.TieneConexiones(id));
        }
        finally
        {
            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var idsUsuarios = await db.Usuarios.Where(u => u.Correo == correo).Select(u => u.Id).ToListAsync();
            await PruebasDatos.LimpiarAsync(db, idsUsuarios: idsUsuarios);
        }
    }

    // ---- Grupos ----

    [Fact]
    public async Task Unirse_al_grupo_de_partida_requiere_ser_participante()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        var correoC = CorreoUnico();
        var idConfig = await CrearConfiguracionAsync();
        using var cliente = _fabrica.CreateClient();
        int? idSolicitudA = null;
        int? idSolicitudB = null;
        int? idPartida = null;
        try
        {
            var (idA, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (_, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            var (_, tokenC) = await RegistrarYAutenticarAsync(cliente, correoC);

            // Crear una partida real con A y B participantes (matchmaking HTTP).
            var cuerpo = new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig };
            var reqA = new HttpRequestMessage(HttpMethod.Post, "/api/matchmaking/request")
            {
                Content = JsonContent.Create(cuerpo),
                Headers = { Authorization = new AuthenticationHeaderValue("Bearer", tokenA) },
            };
            var respuestaA = await cliente.SendAsync(reqA);
            idSolicitudA = (await respuestaA.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();

            var reqB = new HttpRequestMessage(HttpMethod.Post, "/api/matchmaking/request")
            {
                Content = JsonContent.Create(cuerpo),
                Headers = { Authorization = new AuthenticationHeaderValue("Bearer", tokenB) },
            };
            var respuestaB = await cliente.SendAsync(reqB);
            var cuerpoB = await respuestaB.Content.ReadFromJsonAsync<JsonElement>();
            idSolicitudB = cuerpoB.GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();
            idPartida = cuerpoB.GetProperty("emparejamiento").GetProperty("idPartida").GetInt32();

            var registro = ResolverRegistro();
            await using var ca = CrearConexion(tokenA);
            await using var cc = CrearConexion(tokenC);
            await ca.StartAsync();
            await cc.StartAsync();

            // A (participante) puede unirse al grupo de su partida.
            var grupoA = await ca.InvokeAsync<GrupoRepuesta>("UnirseAGrupoDePartidaAsync", idPartida.Value);
            Assert.True(grupoA.exito);
            Assert.Equal(ChessHub.NombreGrupoPartida(idPartida.Value), grupoA.grupo);
            Assert.True(grupoA.exito);
            Assert.Equal(ChessHub.NombreGrupoPartida(idPartida.Value), grupoA.grupo);

            // El registro en memoria refleja el grupo.
            Assert.Contains(ChessHub.NombreGrupoPartida(idPartida.Value),
                registro.ObtenerGrupos(ca.ConnectionId!));

            // A no puede unirse a un grupo de una partida inexistente.
            var inexistente = await ca.InvokeAsync<GrupoRepuesta>("UnirseAGrupoDePartidaAsync", int.MaxValue);
            Assert.False(inexistente.exito);

            // C (no participante) no puede unirse al grupo.
            var ajeno = await cc.InvokeAsync<GrupoRepuesta>("UnirseAGrupoDePartidaAsync", idPartida.Value);
            Assert.False(ajeno.exito);

            // La identidad de C prevalece: A sigue siendo quién es pese a intentos.
            var pingA = await ca.InvokeAsync<PingRepuesta>("PingAsync");
            Assert.Equal(idA, pingA.idUsuario);
        }
        finally
        {
            await LimpiarAsync(
                idPartida,
                [correoA, correoB, correoC],
                idsSolicitudes: idSolicitudA is null || idSolicitudB is null ? null : [idSolicitudA.Value, idSolicitudB.Value],
                idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task El_estado_de_conexiones_y_grupos_no_se_persiste_en_postgres()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token) = await RegistrarYAutenticarAsync(cliente, correo);

            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var usuariosInicial = await db.Usuarios.CountAsync();

            var registro = ResolverRegistro();
            var c1 = CrearConexion(token);
            var c2 = CrearConexion(token);
            await c1.StartAsync();
            await c2.StartAsync();
            await c1.InvokeAsync<PingRepuesta>("PingAsync");
            await c2.InvokeAsync<PingRepuesta>("PingAsync");

            // Simula la infraestructura de grupos preparada: asociación en memoria.
            registro.AgregarAGrupo(c1.ConnectionId!, ChessHub.NombreGrupoPartida(7));
            Assert.Contains(ChessHub.NombreGrupoPartida(7), registro.ObtenerGrupos(c1.ConnectionId!));

            // La BD no se tocó: no existen tablas de conexiones/grupos y el
            // número de usuarios sigue igual.
            var tablas = await db.Database
                .SqlQueryRaw<string>(
                    "SELECT table_name::text FROM information_schema.tables " +
                    "WHERE table_schema = 'public' AND (table_name LIKE 'Conexion%' OR table_name LIKE 'Grupo%')")
                .ToListAsync();
            Assert.Empty(tablas);
            Assert.Equal(usuariosInicial, await db.Usuarios.CountAsync());
            Assert.Equal(2, registro.ObtenerConnectionIds(id).Count);

            await c1.DisposeAsync();
            await c2.DisposeAsync();
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    // ---- Ronda U: la revocación de sesión cierra las conexiones vivas ----

    [Fact]
    public async Task Logout_cierra_la_conexion_signalr_de_la_sesion()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token) = await RegistrarYAutenticarAsync(cliente, correo);
            var registro = ResolverRegistro();

            await using var conexion = CrearConexion(token);
            await conexion.StartAsync();
            await EsperarHastaAsync(() => registro.TieneConexiones(id));

            var logout = await PostConTokenAsync(cliente, "/api/auth/logout", token);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

            // El servidor fuerza el cierre: el cliente pasa a Disconnected y el
            // registro en memoria deja de tener la conexión.
            await EsperarHastaAsync(() => conexion.State == HubConnectionState.Disconnected);
            await EsperarHastaAsync(() => !registro.TieneConexiones(id));
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Logout_de_una_sesion_no_cierra_las_conexiones_de_otra_sesion_del_mismo_usuario()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token1) = await RegistrarYAutenticarAsync(cliente, correo);
            var token2 = await LoginAsync(cliente, correo);
            var registro = ResolverRegistro();

            await using var c1 = CrearConexion(token1);
            await using var c2 = CrearConexion(token2);
            await c1.StartAsync();
            await c2.StartAsync();
            await EsperarHastaAsync(() => registro.ObtenerConnectionIds(id).Count == 2);

            Assert.Equal(HttpStatusCode.NoContent,
                (await PostConTokenAsync(cliente, "/api/auth/logout", token1)).StatusCode);

            // Solo cae la conexión de la sesión (jti) revocada.
            await EsperarHastaAsync(() => c1.State == HubConnectionState.Disconnected);
            Assert.Equal(HubConnectionState.Connected, c2.State);
            await EsperarHastaAsync(() => registro.ObtenerConnectionIds(id).Count == 1);
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Logout_todo_cierra_todas_las_conexiones_del_usuario()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token1) = await RegistrarYAutenticarAsync(cliente, correo);
            var token2 = await LoginAsync(cliente, correo);
            var registro = ResolverRegistro();

            await using var c1 = CrearConexion(token1);
            await using var c2 = CrearConexion(token2);
            await c1.StartAsync();
            await c2.StartAsync();
            await EsperarHastaAsync(() => registro.ObtenerConnectionIds(id).Count == 2);

            Assert.Equal(HttpStatusCode.NoContent,
                (await PostConTokenAsync(cliente, "/api/auth/logout-todo", token1)).StatusCode);

            await EsperarHastaAsync(() => c1.State == HubConnectionState.Disconnected
                && c2.State == HubConnectionState.Disconnected);
            await EsperarHastaAsync(() => !registro.TieneConexiones(id));
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Logout_todo_no_cierra_las_conexiones_de_otro_usuario()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (_, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (idB, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            var registro = ResolverRegistro();

            await using var cA = CrearConexion(tokenA);
            await using var cB = CrearConexion(tokenB);
            await cA.StartAsync();
            await cB.StartAsync();
            await EsperarHastaAsync(() => registro.TieneConexiones(idB));

            Assert.Equal(HttpStatusCode.NoContent,
                (await PostConTokenAsync(cliente, "/api/auth/logout-todo", tokenA)).StatusCode);

            await EsperarHastaAsync(() => cA.State == HubConnectionState.Disconnected);
            // Las conexiones del otro usuario no se tocan.
            Assert.Equal(HubConnectionState.Connected, cB.State);
        }
        finally
        {
            await LimpiarAsync(correos: [correoA, correoB]);
        }
    }

    [Fact]
    public async Task Cambiar_contrasena_cierra_las_conexiones_del_usuario()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (id, token) = await RegistrarYAutenticarAsync(cliente, correo);
            var registro = ResolverRegistro();

            await using var conexion = CrearConexion(token);
            await conexion.StartAsync();
            await EsperarHastaAsync(() => registro.TieneConexiones(id));

            var respuesta = await PostConTokenAsync(cliente, "/api/auth/cambiar-contrasena", token,
                new { contrasenaActual = "clave-#Segura1", contrasenaNueva = "clave-Nueva#2" });
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

            await EsperarHastaAsync(() => conexion.State == HubConnectionState.Disconnected);
            await EsperarHastaAsync(() => !registro.TieneConexiones(id));
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }
}