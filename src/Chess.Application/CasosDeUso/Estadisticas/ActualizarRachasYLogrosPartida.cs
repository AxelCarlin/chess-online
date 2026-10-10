using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Estadisticas;

/// <summary>
/// Actualiza la racha de victorias y evalúa los logros de ambos jugadores tras
/// la liquidación de una partida (Fase 18). Solo debe invocarse cuando la
/// liquidación Elo se aplicó.
/// </summary>
/// <remarks>
/// La racha se corta ante derrota o tablas (no es «racha sin derrota»).
/// </remarks>
public sealed class ActualizarRachasYLogrosPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IEstadisticasRepository _estadisticas;
    private readonly DesbloquearLogro _desbloquearLogro;

    public ActualizarRachasYLogrosPartida(
        IPartidaRepository partidas,
        IEstadisticasRepository estadisticas,
        DesbloquearLogro desbloquearLogro)
    {
        _partidas = partidas;
        _estadisticas = estadisticas;
        _desbloquearLogro = desbloquearLogro;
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
                "La partida no tiene un resultado para proyectar rachas/logros."));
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

        var ganoBlancas = partida.Resultado == ResultadoPartida.VictoriaBlancas;
        var ganoNegras = partida.Resultado == ResultadoPartida.VictoriaNegras;

        await _estadisticas.ActualizarRachaVictoriasAsync(blancas.IdUsuario, ganoBlancas, ct).ConfigureAwait(false);
        await _estadisticas.ActualizarRachaVictoriasAsync(negras.IdUsuario, ganoNegras, ct).ConfigureAwait(false);

        var r1 = await _desbloquearLogro.EjecutarAsync(blancas.IdUsuario, ct).ConfigureAwait(false);
        if (r1.IsFailure)
        {
            return r1;
        }

        var r2 = await _desbloquearLogro.EjecutarAsync(negras.IdUsuario, ct).ConfigureAwait(false);
        if (r2.IsFailure)
        {
            return r2;
        }

        return Result.Success();
    }
}