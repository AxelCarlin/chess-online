using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Emparejamiento;

public sealed record ConsultarEstadoEmparejamientoCommand(int IdSolicitud);

/// <summary>
/// Estado de una solicitud propia: cuando fue emparejada, incluye el IdPartida
/// de la partida que se creó. La propiedad se deriva de <see cref="ICurrentUser"/>;
/// una solicitud ajena se trata como inexistente.
/// </summary>
public sealed class ConsultarEstadoEmparejamiento
{
    private readonly IEmparejamientoRepository _emparejamiento;
    private readonly ICurrentUser _usuarioActual;

    public ConsultarEstadoEmparejamiento(IEmparejamientoRepository emparejamiento, ICurrentUser usuarioActual)
    {
        _emparejamiento = emparejamiento;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result<SolicitudEmparejamientoEstadoDto>> EjecutarAsync(
        ConsultarEstadoEmparejamientoCommand cmd,
        CancellationToken ct = default)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure<SolicitudEmparejamientoEstadoDto>(new(
                ErrorCode.UsuarioNoAutenticado,
                "Debes iniciar sesión para consultar el estado."));
        }

        var solicitud = await _emparejamiento.ObtenerSolicitudAsync(cmd.IdSolicitud, ct).ConfigureAwait(false);
        if (solicitud is null || solicitud.IdUsuario != idUsuario.Value)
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