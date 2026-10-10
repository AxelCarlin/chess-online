using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.CasosDeUso.Clasificacion;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record ForzarCierrePartidaCommand(int IdPartida);

/// <summary>
/// Forzar el cierre de una partida bloqueada o atascada: marca la partida como
/// Finalizada con resultado Tablas y motivo Acuerdo. Solo puede ejecutarlo uno
/// de los participantes autenticados. Si la partida ya finalizó, es idempotente
/// (devuelve Success sin modificar nada).
/// </summary>
public sealed class ForzarCierrePartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IEmparejamientoRepository? _emparejamiento;
    private readonly ICurrentUser _usuarioActual;
    private readonly ITransaccionBaseDatos? _transacciones;
    private readonly LiquidarPartidaFin? _liquidacion;

    public ForzarCierrePartida(
        IPartidaRepository partidas,
        ICurrentUser usuarioActual,
        IEmparejamientoRepository? emparejamiento = null,
        ITransaccionBaseDatos? transacciones = null,
        LiquidarPartidaFin? liquidacion = null)
    {
        _partidas = partidas;
        _usuarioActual = usuarioActual;
        _emparejamiento = emparejamiento;
        _transacciones = transacciones;
        _liquidacion = liquidacion;
    }

    public async Task<Result> EjecutarAsync(ForzarCierrePartidaCommand cmd, CancellationToken ct = default)
    {
        Task<Result> Operacion() => EjecutarInternoAsync(cmd, ct);

        return _transacciones is not null
            ? await _transacciones.EjecutarEnTransaccionAsync(Operacion, ct).ConfigureAwait(false)
            : await Operacion().ConfigureAwait(false);
    }

    private async Task<Result> EjecutarInternoAsync(ForzarCierrePartidaCommand cmd, CancellationToken ct)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure(new(
                ErrorCode.UsuarioNoAutenticado,
                "Debes iniciar sesión para forzar el cierre."));
        }

        var partida = await _partidas.ObtenerPorIdConBloqueoAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        // Si ya está terminada, se considera éxito idempotente: la pantalla
        // puede refrescar el estado sin recibir un error.
        if (partida.Estado == EstadoPartida.Finalizada)
        {
            return Result.Success();
        }

        var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, idUsuario.Value, ct).ConfigureAwait(false);
        var esSolicitante = false;
        if (participante is null && _emparejamiento is not null)
        {
            var ultimaSolicitud = await _emparejamiento.BuscarUltimaSolicitudAsync(idUsuario.Value, ct).ConfigureAwait(false);
            if (ultimaSolicitud is not null && ultimaSolicitud.Estado == EstadoSolicitudEmparejamiento.Emparejada)
            {
                var emp = await _emparejamiento.BuscarEmparejamientoPorSolicitudAsync(ultimaSolicitud.Id, ct).ConfigureAwait(false);
                if (emp?.IdPartida == partida.Id)
                {
                    esSolicitante = true;
                }
            }
        }

        if (participante is null && !esSolicitante)
        {
            return Result.Failure(new(
                ErrorCode.UsuarioNoParticipante,
                "Solo un participante u originador de la partida puede forzar el cierre."));
        }

        await _partidas.ActualizarAsync(partida with
        {
            Estado = EstadoPartida.Finalizada,
            Resultado = ResultadoPartida.Tablas,
            MotivoFinalizacion = MotivoFinalizacionPartida.Tablas,
            FechaFin = DateTime.UtcNow,
        }, ct).ConfigureAwait(false);

        await _partidas.AgregarEventoPartidaAsync(new EventoPartidaDatos(
            partida.Id,
            idUsuario.Value,
            TipoEventoPartida.PartidaFinalizada,
            $"Cierre forzado solicitado por el participante {idUsuario.Value}",
            DateTime.UtcNow), ct).ConfigureAwait(false);

        await LiquidarPartidaFin
            .LiquidarObligatorioAsync(_liquidacion, partida.Id, ct)
            .ConfigureAwait(false);

        return Result.Success();
    }
}
