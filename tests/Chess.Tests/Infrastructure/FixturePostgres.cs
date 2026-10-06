using Chess.Infrastructure;
using Chess.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Infrastructure;

/// <summary>
/// Colección que serializa los tests de integración contra PostgreSQL real
/// (comparten la misma base y dependen del fixture).
/// </summary>
[CollectionDefinition("Postgres")]
public sealed class ColeccionPostgres : ICollectionFixture<FixturePostgres>;

/// <summary>
/// Fixture compartida de los tests de integración: compone la capa real de
/// Infrastructure (DbContext Npgsql + repositorios + hasher + transacciones)
/// con la cadena de conexión de desarrollo Docker Compose, y verifica la
/// conectividad al arrancar con un mensaje claro si la base no está arriba.
/// Cada test crea sus propios usuarios/partidas con datos únicos y los limpia.
/// </summary>
public sealed class FixturePostgres : IDisposable
{
    /// <summary>Sobreescribible con el entorno AJEDREZ_TEST_CONNECTION.</summary>
    public static string CadenaConexion =>
        Environment.GetEnvironmentVariable("AJEDREZ_TEST_CONNECTION")
        ?? "Host=127.0.0.1;Port=5433;Database=ajedrez_online;Username=ajedrez;Password=dev-ajedrez-local-2026";

    private readonly ServiceProvider _proveedor;

    public FixturePostgres()
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Chess"] = CadenaConexion,
            })
            .Build();

        var servicios = new ServiceCollection();
        servicios.AddChessInfrastructure(configuracion);
        _proveedor = servicios.BuildServiceProvider();

        VerificarConectividad();
    }

    /// <summary>Crea un alcance con DbContext/repositorios frescos (scoped).</summary>
    public IServiceScope CrearScope() => _proveedor.CreateScope();

    public void Dispose() => _proveedor.Dispose();

    private void VerificarConectividad()
    {
        using var scope = _proveedor.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        try
        {
            if (db.Casillas.Count() != 64)
            {
                throw new InvalidOperationException(
                    "La base de integración no tiene las 64 casillas sembradas (falta ejecutar database/seed/seed.sql).");
            }
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "La base PostgreSQL de integración no está disponible. " +
                "Arranca el contenedor con `docker compose up -d` y verifica las credenciales " +
                $"(conexión usada: {CadenaConexion}).", ex);
        }
    }
}