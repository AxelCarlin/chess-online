using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record ObtenerReplayPartidaCommand(int IdPartida);

/// <summary>Replay histórico: secuencia de movimientos con FEN persistido. No recalcula con motor.</summary>
public sealed class ObtenerReplayPartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;
    private readonly ICurrentUser _usuarioActual;

    public ObtenerReplayPartida(
        IPartidaRepository partidas,
        IMovimientoRepository movimientos,
        ICurrentUser usuarioActual)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result<ReplayPartidaDto>> EjecutarAsync(
        ObtenerReplayPartidaCommand cmd,
        CancellationToken ct = default)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure<ReplayPartidaDto>(new(
                ErrorCode.UsuarioNoAutenticado,
                "Se requiere autenticación para consultar el replay de la partida."));
        }

        var partida = await _partidas.ObtenerPorIdAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure<ReplayPartidaDto>(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, idUsuario.Value, ct).ConfigureAwait(false);
        if (participante is null)
        {
            return Result.Failure<ReplayPartidaDto>(new(
                ErrorCode.UsuarioNoParticipante,
                "No tienes acceso a esta partida."));
        }

        var movimientos = await _movimientos.ObtenerPorIdPartidaAsync(partida.Id, ct).ConfigureAwait(false);

        var configuracion = await _partidas.BuscarConfiguracionPartidaAsync(partida.IdConfiguracionPartida, ct).ConfigureAwait(false);

        var lista = movimientos.Select(m => new MovimientoReplayDto(
            m.Numero,
            m.Notacion,
            m.Fen,
            m.FechaMovimiento ?? DateTime.UtcNow,
            m.IdUsuario,
            m.Color,
            m.TipoMovimiento,
            m.CasillaOrigen,
            m.CasillaDestino,
            m.Promocion)).ToList();

        string? fenFinal = lista.Count > 0 ? lista[lista.Count - 1].Fen : Fen.Initial;

        return Result.Success(new ReplayPartidaDto(
            partida.Id,
            partida.Codigo,
            partida.Estado,
            partida.Resultado,
            partida.MotivoFinalizacion,
            partida.FechaInicio,
            partida.FechaFin,
            participante.Color,
            movimientos.Count,
            Fen.Initial,
            lista,
            fenFinal));
    }
}
