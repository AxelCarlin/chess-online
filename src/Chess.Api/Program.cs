using System.Text;
using Chess.Api.Auth;
using Chess.Api.Endpoints;
using Chess.Api.Hubs;
using Chess.Api.Realtime;
using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.CasosDeUso.Estadisticas;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.CasosDeUso.Usuarios;
using Chess.Infrastructure;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Composición: EF Core + Npgsql registrados en Infrastructure.
builder.Services.AddChessInfrastructure(builder.Configuration);

// ---------- Autenticación JWT (Fase 9) ----------
// El secreto vive en la configuración de ASP.NET Core, nunca en el código:
// desarrollo en appsettings.Development.json; producción debe proveerlo por
// variable de entorno (Jwt__Secret) o Secret Manager.
var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Secret) || jwt.Secret.Length < JwtOptions.LongitudMinimaSecreto)
{
    throw new InvalidOperationException(
        $"JWT no configurado: define 'Jwt:Secret' con al menos " +
        $"{JwtOptions.LongitudMinimaSecreto} caracteres, 'Jwt:Issuer' y 'Jwt:Audience'. " +
        "Desarrollo: appsettings.Development.json. Producción: variable de entorno o Secret Manager.");
}
if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience))
{
    throw new InvalidOperationException("JWT no configurado: define 'Jwt:Issuer' y 'Jwt:Audience'.");
}

builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<JwtService>();
builder.Services.AddScoped<RegistrarUsuario>();
builder.Services.AddScoped<IniciarSesion>();
// Ronda U: persiste la sesión (jti) emitida en el login para poder revocarla.
builder.Services.AddScoped<RegistrarSesion>();
builder.Services.AddScoped<CerrarSesion>();
builder.Services.AddScoped<CerrarTodasLasSesiones>();
builder.Services.AddScoped<CambiarContrasena>();

// ---------- Matchmaking persistente (Fase 10) ----------
// Casos de uso del flujo: solicitar (insert + cruce), cancelar y consultar.
builder.Services.AddScoped<CrearPartida>();
builder.Services.AddScoped<EmparejarSolicitudes>();
builder.Services.AddScoped<SolicitarEmparejamiento>();
builder.Services.AddScoped<CancelarSolicitudEmparejamiento>();
builder.Services.AddScoped<ConsultarEstadoEmparejamiento>();
builder.Services.AddScoped<ConsultarMiEmparejamiento>();
// Catálogos para construir la solicitud sin cablear Ids en el cliente.
builder.Services.AddScoped<ConsultarCatalogosMatchmaking>();

// Casos de uso de partida en tiempo real (Fase 12) usados por el Hub.
builder.Services.AddScoped<RealizarMovimiento>();
builder.Services.AddScoped<ObtenerEstadoPartida>();
builder.Services.AddScoped<FinalizarPartidaPorTiempo>();

// ---------- Desconexión / reconexión (Fase 14) ----------
// Opciones tipadas de partida (sección "Partida"): el período de gracia se
// configura con Partida:GraciaDesconexionSegundos (default 180 en código).
builder.Services.Configure<PartidaOptions>(builder.Configuration.GetSection(PartidaOptions.Seccion));
// Estado en memoria de las desconexiones pendientes: singleton, comparte el
// mismo período de gracia con el hub y es la única fuente que consume el watchdog.
builder.Services.AddSingleton<IGestorDesconexionesPartida, GestorDesconexionesPartida>();
// Casos de uso de finalización: scoped (comparten DbContext/repositorios y
// corren dentro de la misma transacción relacional).
builder.Services.AddScoped<AbandonarPartida>();
builder.Services.AddScoped<FinalizarPartidaPorDesconexion>();
builder.Services.AddScoped<ForzarCierrePartida>();
// Casos de uso de historial/replay (Fase 15)
builder.Services.AddScoped<HistorialPartidas>();
builder.Services.AddScoped<ObtenerDetallePartida>();
builder.Services.AddScoped<ObtenerReplayPartida>();

// Detección de finalización por tiempo sin mensaje del cliente (Fase 13).
builder.Services.AddHostedService<Chess.Api.Realtime.TimeoutPartidaWatchdog>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Conserva los nombres cortos de claims (sub/email/name) para lectura
        // directa desde la identidad autenticada (HttpContextCurrentUser).
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret!)),
        };

        // SignalR (Fase 11): una conexión WebSocket desde el navegador no puede
        // enviar cabeceras en el handshake, así que la convención estándar de
        // ASP.NET Core es pasar el access token en el query string
        // "access_token", únicamente para las rutas del hub. Es el mecanismo
        // documentado oficialmente (no un esquema propio); el descriptor de
        // autenticación y la validación del JWT son los mismos que en HTTP.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = contexto =>
            {
                if (contexto.HttpContext.Request.Path.StartsWithSegments(ChessHub.Ruta))
                {
                    var token = contexto.Request.Query["access_token"].FirstOrDefault();
                    if (!string.IsNullOrEmpty(token))
                    {
                        contexto.Token = token;
                    }
                }

                return Task.CompletedTask;
            },

            // Ronda T: revalida el estado de la cuenta en cada petición
            // autenticada. Un usuario borrado o inactivo deja de valer aunque su
            // token siga vigente (el JWT es autocontenido): 401 inmediato.
            // Cubre también el handshake de SignalR, que usa el mismo esquema.
            //
            // Ronda U: además del estado de la cuenta, la sesión (claim jti) debe
            // seguir registrada y vigente. Es lo que hace efectiva la revocación
            // dirigida (logout, cierre de todas las sesiones, cambio de
            // contraseña) sin esperar a la expiración del JWT.
            OnTokenValidated = async contexto =>
            {
                var idUsuario = contexto.Principal?.ObtenerIdUsuario();
                if (idUsuario is null)
                {
                    contexto.Fail("El token no identifica a un usuario.");
                    return;
                }

                var servicios = contexto.HttpContext.RequestServices;
                var ct = contexto.HttpContext.RequestAborted;

                var usuarios = servicios.GetRequiredService<IUsuarioRepository>();
                if (!await usuarios.EstaActivoAsync(idUsuario.Value, ct))
                {
                    contexto.Fail("La cuenta no está activa.");
                    return;
                }

                var jti = contexto.Principal?.ObtenerJti();
                var sesiones = servicios.GetRequiredService<ISesionUsuarioRepository>();
                if (string.IsNullOrEmpty(jti) || !await sesiones.SesionActivaAsync(jti, idUsuario.Value, ct))
                {
                    contexto.Fail("La sesión no está activa.");
                }
            },
        };
    });
