using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

public sealed record RealizarMovimientoCommand(
    int IdPartida,
    int IdUsuario,
    string Origen,
    string Destino,
    PieceType? Promocion = null);

/// <summary>
/// Aplica una jugada usando el motor de Chess.Domain (las reglas NO se duplican
/// aquí). Flujo: cargar partida y participante → reconstruir tablero desde el
/// último FEN → validar en el dominio → aplicar → persistir (en una transacción)
/// el movimiento con su FEN resultante y, si el tablero terminó (jaque mate o
/// ahogado), finalizar la partida. Errores de negocio regresan
/// <see cref="Result"/>, sin excepciones.
/// </summary>
public sealed class RealizarMovimiento
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;
    private readonly ITransaccionBaseDatos _transacciones;

    public RealizarMovimiento(
        IPartidaRepository partidas,
        IMovimientoRepository movimientos,
        ITransaccionBaseDatos transacciones)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _transacciones = transacciones;
    }

    public async Task<Result<PartidaEstadoDto>> EjecutarAsync(
        RealizarMovimientoCommand cmd,
        CancellationToken ct = default)
    {
        var partida = await _partidas.ObtenerPorIdAsync(cmd.IdPartida, ct).ConfigureAwait(false);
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
                "La partida ya terminó y no admite más jugadas."));
        }

        if (partida.Estado != EstadoPartida.EnCurso)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.PartidaNoEnCurso,
                "La partida todavía no está en curso."));
        }

        var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, cmd.IdUsuario, ct).ConfigureAwait(false);
        if (participante is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.UsuarioNoParticipante,
                "El usuario no participa en esta partida."));
        }

        var tablero = await EstadoTablero.CargarAsync(_movimientos, partida.Id, ct).ConfigureAwait(false);
        if (tablero.IsTerminated)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.PartidaTerminada,
                "La posición ya está terminada (jaque mate o ahogado)."));
        }

        if (!Square.TryParse(cmd.Origen, out var origen) || !Square.TryParse(cmd.Destino, out var destino))
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.CasillaInvalida,
                "El formato de casilla debe ser a1..h8."));
        }

        if (participante.Color != tablero.Position.ToMove)
        {
            var turno = tablero.Position.ToMove == Color.White ? "blancas" : "negras";
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.TurnoIncorrecto,
                $"Le corresponde jugar a las {turno}."));
        }

        var pieza = tablero.Position.Board.Get(origen);
        if (pieza is null)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.MovimientoIlegal,
                $"No hay ninguna pieza en {origen.Name}."));
        }

        var jugada = new Move(origen, destino, pieza, cmd.Promocion);
        var validacion = tablero.Validate(jugada);
        if (!validacion.Valid)
        {
            return Result.Failure<PartidaEstadoDto>(new(
                ErrorCode.MovimientoIlegal,
                validacion.Reason));
        }

        var siguiente = tablero.MakeMove(jugada);

        // Persistencia atómica de la jugada y de la eventual finalización:
        // si falla cualquiera de las dos, la transacción revierte ambas y la
        // posición viva (FEN del último movimiento) queda coherente con el
        // estado de la partida.
        var estado = await _transacciones.EjecutarEnTransaccionAsync(async () =>
        {
            var ultimo = await _movimientos.ObtenerUltimoAsync(partida.Id, ct).ConfigureAwait(false);
            await _movimientos.AgregarAsync(new MovimientoDatos(
                IdPartida: partida.Id,
                Numero: (ultimo?.Numero ?? 0) + 1,
                Notacion: jugada.ToUci(),
                Fen: siguiente.ToFen(),
                IdUsuario: cmd.IdUsuario,
                Color: participante.Color,
                TipoMovimiento: ClasificarTipoMovimiento(jugada),
                CasillaOrigen: origen.Name,
                CasillaDestino: destino.Name,
                Promocion: jugada.Promotion), ct).ConfigureAwait(false);

            // El tablero decide fin de partida: jaque mate o ahogado. Otras
            // formas de terminar (abandono, tiempo) se adjudican en sus casos.
            var partidaActualizada = partida;
            if (siguiente.IsTerminated)
            {
                partidaActualizada = FinalizarPorTablero(partida, siguiente);
                await _partidas.ActualizarAsync(partidaActualizada, ct).ConfigureAwait(false);
            }

            return PartidaEstadoDto.DesdeTablero(
                siguiente,
                partidaActualizada.Id,
                partidaActualizada.Codigo,
                partidaActualizada.Estado,
                partidaActualizada.Resultado,
                partidaActualizada.MotivoFinalizacion,
                participante.Color);
        }, ct).ConfigureAwait(false);

        return Result.Success(estado);
    }

    private static TipoMovimiento ClasificarTipoMovimiento(Move jugada) =>
        jugada.Castling is not null ? TipoMovimiento.Enroque
        : jugada.IsEnPassant ? TipoMovimiento.CapturaAlPaso
        : jugada.Promotion is not null ? TipoMovimiento.Promocion
        : jugada.IsCapture ? TipoMovimiento.Captura
        : TipoMovimiento.Normal;

    private static PartidaDatos FinalizarPorTablero(PartidaDatos partida, Game tablero)
    {
        var (resultado, motivo) = tablero.Status == GameStatus.Checkmate
            ? (tablero.Winner == Color.White ? ResultadoPartida.VictoriaBlancas : ResultadoPartida.VictoriaNegras,
               MotivoFinalizacionPartida.JaqueMate)
            : (ResultadoPartida.Tablas, MotivoFinalizacionPartida.Tablas);

        return partida with
        {
            Estado = EstadoPartida.Finalizada,
            Resultado = resultado,
            MotivoFinalizacion = motivo,
            FechaFin = DateTime.UtcNow,
        };
    }
}