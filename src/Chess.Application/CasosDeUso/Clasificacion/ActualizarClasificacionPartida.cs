using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Clasificacion;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Clasificacion;

/// <summary>
/// Caso de uso de liquidación Elo (Fase 16, T16.4). Deriva el resultado de la
/// partida <b>persistida</b> (nunca del cliente), localiza a ambos jugadores por
/// color y delega la escritura transaccional e idempotente en el repositorio.
/// </summary>
/// <remarks>
/// Devuelve <c>bool</c> (aplicó o no la liquidación) para que
/// <see cref="LiquidarPartidaFin"/> ejecute solo una vez las proyecciones
/// derivadas de la Fase 17 (estadísticas).
/// </remarks>
public sealed class ActualizarClasificacionPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IClasificacionRepository _clasificacion;

    public ActualizarClasificacionPartida(
        IPartidaRepository partidas,
        IClasificacionRepository clasificacion)
    {
        _partidas = partidas;
        _clasificacion = clasificacion;
    }

    public async Task<Result<bool>> EjecutarAsync(int idPartida, CancellationToken ct = default)
    {
        var partida = await _partidas.ObtenerPorIdAsync(idPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure<bool>(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        if (partida.Resultado is null)
        {
            return Result.Failure<bool>(new(
                ErrorCode.OperacionInvalida,
                "La partida no tiene un resultado que liquidar."));
        }

        var resultadoBlancas = partida.Resultado switch
        {
            ResultadoPartida.VictoriaBlancas => (ResultadoElo?)ResultadoElo.Victoria,
            ResultadoPartida.VictoriaNegras => ResultadoElo.Derrota,
            ResultadoPartida.Tablas => ResultadoElo.Empate,
            _ => null,
        };
        if (resultadoBlancas is null)
        {
            return Result.Failure<bool>(new(
                ErrorCode.OperacionInvalida,
                "El resultado de la partida no es liquidable."));
        }

        var blancas = await _partidas
            .ObtenerParticipantePorColorAsync(idPartida, Color.White, ct)
            .ConfigureAwait(false);
        var negras = await _partidas
            .ObtenerParticipantePorColorAsync(idPartida, Color.Black, ct)
            .ConfigureAwait(false);

        if (blancas is null || negras is null)
        {
            return Result.Failure<bool>(new(
                ErrorCode.OperacionInvalida,
                "La partida no tiene a sus dos participantes registrados."));
        }

        var aplico = await _clasificacion.ActualizarDespuesDePartidaAsync(
            idPartida,
            blancas.IdUsuario,
            negras.IdUsuario,
            resultadoBlancas.Value,
            ct: ct).ConfigureAwait(false);

        return Result.Success(aplico);
    }
}
