using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Contracts;

namespace Chess.Application.CasosDeUso.Replay;

public sealed record ObtenerMovimientosPartidaCommand(int IdPartida);

/// <summary>
/// Lista los movimientos de una partida en orden. Leer el replay no exige ser
/// participante: es información pública para espectadores y el futuro frontend.
/// </summary>
public sealed class ObtenerMovimientosPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;

    public ObtenerMovimientosPartida(IPartidaRepository partidas, IMovimientoRepository movimientos)
    {
        _partidas = partidas;
        _movimientos = movimientos;
    }

    public async Task<Result<IReadOnlyList<MovimientoDto>>> EjecutarAsync(
        ObtenerMovimientosPartidaCommand cmd,
        CancellationToken ct = default)
    {
        var partida = await _partidas.ObtenerPorIdAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure<IReadOnlyList<MovimientoDto>>(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        var movimientos = await _movimientos.ObtenerPorIdPartidaAsync(partida.Id, ct).ConfigureAwait(false);
        return Result.Success<IReadOnlyList<MovimientoDto>>(movimientos
            .Select(m => new MovimientoDto(m.Numero, m.Notacion, m.Fen, m.IdUsuario, m.Color))
            .ToList());
    }
}