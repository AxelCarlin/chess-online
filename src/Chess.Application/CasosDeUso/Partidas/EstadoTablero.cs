using Chess.Application.Abstractions.Persistence;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

/// <summary>
/// Reconstruye el tablero del motor desde la persistencia. La última posición
/// vive en el FEN del último movimiento (decisión de Fase 6); sin movimientos
/// se parte de la posición inicial. Los casos de uso no duplican representación
/// de tablero: reconstruyen el único <see cref="Game"/> del dominio.
/// </summary>
internal static class EstadoTablero
{
    public static async Task<Game> CargarAsync(
        IMovimientoRepository movimientos,
        int idPartida,
        CancellationToken ct)
    {
        var ultimo = await movimientos.ObtenerUltimoAsync(idPartida, ct).ConfigureAwait(false);
        return ultimo is null ? Game.Initial() : Game.FromFen(ultimo.Fen);
    }
}