using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record FinalizarPartidaPorDesconexionCommand(int IdPartida, int IdUsuarioDesconectado);

/// <summary>
/// Finalización por desconexión no recuperada: tras expirar el período de gracia
/// en memoria, finaliza transaccionalmente la partida asignando la victoria al
/// oponente con motivo Abandono (abandono por desconexión) y registrando el evento.
/// Protegido con bloqueo de fila (SELECT ... FOR UPDATE).
/// </summary>
public sealed class FinalizarPartidaPorDesconexion
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository? _movimientos;
    private readonly ITransaccionBaseDatos? _transacciones;
    private readonly IRelojPartidaRepository? _relojes;
    private readonly LiquidarPartidaFin? _liquidacion;

    public FinalizarPartidaPorDesconexion(
        IPartidaRepository partidas,
        IMovimientoRepository? movimientos = null,
        ITransaccionBaseDatos? transacciones = null,
        IRelojPartidaRepository? relojes = null,
        LiquidarPartidaFin? liquidacion = null)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _transacciones = transacciones;
        _relojes = relojes;
        _liquidacion = liquidacion;
    }

    public async Task<Result<PartidaEstadoDto>> EjecutarAsync(
        FinalizarPartidaPorDesconexionCommand cmd,
        CancellationToken ct = default)
    {
        Task<Result<PartidaEstadoDto>> Operacion() => EjecutarInternoAsync(cmd, ct);

        return _transacciones is not null
            ? await _transacciones.EjecutarEnTransaccionAsync(Operacion, ct).ConfigureAwait(false)
            : await Operacion().ConfigureAwait(false);
    }

    private async Task<Result<PartidaEstadoDto>> EjecutarInternoAsync(
        FinalizarPartidaPorDesconexionCommand cmd,
        CancellationToken ct)
    {
        var partida = await _partidas.ObtenerPorIdConBloqueoAsync(cmd.IdPartida, ct).ConfigureAwait(false);
        if (partida is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.PartidaNoEncontrada,
                "La partida no existe."));
        }

        if (partida.Estado == EstadoPartida.Finalizada)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.PartidaTerminada,
                "La partida ya terminó."));
        }

        if (partida.Estado != EstadoPartida.EnCurso)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.PartidaNoEnCurso,
                "La partida todavía no está en curso."));
        }

        var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, cmd.IdUsuarioDesconectado, ct).ConfigureAwait(false);
        if (participante is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.UsuarioNoParticipante,
                "El usuario no participa en esta partida."));
        }

        var tablero = _movimientos is not null
            ? await EstadoTablero.CargarAsync(_movimientos, partida.Id, ct).ConfigureAwait(false)
            : Game.Initial();

        if (tablero.IsTerminated)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.PartidaTerminada,
                "La posición ya está terminada."));
        }

        var ahora = DateTime.UtcNow;
        var resultado = participante.Color == Color.White
            ? ResultadoPartida.VictoriaNegras
            : ResultadoPartida.VictoriaBlancas;

        EstadoRelojDto? relojDto = null;
        if (_relojes is not null)
        {
            var reloj = await _relojes.ObtenerPorIdPartidaAsync(partida.Id, ct).ConfigureAwait(false);
            if (reloj is not null)
            {
                var ultimoEvento = await _relojes.ObtenerUltimoEventoAsync(reloj.IdRelojPartida, ct).ConfigureAwait(false);
                var colorActivo = tablero.Position.ToMove;
                var anchor = ultimoEvento?.FechaEvento ?? partida.FechaInicio ?? ahora;
                var transcurrido = (int)Math.Max(0, (ahora - anchor).TotalSeconds);

                var restanteBlanco = colorActivo == Color.White ? Math.Max(0, reloj.TiempoBlanco - transcurrido) : reloj.TiempoBlanco;
                var restanteNegro = colorActivo == Color.Black ? Math.Max(0, reloj.TiempoNegro - transcurrido) : reloj.TiempoNegro;

                await _relojes.ActualizarTiemposAsync(reloj.IdRelojPartida, restanteBlanco, restanteNegro, ct).ConfigureAwait(false);
                await _relojes.AgregarEventoAsync(reloj.IdRelojPartida,
                    new EventoRelojNuevo(cmd.IdUsuarioDesconectado, (int)TipoEventoReloj.Pausado, participante.Color == Color.White ? restanteBlanco : restanteNegro, ahora), ct).ConfigureAwait(false);

                relojDto = new EstadoRelojDto(restanteBlanco, restanteNegro, ColorActivo: null, ahora);
            }
        }

        var finalizada = partida with
        {
            Estado = EstadoPartida.Finalizada,
            Resultado = resultado,
            MotivoFinalizacion = MotivoFinalizacionPartida.Abandono,
            FechaFin = ahora,
        };
        await _partidas.ActualizarAsync(finalizada, ct).ConfigureAwait(false);

        await _partidas.AgregarEventoPartidaAsync(new EventoPartidaDatos(
            partida.Id,
            cmd.IdUsuarioDesconectado,
            TipoEventoPartida.PartidaFinalizada,
            $"Abandono por desconexión no reanudada del jugador {(participante.Color == Color.White ? "blanco" : "negro")}",
            ahora), ct).ConfigureAwait(false);

        await LiquidarPartidaFin
            .LiquidarObligatorioAsync(_liquidacion, partida.Id, ct)
            .ConfigureAwait(false);

        return Result.Success(PartidaEstadoDto.DesdeTablero(
            tablero,
            partida.Id,
            partida.Codigo,
            EstadoPartida.Finalizada,
            resultado,
            MotivoFinalizacionPartida.Abandono,
            participante.Color) with
        {
            Reloj = relojDto,
        });
    }
}
