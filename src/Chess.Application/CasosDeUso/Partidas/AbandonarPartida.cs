using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record AbandonarPartidaCommand(int IdPartida, int IdUsuario);

/// <summary>
/// Abandono: finaliza la partida con victoria para el rival y motivo Abandono.
/// Solo el participante que abandona puede ejecutarlo.
/// </summary>
public sealed class AbandonarPartida
{
    private readonly IPartidaRepository _partidas;

    public AbandonarPartida(IPartidaRepository partidas)
    {
        _partidas = partidas;
    }

    public async Task<Result> EjecutarAsync(
        AbandonarPartidaCommand cmd,
        CancellationToken ct = default)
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

        var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, cmd.IdUsuario, ct).ConfigureAwait(false);
        if (participante is null)
        {
            return Result.Failure(new(
                ErrorCode.UsuarioNoParticipante,
                "El usuario no participa en esta partida."));
        }

        var resultado = participante.Color == Color.White
            ? ResultadoPartida.VictoriaNegras
            : ResultadoPartida.VictoriaBlancas;

        await _partidas.ActualizarAsync(partida with
        {
            Estado = EstadoPartida.Finalizada,
            Resultado = resultado,
            MotivoFinalizacion = MotivoFinalizacionPartida.Abandono,
            FechaFin = DateTime.UtcNow,
        }, ct).ConfigureAwait(false);

        return Result.Success();
    }
}