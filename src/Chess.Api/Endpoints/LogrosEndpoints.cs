using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Estadisticas;

namespace Chess.Api.Endpoints;

public static class LogrosEndpoints
{
    public static IEndpointRouteBuilder MapLogrosEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/logros").RequireAuthorization();

        grupo.MapGet("", async (
            ObtenerLogrosUsuario caso,
            CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(ct);
            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.UsuarioNoAutenticado => Results.Unauthorized(),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            var items = resultado.Value!;
            return Results.Ok(items);
        });

        return app;
    }
}