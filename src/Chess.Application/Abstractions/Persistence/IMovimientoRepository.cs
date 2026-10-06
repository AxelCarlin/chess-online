namespace Chess.Application.Abstractions.Persistence;

/// <summary>
/// Contrato de persistencia de movimientos. La última posición se reconstruye
/// desde el FEN del último movimiento (decisión de Fase 6), de aquí que
/// "último" sea una operación propia y no un caso de uso de CRUD.
/// </summary>
public interface IMovimientoRepository
{
    Task<MovimientoDatos?> ObtenerUltimoAsync(int idPartida, CancellationToken ct = default);

    /// <summary>Todos los movimientos de una partida, ordenados por número.</summary>
    Task<List<MovimientoDatos>> ObtenerPorIdPartidaAsync(int idPartida, CancellationToken ct = default);

    Task<MovimientoDatos?> ObtenerPorNumeroAsync(int idPartida, int numero, CancellationToken ct = default);

    Task AgregarAsync(MovimientoDatos movimiento, CancellationToken ct = default);
}