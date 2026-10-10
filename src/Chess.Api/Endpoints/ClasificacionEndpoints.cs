using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;

namespace Chess.Api.Endpoints;

public static class ClasificacionEndpoints
{
    public static IEndpointRouteBuilder MapClasificacionEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clasificacion").RequireAuthorization();

        // Clasificación Elo del usuario autenticado (Fase 16, T16.6).
        grupo.MapGet("/mia", async (
            ICurrentUser usuario,
            ObtenerClasificacionUsuario caso,
            CancellationToken ct) =>
        {
            if (usuario.IdUsuario is not int idUsuario)
            {
                return Results.Unauthorized();
            }

            return await ResponderAsync(caso, idUsuario, ct);
        });

        // Clasificación Elo de cualquier usuario (lectura pública autenticada).
        grupo.MapGet("/usuario/{idUsuario:int}", async (
            int idUsuario,
            ObtenerClasificacionUsuario caso,
            CancellationToken ct) => await ResponderAsync(caso, idUsuario, ct));

        return app;
    }

    private static async Task<IResult> ResponderAsync(
        ObtenerClasificacionUsuario caso,
        int idUsuario,
        CancellationToken ct)
    {
        var resultado = await caso.EjecutarAsync(idUsuario, ct);
        if (resultado.IsFailure)
        {
            return resultado.Error!.Value.Code switch
            {
                ErrorCode.ClasificacionNoEncontrada => Results.NotFound(
                    new { error = resultado.Error!.Value.Message }),
                _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
            };
        }

        var c = resultado.Value!;
        return Results.Ok(new
        {
            idUsuario = c.IdUsuario,
            puntuacion = c.Puntuacion,
            fechaCreacion = c.FechaCreacion,
            fechaModificacion = c.FechaModificacion,
            estatus = c.Estatus,
        });
    }
}
