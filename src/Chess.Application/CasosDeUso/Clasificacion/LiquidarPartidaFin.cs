using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Estadisticas;

namespace Chess.Application.CasosDeUso.Clasificacion;

/// <summary>
/// Punto único de liquidación al finalizar una partida (decisión de diseño 10):
/// las cinco rutas de finalización (movimiento con mate/ahogado, tiempo,
/// abandono, desconexión y adjudicación) lo invocan en lugar de dispersar la
/// regla. Garantiza que la liquidación corra dentro de una transacción (reutiliza
/// la del llamador si ya existe) y es el punto de extensión de las Fases 17
/// (proyección de estadísticas) y 18 (rachas y logros).
/// </summary>
/// <remarks>
/// La proyección de estadísticas se aplica <b>solo cuando</b> la liquidación Elo
/// devolvió "aplicada": si la partida ya estaba liquidada (no-op idempotente),
/// no se vuelve a contabilizar en <c>EstadisticaJugador</c>.
/// </remarks>
public sealed class LiquidarPartidaFin
{
    private readonly ActualizarClasificacionPartida _elo;
    private readonly ActualizarEstadisticasPartida _estadisticas;
    private readonly ITransaccionBaseDatos _transacciones;

    public LiquidarPartidaFin(
        ActualizarClasificacionPartida elo,
        ActualizarEstadisticasPartida estadisticas,
        ITransaccionBaseDatos transacciones)
    {
        _elo = elo;
        _estadisticas = estadisticas;
        _transacciones = transacciones;
    }

    public Task<Result> EjecutarAsync(int idPartida, CancellationToken ct = default) =>
        _transacciones.EjecutarEnTransaccionAsync(async () =>
        {
            var resultadoElo = await _elo.EjecutarAsync(idPartida, ct).ConfigureAwait(false);
            if (resultadoElo.IsFailure)
            {
                return (Result)resultadoElo;
            }

            if (!resultadoElo.Value)
            {
                // Liquidación Elo no-op (la partida ya estaba liquidada): no se
                // vuelven a aplicar las proyecciones derivadas.
                return Result.Success();
            }

            var resultadoStats = await _estadisticas.EjecutarAsync(idPartida, ct).ConfigureAwait(false);
            return resultadoStats.IsFailure ? resultadoStats : Result.Success();
        }, ct);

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