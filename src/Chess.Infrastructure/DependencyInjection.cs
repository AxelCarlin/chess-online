using Chess.Infrastructure.Persistence;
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
        services.AddDbContext<ChessDbContext>(options =>
            options.UseNpgsql(BuildConnectionString(configuration)));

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
