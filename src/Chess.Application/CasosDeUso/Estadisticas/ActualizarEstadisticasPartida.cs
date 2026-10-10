using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>
/// Actualiza la proyección <c>EstadisticaJugador</c> (Fase 17, T17.1) cuando la
/// liquidación Elo de una partida realmente se aplicó, dentro de la misma
/// transacción que abre <see cref="Clasificacion.LiquidarPartidaFin"/>. Deriva el
/// resultado de la partida <b>persistida</b> y ubica a ambos jugadores por color,
/// del mismo modo que <c>ActualizarClasificacionPartida</c>.
/// </summary>
/// <remarks>
/// Precondición: el llamador solo invoca este caso de uso cuando la liquidación
/// Elo devolvió "aplicada" (no-op idempotente = no se contabiliza la partida).
/// </remarks>
public sealed class ActualizarEstadisticasPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IEstadisticasRepository _estadisticas;

    public ActualizarEstadisticasPartida(
        IPartidaRepository partidas,
        IEstadisticasRepository estadisticas)
    {
        _partidas = partidas;
        _estadisticas = estadisticas;
    }

    public async Task<Result> EjecutarAsync(int idPartida, CancellationToken ct = default)
    {
        var partida = await _partidas.ObtenerPorIdAsync(idPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        if (partida.Resultado is null)
        {
            return Result.Failure(new(
                ErrorCode.OperacionInvalida,
                "La partida no tiene un resultado que proyectar."));
        }

        var blancas = await _partidas
            .ObtenerParticipantePorColorAsync(idPartida, Color.White, ct)
            .ConfigureAwait(false);
        var negras = await _partidas
            .ObtenerParticipantePorColorAsync(idPartida, Color.Black, ct)
            .ConfigureAwait(false);

        if (blancas is null || negras is null)
        {
            return Result.Failure(new(
                ErrorCode.OperacionInvalida,
                "La partida no tiene a sus dos participantes registrados."));
        }

        await _estadisticas.ActualizarDespuesDePartidaAsync(
            idPartida,
            blancas.IdUsuario,
            negras.IdUsuario,
            partida.Resultado.Value,
            ct: ct).ConfigureAwait(false);

        return Result.Success();
    }
}