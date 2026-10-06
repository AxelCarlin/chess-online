using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;

namespace Chess.Application.CasosDeUso.Emparejamiento;

public sealed record CancelarSolicitudEmparejamientoCommand(int IdSolicitud);

/// <summary>
/// Cancela la solicitud pendiente del usuario autenticado. La propiedad se
/// deriva de <see cref="ICurrentUser"/>: una solicitud ajena se trata como
/// inexistente (no se expone el recurso de otro usuario) y una solicitud ya
/// emparejada/cancelada no puede cancelarse.
/// </summary>
public sealed class CancelarSolicitudEmparejamiento
{
    private readonly IEmparejamientoRepository _emparejamiento;
    private readonly ICurrentUser _usuarioActual;

    public CancelarSolicitudEmparejamiento(IEmparejamientoRepository emparejamiento, ICurrentUser usuarioActual)
    {
        _emparejamiento = emparejamiento;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result> EjecutarAsync(
        CancelarSolicitudEmparejamientoCommand cmd,
        CancellationToken ct = default)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure(new(
                ErrorCode.UsuarioNoAutenticado,
                "Debes iniciar sesión para cancelar la solicitud."));
        }

        var solicitud = await _emparejamiento.ObtenerSolicitudAsync(cmd.IdSolicitud, ct).ConfigureAwait(false);
        if (solicitud is null || solicitud.IdUsuario != idUsuario.Value)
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