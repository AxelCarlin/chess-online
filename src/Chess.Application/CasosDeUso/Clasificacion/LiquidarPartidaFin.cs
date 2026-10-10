using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;

namespace Chess.Application.CasosDeUso.Clasificacion;

/// <summary>
/// Punto único de liquidación al finalizar una partida (decisión de diseño 10):
/// las cinco rutas de finalización (movimiento con mate/ahogado, tiempo,
/// abandono, desconexión y adjudicación) lo invocan en lugar de dispersar la
/// regla. Garantiza que la liquidación corra dentro de una transacción (reutiliza
/// la del llamador si ya existe) y será el punto de extensión de las Fases 17
/// (estadísticas) y 18 (rachas y logros).
/// </summary>
public sealed class LiquidarPartidaFin
{
    private readonly ActualizarClasificacionPartida _elo;
    private readonly ITransaccionBaseDatos _transacciones;

    public LiquidarPartidaFin(
        ActualizarClasificacionPartida elo,
        ITransaccionBaseDatos transacciones)
    {
        _elo = elo;
        _transacciones = transacciones;
    }

    public Task<Result> EjecutarAsync(int idPartida, CancellationToken ct = default) =>
        _transacciones.EjecutarEnTransaccionAsync(() => _elo.EjecutarAsync(idPartida, ct), ct);

    /// <summary>
    /// Invoca la liquidación si está presente. Si falla, lanza para forzar el
    /// rollback de la transacción de finalización: nunca debe quedar una partida
    /// finalizada sin su liquidación aplicada.
    /// </summary>
    public static async Task LiquidarObligatorioAsync(
        LiquidarPartidaFin? liquidacion,
        int idPartida,
        CancellationToken ct = default)
    {
        if (liquidacion is null)
        {
            return;
        }

        var resultado = await liquidacion.EjecutarAsync(idPartida, ct).ConfigureAwait(false);
        if (resultado.IsFailure)
        {
            throw new InvalidOperationException(
                $"La liquidación de la partida {idPartida} falló: {resultado.Error!.Value.Message}");
        }
    }
}
