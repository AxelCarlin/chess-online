using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record ObtenerDetallePartidaCommand(int IdPartida);

/// <summary>Detalle histórico de una partida (restringido a participantes).</summary>
public sealed class ObtenerDetallePartida
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;
    private readonly ICurrentUser _usuarioActual;

    public ObtenerDetallePartida(
        IPartidaRepository partidas,
        IMovimientoRepository movimientos,
        ICurrentUser usuarioActual)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _usuarioActual = usuarioActual;
    }

    public async Task<Result<PartidaDetalleDto>> EjecutarAsync(
        ObtenerDetallePartidaCommand cmd,
        CancellationToken ct = default)
    {
        var idUsuario = _usuarioActual.IdUsuario;
        if (idUsuario is null)
        {
            return Result.Failure<PartidaDetalleDto>(new(
                ErrorCode.UsuarioNoAutenticado,
                "Se requiere autenticación para consultar el detalle de la partida."));
        }

        var partida = await _partidas.ObtenerPorIdAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure<PartidaDetalleDto>(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, idUsuario.Value, ct).ConfigureAwait(false);
        if (participante is null)
        {
            return Result.Failure<PartidaDetalleDto>(new(
                ErrorCode.UsuarioNoParticipante,
                "No tienes acceso a esta partida."));
        }

        var movimientos = await _movimientos.ObtenerPorIdPartidaAsync(partida.Id, ct).ConfigureAwait(false);

        int? tiempoInicial = null;
        int? incremento = null;
        int? modalidadTiempo = null;
        var configuracion = await _partidas.BuscarConfiguracionPartidaAsync(partida.IdConfiguracionPartida, ct).ConfigureAwait(false);
        if (configuracion is not null)
        {
            tiempoInicial = configuracion.TiempoInicial;
            incremento = configuracion.Incremento;
            modalidadTiempo = configuracion.IdModalidadTiempo;
        }

        string? fenFinal = movimientos.Count > 0 ? movimientos[movimientos.Count - 1].Fen : Fen.Initial;

        return Result.Success(new PartidaDetalleDto(
            partida.Id,
            partida.Codigo,
            partida.Estado,
            partida.Resultado,
            partida.MotivoFinalizacion,
            partida.FechaInicio,
            partida.FechaFin,
            participante.Color,
            movimientos.Count,
            tiempoInicial,
            incremento,
            modalidadTiempo,
            Fen.Initial,
            fenFinal));
    }
}
