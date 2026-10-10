using Microsoft.AspNetCore.SignalR;
using Chess.Api.Hubs;
using Chess.Application.Abstractions;
using Chess.Application.CasosDeUso.Partidas;

namespace Chess.Api.Endpoints;

public static class PartidasEndpoints
{
    public static IEndpointRouteBuilder MapPartidasEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/api/partidas").RequireAuthorization();

        grupo.MapGet("/historial", async (
            int page,
            int pageSize,
            HistorialPartidas caso,
            CancellationToken ct) =>
        {
            var p = page <= 0 ? 1 : page;
            var ps = pageSize <= 0 ? 20 : pageSize;
            if (ps > 100) ps = 100;

            var resultado = await caso.EjecutarAsync(new HistorialPartidasQuery(p, ps), ct);
            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.UsuarioNoAutenticado => Results.Json(
                        new { error = resultado.Error!.Value.Message },
                        statusCode: StatusCodes.Status401Unauthorized),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            var pag = resultado.Value!;
            return Results.Ok(new
            {
                items = pag.Items.Select(i => new
                {
                    idPartida = i.IdPartida,
                    codigo = i.Codigo,
                    estado = i.Estado.ToString(),
                    resultado = i.Resultado?.ToString(),
                    fechaInicio = i.FechaInicio,
                    fechaFin = i.FechaFin,
                    colorDelUsuario = i.ColorDelUsuario.ToString(),
                }),
                total = pag.Total,
                page = pag.Page,
                pageSize = pag.PageSize,
                totalPaginas = pag.TotalPaginas,
            });
        });

        grupo.MapGet("/{id:int}", async (
            int id,
            ObtenerDetallePartida caso,
            CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(new ObtenerDetallePartidaCommand(id), ct);
            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.UsuarioNoAutenticado => Results.Json(
                        new { error = resultado.Error!.Value.Message },
                        statusCode: StatusCodes.Status401Unauthorized),
                    ErrorCode.PartidaNoEncontrada => Results.NotFound(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.UsuarioNoParticipante => Results.Json(
                        new { error = resultado.Error!.Value.Message },
                        statusCode: StatusCodes.Status403Forbidden),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            var d = resultado.Value!;
            return Results.Ok(new
            {
                idPartida = d.IdPartida,
                codigo = d.Codigo,
                estado = d.Estado.ToString(),
                resultado = d.Resultado?.ToString(),
                motivoFinalizacion = d.MotivoFinalizacion?.ToString(),
                fechaInicio = d.FechaInicio,
                fechaFin = d.FechaFin,
                colorDelUsuario = d.ColorDelUsuario.ToString(),
                cantidadMovimientos = d.CantidadMovimientos,
                tiempoInicial = d.TiempoInicial,
                incremento = d.Incremento,
                idModalidadTiempo = d.IdModalidadTiempo,
                fenInicial = d.FenInicial,
                fenFinal = d.FenFinal,
            });
        });

        grupo.MapGet("/{id:int}/replay", async (
            int id,
            ObtenerReplayPartida caso,
            CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(new ObtenerReplayPartidaCommand(id), ct);
            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.UsuarioNoAutenticado => Results.Json(
                        new { error = resultado.Error!.Value.Message },
                        statusCode: StatusCodes.Status401Unauthorized),
                    ErrorCode.PartidaNoEncontrada => Results.NotFound(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.UsuarioNoParticipante => Results.Json(
                        new { error = resultado.Error!.Value.Message },
                        statusCode: StatusCodes.Status403Forbidden),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            var r = resultado.Value!;
            return Results.Ok(new
            {
                idPartida = r.IdPartida,
                codigo = r.Codigo,
                estado = r.Estado.ToString(),
                resultado = r.Resultado?.ToString(),
                motivoFinalizacion = r.MotivoFinalizacion?.ToString(),
                fechaInicio = r.FechaInicio,
                fechaFin = r.FechaFin,
                colorDelUsuario = r.ColorDelUsuario.ToString(),
                cantidadMovimientos = r.CantidadMovimientos,
                fenInicial = r.FenInicial,
                fenFinal = r.FenFinal,
                movimientos = r.Movimientos.Select(m => new
                {
                    numero = m.Numero,
                    notacion = m.Notacion,
                    fen = m.Fen,
                    fechaMovimiento = m.FechaMovimiento,
                    idUsuario = m.IdUsuario,
                    color = m.Color.ToString(),
                    tipoMovimiento = m.TipoMovimiento.ToString(),
                    casillaOrigen = m.CasillaOrigen,
                    casillaDestino = m.CasillaDestino,
                    promocion = m.Promocion?.ToString(),
                }),
            });
        });

        grupo.MapPost("/{id:int}/force-end", async (
            int id,
            ForzarCierrePartida caso,
            IHubContext<ChessHub> hubContext,
            CancellationToken ct) =>
        {
            var resultado = await caso.EjecutarAsync(new ForzarCierrePartidaCommand(id), ct);

            if (resultado.IsFailure)
            {
                return resultado.Error!.Value.Code switch
                {
                    ErrorCode.PartidaNoEncontrada => Results.NotFound(new { error = resultado.Error!.Value.Message }),
                    ErrorCode.UsuarioNoAutenticado => Results.Json(
                        new { error = resultado.Error!.Value.Message }, statusCode: StatusCodes.Status401Unauthorized),
                    ErrorCode.UsuarioNoParticipante => Results.Json(
                        new { error = resultado.Error!.Value.Message }, statusCode: StatusCodes.Status403Forbidden),
                    _ => Results.BadRequest(new { error = resultado.Error!.Value.Message }),
                };
            }

            var evento = new ChessHub.PartidaFinalizadaEvento(
                id,
                "Finalizada",
                "Tablas",
                "Tablas",
                null,
                0,
                DateTime.UtcNow);

            await hubContext.Clients.Group(ChessHub.NombreGrupoPartida(id))
                .SendAsync("PartidaFinalizada", evento, ct)
                .ConfigureAwait(false);

            return Results.Ok(new { cerrada = true, idPartida = id });
        });

        return app;
    }
}
