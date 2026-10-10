using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Emparejamiento;
using Chess.Application.Contracts;

namespace Chess.Api.Endpoints;

/// <summary>
/// Endpoints del matchmaking persistente (Fase 10). Son delgados: delegan en los
/// casos de uso de Application y no contienen reglas de cruce, catálogos ni
/// acceso a persistencia. Todos requieren autenticación (JWT).
/// </summary>
public static class MatchmakingEndpoints
{
    public sealed record SolicitarPeticion(
        int IdTipoPartida,
        int IdModalidadPartida,
        int IdConfiguracionPartida);

    public sealed record CancelarPeticion(int IdSolicitud);

    public static IEndpointRouteBuilder MapMatchmakingEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/matchmaking").RequireAuthorization();

        // La identidad se deriva del token (ICurrentUser); cualquier IdUsuario que
        // envíe el cliente en el cuerpo se ignora a propósito.
        grupo.MapPost("/request", async (SolicitarPeticion peticion, SolicitarEmparejamiento caso, CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(
                new SolicitarEmparejamientoCommand(
                    peticion.IdTipoPartida,
                    peticion.IdModalidadPartida,
                    peticion.IdConfiguracionPartida), ct);

            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.SolicitudDuplicada => Results.Conflict(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.ParametrosPartidaInvalidos => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.UsuarioNoAutenticado => Results.Json(
                        new { error = resultado.Error!.Value.Message }, statusCode: StatusCodes.Status401Unauthorized),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            var dto = resultado.Value!;
            return Results.Json(
                new { solicitud = EstadoASerializar(dto.Solicitud), emparejamiento = EmparejamientoASerializar(dto.Emparejamiento) },
                statusCode: StatusCodes.Status201Created);
        });

        grupo.MapPost("/cancel", async (CancelarPeticion peticion, CancelarSolicitudEmparejamiento caso, CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(new CancelarSolicitudEmparejamientoCommand(peticion.IdSolicitud), ct);

            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.EmparejamientoNoEncontrado => Results.NotFound(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.SolicitudYaAtendida => Results.Conflict(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.UsuarioNoAutenticado => Results.Json(
                        new { error = resultado.Error!.Value.Message }, statusCode: StatusCodes.Status401Unauthorized),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            return Results.Ok(new { cancelada = true, idSolicitud = peticion.IdSolicitud });
        });

        // Solamente expone la solicitud del usuario autenticado; no acepta
        // identificar la petición por un IdUsuario ajeno.
        grupo.MapGet("/status", async (ConsultarMiEmparejamiento caso, CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(ct);

            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.EmparejamientoNoEncontrado => Results.NotFound(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.UsuarioNoAutenticado => Results.Json(
                        new { error = resultado.Error!.Value.Message }, statusCode: StatusCodes.Status401Unauthorized),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            return Results.Ok(new { solicitud = EstadoASerializar(resultado.Value!) });
        });

        // Catálogos para construir la solicitud (tipos, modalidades y
        // configuraciones) sin cablear Ids en el cliente. Solo consulta y no
        // depende de la identidad, pero vive en el grupo autenticado.
        grupo.MapGet("/catalogos", async (ConsultarCatalogosMatchmaking caso, CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(ct);
            return Results.Ok(resultado.Value);
        });

        return app;
    }

    private static object EstadoASerializar(SolicitudEmparejamientoEstadoDto solicitud) => new
    {
        idSolicitud = solicitud.IdSolicitud,
        estado = solicitud.Estado.ToString(),
        fechaSolicitud = solicitud.FechaSolicitud,
        fechaAtencion = solicitud.FechaAtencion,
        idPartida = solicitud.IdPartida,
    };

    private static object? EmparejamientoASerializar(EmparejamientoEncontradoDto? emparejamiento) =>
        emparejamiento is null
            ? null
            : new
            {
                idPartida = emparejamiento.IdPartida,
                idOponente = emparejamiento.IdOponente,
                color = emparejamiento.ColorDelUsuario.ToString(),
            };
}