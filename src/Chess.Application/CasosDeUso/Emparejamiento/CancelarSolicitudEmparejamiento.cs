using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;

namespace Chess.Application.CasosDeUso.Emparejamiento;

public sealed record CancelarSolicitudEmparejamientoCommand(int IdSolicitud, int IdUsuario);

/// <summary>
/// Cancela una solicitud pendiente. Una solicitud ajena se trata como
/// inexistente (no se expone el recurso de otro usuario).
/// </summary>
public sealed class CancelarSolicitudEmparejamiento
{
    private readonly IEmparejamientoRepository _emparejamiento;

    public CancelarSolicitudEmparejamiento(IEmparejamientoRepository emparejamiento)
    {
        _emparejamiento = emparejamiento;
    }

    public async Task<Result> EjecutarAsync(
        CancelarSolicitudEmparejamientoCommand cmd,
        CancellationToken ct = default)
    {
        var solicitud = await _emparejamiento.ObtenerSolicitudAsync(cmd.IdSolicitud, ct).ConfigureAwait(false);
        if (solicitud is null || solicitud.IdUsuario != cmd.IdUsuario)
        {
            return Result.Failure(new(
                ErrorCode.EmparejamientoNoEncontrado,
                "La solicitud de emparejamiento no existe."));
        }

        if (solicitud.Estado != EstadoSolicitudEmparejamiento.Pendiente)
        {
            return Result.Failure(new(
                ErrorCode.SolicitudYaAtendida,
                "La solicitud ya fue atendida y no puede cancelarse."));
        }

        await _emparejamiento.ActualizarSolicitudAsync(solicitud with
        {
            Estado = EstadoSolicitudEmparejamiento.Cancelada,
            FechaAtencion = DateTime.UtcNow,
        }, ct).ConfigureAwait(false);

        return Result.Success();
    }
}