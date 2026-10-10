using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.Catalogos;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record FinalizarPartidaCommand(
    int IdPartida,
    ResultadoPartida Resultado,
    MotivoFinalizacionPartida Motivo,
    int? IdUsuario = null);

/// <summary>
/// Adjudicación de fin de partida fuera del tablero (tiempo agotado, tablas por
/// acuerdo, etc.). <c>IdUsuario</c> null representa adjudicación de sistema
/// (p. ej. un cronómetro); si se pasa un usuario, debe ser participante.
/// Cuando se provee <c>LiquidarPartidaFin</c>, la finalización y la liquidación
/// Elo comparten la misma transacción.
/// </summary>
public sealed class FinalizarPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly ITransaccionBaseDatos? _transacciones;
    private readonly LiquidarPartidaFin? _liquidacion;

    public FinalizarPartida(
        IPartidaRepository partidas,
        ITransaccionBaseDatos? transacciones = null,
        LiquidarPartidaFin? liquidacion = null)
    {
        _partidas = partidas;
        _transacciones = transacciones;
        _liquidacion = liquidacion;
    }

    public async Task<Result> EjecutarAsync(
        FinalizarPartidaCommand cmd,
        CancellationToken ct = default)
    {
        Task<Result> Operacion() => EjecutarInternoAsync(cmd, ct);

        return _transacciones is not null
            ? await _transacciones.EjecutarEnTransaccionAsync(Operacion, ct).ConfigureAwait(false)
            : await Operacion().ConfigureAwait(false);
    }

    private async Task<Result> EjecutarInternoAsync(
        FinalizarPartidaCommand cmd,
        CancellationToken ct)
    {
        var partida = await _partidas.ObtenerPorIdAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        if (partida.Estado == EstadoPartida.Finalizada)
        {
            return Result.Failure(new(
                ErrorCode.PartidaTerminada,
                "La partida ya terminó."));
        }

        if (cmd.IdUsuario is { } idUsuario)
        {
            var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, idUsuario, ct).ConfigureAwait(false);
            if (participante is null)
            {
                return Result.Failure(new(
                    ErrorCode.UsuarioNoParticipante,
                    "El usuario no participa en esta partida."));
            }
        }

        await _partidas.ActualizarAsync(partida with
        {
            Estado = EstadoPartida.Finalizada,
            Resultado = cmd.Resultado,
            MotivoFinalizacion = cmd.Motivo,
            FechaFin = DateTime.UtcNow,
        }, ct).ConfigureAwait(false);

        await LiquidarPartidaFin
            .LiquidarObligatorioAsync(_liquidacion, partida.Id, ct)
            .ConfigureAwait(false);

        return Result.Success();
    }
}
