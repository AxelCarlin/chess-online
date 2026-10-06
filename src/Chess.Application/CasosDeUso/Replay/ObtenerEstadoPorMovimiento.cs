using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Replay;

public sealed record ObtenerEstadoPorMovimientoCommand(int IdPartida, int Numero);

/// <summary>
/// Devuelve el movimiento pedido con su FEN resultante. El cliente reconstruye
/// el tablero de esa jugada desde el FEN (decisión de Fase 6: no existe una
/// segunda representación de tablero en la aplicación).
/// </summary>
public sealed class ObtenerEstadoPorMovimiento
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;

    public ObtenerEstadoPorMovimiento(IPartidaRepository partidas, IMovimientoRepository movimientos)
    {
        _partidas = partidas;
        _movimientos = movimientos;
    }

    public async Task<Result<MovimientoDto>> EjecutarAsync(
        ObtenerEstadoPorMovimientoCommand cmd,
        CancellationToken ct = default)
    {
        var partida = await _partidas.ObtenerPorIdAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure<MovimientoDto>(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        var movimiento = await _movimientos.ObtenerPorNumeroAsync(partida.Id, cmd.Numero, ct).ConfigureAwait(false);
        if (movimiento is null)
        {
            return Result.Failure<MovimientoDto>(new(
                ErrorCode.MovimientoNoEncontrado,
                $"No existe el movimiento {cmd.Numero} en esta partida."));
        }

        return Result.Success(new MovimientoDto(
            movimiento.Numero,
            movimiento.Notacion,
            movimiento.Fen,
            movimiento.IdUsuario,
            movimiento.Color));
    }
}