builder.Services.AddAuthorization();

// ---------- CORS (Fase 11) ----------
// Configuración temporal: orígenes explícitos desde la sección "Cors" (por
// defecto el servidor de desarrollo de Vite). Nunca se usa AllowAnyOrigin /
// AllowAnyHeader / AllowAnyMethod.
var cors = builder.Configuration.GetSection(CorsOptions.Seccion).Get<CorsOptions>() ?? new CorsOptions();
builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy(CorsOptions.NombrePolitica, politica =>
    {
        if (cors.OriginsPermitidos.Length == 0)
        {
            // Sin orígenes configurados: CORS denegado por defecto.
            return;
        }

        politica
            .WithOrigins(cors.OriginsPermitidos)
            .WithMethods("GET", "POST")
            .WithHeaders("Authorization", "Content-Type")
            .AllowCredentials();
    });
});

// ---------- SignalR e identidad en tiempo real (Fase 11) ----------
builder.Services.AddSignalR();
// Conexiones activas: estado del proceso en memoria, nunca persistido.
builder.Services.AddSingleton<IRegistroConexionesActivas, RegistroConexionesActivas>();
// Ronda U: cierre forzado de conexiones SignalR vivas al revocar una sesión.
builder.Services.AddSingleton<IAbortadorConexiones, AbortadorConexiones>();
builder.Services.AddSingleton<IServicioRevocacionSesion, ServicioRevocacionSesion>();
// Validación mínima para asociar una conexión a un grupo de partida.
builder.Services.AddScoped<IParticipacionEnPartida, ParticipacionEnPartida>();

// Identidad del usuario autenticado: se deriva del JWT, nunca del body/query.
builder.Services.AddHttpContextAccessor();

// ---------- Fase 16: clasificación Elo (solo composición en Fase 0) ----------
// El repositorio se registra en Infrastructure; aquí van los casos de uso.
builder.Services.AddScoped<ActualizarClasificacionPartida>();
builder.Services.AddScoped<ObtenerClasificacionUsuario>();
builder.Services.AddScoped<LiquidarPartidaFin>();

// ---------- Fase 17: estadísticas, rankings e historial ----------
builder.Services.AddScoped<ActualizarEstadisticasPartida>();
builder.Services.AddScoped<ObtenerEstadisticasUsuario>();
builder.Services.AddScoped<ObtenerRankingCategoria>();

// ---------- Fase 18: logros y rachas ----------
builder.Services.AddScoped<DesbloquearLogro>();
builder.Services.AddScoped<ActualizarRachasYLogrosPartida>();
builder.Services.AddScoped<ObtenerLogrosUsuario>();

builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

var app = builder.Build();

app.UseCors(CorsOptions.NombrePolitica);
app.UseAuthentication();
app.UseAuthorization();

// Endpoint técnico de infraestructura (no es funcional de negocio):
// comprueba ASP.NET Core -> EF Core -> Npgsql -> PostgreSQL con una consulta real.
app.MapGet("/health", async (ChessDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT count(*) FROM information_schema.tables " +
            "WHERE table_schema = 'public' AND table_type = 'BASE TABLE'";
        var publicTables = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));

        // Lectura real mediante EF Core contra PostgreSQL (catálogos sembrados en Fase 5).
        var usuarios = await db.Usuarios.CountAsync(cancellationToken);
        var partidas = await db.Partidas.CountAsync(cancellationToken);
        var movimientos = await db.Movimientos.CountAsync(cancellationToken);
        var casillas = await db.Casillas.CountAsync(cancellationToken);
        var tipoPiezas = await db.TiposPieza.CountAsync(cancellationToken);
        var coloresPieza = await db.ColoresPieza.CountAsync(cancellationToken);

        return Results.Ok(new
        {
            status = "healthy",
            database = "reachable",
            publicTables,
            efRead = new { usuarios, partidas, movimientos, casillas, tipoPiezas, coloresPieza },
        });
    }
    catch (Exception ex)
    {
        // Solo infraestructura de desarrollo: el detalle facilita el diagnóstico.
        return Results.Json(
            new { status = "unhealthy", database = "unreachable", detail = ex.Message },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapModelHealth();
app.MapAuthEndpoints();
app.MapMatchmakingEndpoints();
app.MapPartidasEndpoints();
app.MapClasificacionEndpoints();
app.MapEstadisticasEndpoints();
app.MapLogrosEndpoints();

// Endpoint de SignalR (Fase 11): /hubs/chess, protegido por el JWT del handshake.
app.MapHub<ChessHub>(ChessHub.Ruta);

app.Run();

// Exposición del punto de entrada para los tests de integración (WebApplicationFactory).
public partial class Program;