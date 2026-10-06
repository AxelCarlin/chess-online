using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Emparejamiento;

public sealed record ConsultarEstadoEmparejamientoCommand(int IdSolicitud, int IdUsuario);

/// <summary>
/// Estado de una solicitud propia. Cuando fue emparejada, incluye el IdPartida
/// de la partida que se creó (para que el cliente pueda entrar a jugar).
/// </summary>
public sealed class ConsultarEstadoEmparejamiento
{
    private readonly IEmparejamientoRepository _emparejamiento;

    public ConsultarEstadoEmparejamiento(IEmparejamientoRepository emparejamiento)
    {
        _emparejamiento = emparejamiento;
    }

    public async Task<Result<SolicitudEmparejamientoEstadoDto>> EjecutarAsync(
        ConsultarEstadoEmparejamientoCommand cmd,
        CancellationToken ct = default)
    {
        var solicitud = await _emparejamiento.ObtenerSolicitudAsync(cmd.IdSolicitud, ct).ConfigureAwait(false);
        if (solicitud is null || solicitud.IdUsuario != cmd.IdUsuario)
        {
            return Result.Failure<SolicitudEmparejamientoEstadoDto>(new(
                ErrorCode.EmparejamientoNoEncontrado,
                "La solicitud de emparejamiento no existe."));
        }

        int? idPartida = null;
        if (solicitud.Estado == EstadoSolicitudEmparejamiento.Emparejada)
        {
            var emparejamiento = await _emparejamiento
                .BuscarEmparejamientoPorSolicitudAsync(solicitud.Id, ct).ConfigureAwait(false);
            idPartida = emparejamiento?.IdPartida;
        }

        return Result.Success(new SolicitudEmparejamientoEstadoDto(
            solicitud.Id,
            solicitud.Estado,
            solicitud.FechaSolicitud,
            solicitud.FechaAtencion,
            idPartida));
    }
}