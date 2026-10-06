using Chess.Api.Endpoints;
using Chess.Infrastructure;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Composición: EF Core + Npgsql registrados en Infrastructure.
builder.Services.AddChessInfrastructure(builder.Configuration);

var app = builder.Build();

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

app.Run();
