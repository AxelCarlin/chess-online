using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Estadisticas;

namespace Chess.Api.Endpoints;

public static class EstadisticasEndpoints
{
    public static IEndpointRouteBuilder MapEstadisticasEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/estadisticas").RequireAuthorization();

        // Estadísticas del usuario autenticado (decisión D2: solo lectura propia;
        // la identidad sale del token, nunca de la ruta).
        grupo.MapGet("/mias", async (
            ObtenerEstadisticasUsuario caso,
            CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(ct);
            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.UsuarioNoAutenticado => Results.Unauthorized(),
                    ErrorCode.EstadisticasNoEncontradas => Results.NotFound(
                        new { error = resultado.Error!.Value.Message }),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            var e = resultado.Value!;
            return Results.Ok(new
            {
                idUsuario = e.IdUsuario,
                totalPartidas = e.TotalPartidas,
                partidasGanadas = e.PartidasGanadas,
                partidasEmpatadas = e.PartidasEmpatadas,
                partidasPerdidas = e.PartidasPerdidas,
                puntuacionTotal = e.PuntuacionTotal,
                ultimaPartida = e.UltimaPartida,
                mejorRachaActual = e.MejorRachaActual,
                mejorRachaHistorial = e.MejorRachaHistorial,
                logros = e.Logros,
            });
        });

        // Ranking paginado por categoría/modalidad (lectura autenticada pública).
        grupo.MapGet("/ranking/{tipo}", async (
            string tipo,
            ObtenerRankingCategoria caso,
            CancellationToken ct,
            int page = 1,
            int pageSize = 20) =>
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 100) pageSize = 100;

            var resultado = await caso.EjecutarAsync(tipo, page, pageSize, ct);
            if (resultado.IsFailure)
            {
                return Results.BadRequest(new { error = resultado.Error!.Value.Message });
            }

            var (items, total) = resultado.Value!;
            return Results.Ok(new
            {
                items = items.Select(i => new
                {
                    posicion = i.Posicion,
                    idUsuario = i.IdUsuario,
                    puntuacion = i.Puntuacion,
                    nombreUsuario = i.NombreUsuario,
                }),
                total,
                page,
                pageSize,
                totalPaginas = (int)Math.Ceiling((double)total / pageSize),
            });
        });

        return app;
    }
}