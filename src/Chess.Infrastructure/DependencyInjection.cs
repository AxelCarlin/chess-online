using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Repositories;
using Chess.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Chess.Infrastructure;

/// <summary>
/// Composición de Infrastructure: registro de EF Core + Npgsql.
/// La cadena de conexión viene de la configuración (variables de entorno del
/// mismo .env de Docker Compose); nunca se escriben credenciales en el código.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddChessInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database-first: columnas "timestamp without time zone". Npgsql (desde
        // la v6) rechaza escribir DateTime con Kind=Utc en ese tipo; se conserva
        // el comportamiento previo (ignora Kind) para todo el host que componga
        // Infrastructure (API y tests) y así no acoplar el esquema a timestamptz.
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

        services.AddDbContext<ChessDbContext>(options =>
            options.UseNpgsql(BuildConnectionString(configuration)));

        // Repositorios orientados a los casos de uso. Scoped para compartir el
        // mismo DbContext y correr dentro de la misma transacción relacional.
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        // Sesiones de usuario (Ronda U): base de la revocación dirigida de tokens.
        services.AddScoped<ISesionUsuarioRepository, SesionUsuarioRepository>();
        services.AddScoped<IPartidaRepository, PartidaRepository>();
        services.AddScoped<IMovimientoRepository, MovimientoRepository>();
        services.AddScoped<IEmparejamientoRepository, EmparejamientoRepository>();
        // Catálogos de solo consulta (tipos, modalidades y configuraciones).
        services.AddScoped<ICatalogoRepository, CatalogoRepository>();
        services.AddScoped<ITransaccionBaseDatos, TransaccionBaseDatos>();
        services.AddScoped<IRelojPartidaRepository, RelojPartidaRepository>();

        // Fase 16/17: clasificación Elo, estadísticas, rankings e historial.
        services.AddScoped<IClasificacionRepository, ClasificacionRepository>();
        services.AddScoped<IEstadisticasRepository, EstadisticasRepository>();

        // Hashing real de contraseñas (PBKDF2) para registro/login.
        services.AddScoped<IContrasenaHasher, ContrasenaHasher>();

        return services;
    }

    private static string BuildConnectionString(IConfiguration configuration)
    {
        // Override opcional: ConnectionStrings__Chess / appsettings.
        var explicitCs = configuration.GetConnectionString("Chess");
        if (!string.IsNullOrWhiteSpace(explicitCs))
            return explicitCs;

        var password = configuration["POSTGRES_PASSWORD"]
            ?? throw new InvalidOperationException(
                "Falta POSTGRES_PASSWORD. Definirlo en .env o ConnectionStrings:Chess.");

        return new NpgsqlConnectionStringBuilder
        {
            Host = configuration["POSTGRES_HOST"] ?? "127.0.0.1",
            Port = int.TryParse(configuration["POSTGRES_PORT"], out var port) ? port : 5433,
            Database = configuration["POSTGRES_DB"] ?? "ajedrez_online",
            Username = configuration["POSTGRES_USER"] ?? "ajedrez",
            Password = password,
        }.ConnectionString;
    }
}
