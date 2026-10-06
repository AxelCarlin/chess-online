using System.Text;
using Chess.Api.Auth;
using Chess.Api.Endpoints;
using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Emparejamiento;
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

// ---------- Matchmaking persistente (Fase 10) ----------
// Casos de uso del flujo: solicitar (insert + cruce), cancelar y consultar.
builder.Services.AddScoped<CrearPartida>();
builder.Services.AddScoped<EmparejarSolicitudes>();
builder.Services.AddScoped<SolicitarEmparejamiento>();
builder.Services.AddScoped<CancelarSolicitudEmparejamiento>();
builder.Services.AddScoped<ConsultarEstadoEmparejamiento>();
builder.Services.AddScoped<ConsultarMiEmparejamiento>();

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
    });
builder.Services.AddAuthorization();

// Identidad del usuario autenticado: se deriva del JWT, nunca del body/query.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

var app = builder.Build();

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

app.Run();

// Exposición del punto de entrada para los tests de integración (WebApplicationFactory).
public partial class Program;