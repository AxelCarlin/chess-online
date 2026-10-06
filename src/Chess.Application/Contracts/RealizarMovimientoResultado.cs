namespace Chess.Application.Contracts;

/// <summary>
/// Resultado de aplicar una jugada: el estado de la partida resultante y el
/// movimiento persistido (número, UCI provisional, FEN, usuario y bando).
/// </summary>
public sealed record RealizarMovimientoResultado(
    PartidaEstadoDto PartidaEstado,
    MovimientoDto MovimientoAplicado);
