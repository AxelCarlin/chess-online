using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record ObtenerEstadoPartidaCommand(int IdPartida, int IdUsuario);

/// <summary>
/// Estado actual de una partida para uno de sus participantes. La posición se
/// reconstruye desde la persistencia (FEN del último movimiento) con el motor;
/// el reloj se calcula con la misma ancla que mantiene los ficheros del
/// <c>RelojPartida</c> (ver <see cref="EstadoReloj"/>). Si la partida no
/// terminó y el reloj del bando activo ya estaba agotado al momento de la
/// consulta, se reporta en el estado (no se finaliza aquí: la finalización se
/// ejecuta por vía de <c>RealizarMovimiento</c> o el watchdog).
/// </summary>
public sealed class ObtenerEstadoPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;
    private readonly IRelojPartidaRepository? _relojes;

    public ObtenerEstadoPartida(
        IPartidaRepository partidas,
        IMovimientoRepository movimientos,
        IRelojPartidaRepository? relojes = null)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _relojes = relojes;
    }

    public async Task<Result<PartidaEstadoDto>> EjecutarAsync(
        ObtenerEstadoPartidaCommand cmd,
        CancellationToken ct = default)
    {
        var partida = await _partidas.ObtenerPorIdAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, cmd.IdUsuario, ct).ConfigureAwait(false);
        if (participante is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.UsuarioNoParticipante,
                "El usuario no participa en esta partida."));
        }

        var tablero = await EstadoTablero.CargarAsync(_movimientos, partida.Id, ct).ConfigureAwait(false);

        EstadoRelojDto? reloj = null;
        if (_relojes is not null)
        {
            var relojRow = await _relojes.ObtenerPorIdPartidaAsync(partida.Id, ct).ConfigureAwait(false);
            if (relojRow is not null)
            {
                var ultimo = await _relojes.ObtenerUltimoEventoAsync(relojRow.IdRelojPartida, ct).ConfigureAwait(false);
                reloj = EstadoReloj.Calcular(
                    relojRow,
                    ultimo,
                    partida.Estado,
                    tablero.Position.ToMove,
                    DateTime.UtcNow,
                    partida.FechaInicio);
            }
        }

        return Result.Success(PartidaEstadoDto.DesdeTablero(
            tablero,
            partida.Id,
            partida.Codigo,
            partida.Estado,
            partida.Resultado,
            partida.MotivoFinalizacion,
            participante.Color) with
        {
            Reloj = reloj,
        });
    }
}
