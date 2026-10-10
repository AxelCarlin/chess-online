using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Emparejamiento;

/// <summary>
/// Estado actual del emparejamiento del usuario autenticado sin necesidad de
/// conocer un IdSolicitud: devuelve la solicitud más reciente (pendiente,
/// emparejada —con su partida— o cancelada). Si el usuario nunca solicitó,
/// se trata como inexistente.
/// </summary>
public sealed class ConsultarMiEmparejamiento
{
    private readonly IEmparejamientoRepository _emparejamiento;
    private readonly IPartidaRepository _partidas;
    private readonly ICurrentUser _usuarioActual;

    public ConsultarMiEmparejamiento(
        IEmparejamientoRepository emparejamiento,
        IPartidaRepository partidas,
        ICurrentUser usuarioActual)
    {
        _emparejamiento = emparejamiento;
        _partidas = partidas;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result<SolicitudEmparejamientoEstadoDto>> EjecutarAsync(CancellationToken ct = default)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure<SolicitudEmparejamientoEstadoDto>(new(
                ErrorCode.UsuarioNoAutenticado,
                "Debes iniciar sesión para consultar el estado."));
        }

        var solicitud = await _emparejamiento.BuscarUltimaSolicitudAsync(idUsuario.Value, ct).ConfigureAwait(false);
        if (solicitud is null)
        {
            return Result.Failure<SolicitudEmparejamientoEstadoDto>(new(
                ErrorCode.EmparejamientoNoEncontrado,
                "Actualmente no tienes una solicitud de emparejamiento."));
        }

        int? idPartida = null;
        if (solicitud.Estado == EstadoSolicitudEmparejamiento.Emparejada)
        {
            var emparejamiento = await _emparejamiento
                .BuscarEmparejamientoPorSolicitudAsync(solicitud.Id, ct).ConfigureAwait(false);
            idPartida = emparejamiento?.IdPartida;

            if (idPartida.HasValue)
            {
                var partida = await _partidas.ObtenerPorIdAsync(idPartida.Value, ct).ConfigureAwait(false);
                if (partida != null && partida.Estado == EstadoPartida.Finalizada)
                {
                    // La partida correspondiente a este emparejamiento ya finalizó,
                    // por lo que no hay solicitud activa.
                    return Result.Failure<SolicitudEmparejamientoEstadoDto>(new(
                        ErrorCode.EmparejamientoNoEncontrado,
                        "Actualmente no tienes una solicitud de emparejamiento activa."));
                }
            }
        }

        return Result.Success(new SolicitudEmparejamientoEstadoDto(
            solicitud.Id,
            solicitud.Estado,
            solicitud.FechaSolicitud,
            solicitud.FechaAtencion,
            idPartida));
    }
}