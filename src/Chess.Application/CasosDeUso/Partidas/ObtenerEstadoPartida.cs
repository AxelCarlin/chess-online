using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record ObtenerEstadoPartidaCommand(int IdPartida, int IdUsuario);

/// <summary>
/// Estado actual de una partida para uno de sus participantes. La posición se
/// reconstruye desde la persistencia (FEN del último movimiento) con el motor.
/// </summary>
public sealed class ObtenerEstadoPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;

    public ObtenerEstadoPartida(IPartidaRepository partidas, IMovimientoRepository movimientos)
    {
        _partidas = partidas;
        _movimientos = movimientos;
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
        return Result.Success(PartidaEstadoDto.DesdeTablero(
            tablero,
            partida.Id,
            partida.Codigo,
            partida.Estado,
            partida.Resultado,
            partida.MotivoFinalizacion,
            participante.Color));
    }
}