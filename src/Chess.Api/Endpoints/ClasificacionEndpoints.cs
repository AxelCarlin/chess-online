using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Clasificacion;

namespace Chess.Api.Endpoints;

public static class ClasificacionEndpoints
{
    public static IEndpointRouteBuilder MapClasificacionEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/clasificacion").RequireAuthorization();

        // Clasificación Elo de un usuario (solo lectura).
        // La escritura del rating NO se expone por API: la liquida el servidor al
        // finalizar la partida (Fase 16).
        grupo.MapGet("/usuario/{idUsuario:int}", async (
            int idUsuario,
            ObtenerClasificacionUsuario caso,
            CancellationToken ct) =>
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
        });

        return app;
    }
}
