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
/// aquí). La operación es atómica y serializable: la transacción única abre con el
/// bloqueo de fila de la partida (<c>SELECT … FOR UPDATE</c>) y, ya con la partida
/// bloqueada, lee el último FEN para reconstruir el tablero, valida en el dominio,
/// inserta el movimiento y, si el tablero terminó (jaque mate o ahogado), finaliza
/// la partida. Si cualquier escritura falla, la transacción revierte todo y la
/// posición viva (FEN del último movimiento) queda coherente. Errores de negocio
/// regresan <see cref="Result"/>, sin excepciones.
///
/// Concurrencia: un segundo intento propio de la misma partida espera el bloqueo
/// y, al despertar, observa el estado ya actualizado (turno, último FEN, estado
/// definitivo) — por lo que no puede producir un mismo Numero de movimiento. La
/// restricción única <c>(IdPartida, Numero)</c> es la última línea contra una
/// colisión, y un conflicto allí se traduce a <c>ErrorCode.ConflictoConcurrencia</c>.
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

    public async Task<Result<RealizarMovimientoResultado>> EjecutarAsync(
        RealizarMovimientoCommand cmd,
        CancellationToken ct = default)
    {
        try
        {
            return await _transacciones.EjecutarEnTransaccionAsync(async () =>
            {
                // Bloqueo de fila: a partir de aquí, cualquier otro intento de
                // movimiento sobre esta partida espera (ver doc de la clase).
                var partida = await _partidas.ObtenerPorIdConBloqueoAsync(cmd.IdPartida, ct).ConfigureAwait(false);
                if (partida is null)
                {
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.PartidaNoEncontrada,
                        "La partida no existe."));
                }

                if (partida.Estado == EstadoPartida.Finalizada)
                {
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.PartidaTerminada,
                        "La partida ya terminó y no admite más jugadas."));
                }

                if (partida.Estado != EstadoPartida.EnCurso)
                {
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.PartidaNoEnCurso,
                        "La partida todavía no está en curso."));
                }

                var participante = await _partidas.ObtenerParticipanteAsync(partida.Id, cmd.IdUsuario, ct).ConfigureAwait(false);
                if (participante is null)
                {
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.UsuarioNoParticipante,
                        "El usuario no participa en esta partida."));
                }

                // La posición viva se reconstruye desde el FEN del último
                // movimiento (decisión de Fase 6); sin movimientos, posición
                // inicial.
                var tablero = await EstadoTablero.CargarAsync(_movimientos, partida.Id, ct).ConfigureAwait(false);
                if (tablero.IsTerminated)
                {
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.PartidaTerminada,
                        "La posición ya está terminada (jaque mate o ahogado)."));
                }

                if (!Square.TryParse(cmd.Origen, out var origen) || !Square.TryParse(cmd.Destino, out var destino))
                {
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.CasillaInvalida,
                        "El formato de casilla debe ser a1..h8."));
                }

                if (participante.Color != tablero.Position.ToMove)
                {
                    var turno = tablero.Position.ToMove == Color.White ? "blancas" : "negras";
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.TurnoIncorrecto,
                        $"Le corresponde jugar a las {turno}."));
                }

                var pieza = tablero.Position.Board.Get(origen);
                if (pieza is null)
                {
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.MovimientoIlegal,
                        $"No hay ninguna pieza en {origen.Name}."));
                }

                // El cliente no conoce enroque/en-passant: algo solo indica
                // origen, destino y (opcional) pieza de promoción. La variante
                // exacta la elige el motor (Chess.Domain): es quien sabe si e5d6
                // es una peatón-comer-al-paso o e1g1 un enroque.
                var candidataPorDestino = tablero.GenerateLegalMoves()
                    .Where(m => m.From == origen && m.To == destino)
                    .ToList();

                var elegida = cmd.Promocion is null
                    ? candidataPorDestino.FirstOrDefault(m => m.Promotion is null)
                    : candidataPorDestino.FirstOrDefault(m => m.Promotion == cmd.Promocion);

                if (elegida is null)
                {
                    var detalle = candidataPorDestino.Count == 0
                        ? $"Las {(participante.Color == Color.White ? "blancas" : "negras")} no pueden mover de {origen.Name} a {destino.Name} conforme a las reglas de la pieza."
                        : "Falta o no es válida la pieza de promoción indicada.";
                    return Result.Failure<RealizarMovimientoResultado>(new(
                        ErrorCode.MovimientoIlegal,
                        detalle));
                }

                var siguiente = tablero.MakeMove(elegida);

                var ultimo = await _movimientos.ObtenerUltimoAsync(partida.Id, ct).ConfigureAwait(false);
                var movimientoAplicado = new MovimientoDatos(
                    IdPartida: partida.Id,
                    Numero: (ultimo?.Numero ?? 0) + 1,
                    Notacion: elegida.ToUci(),
                    Fen: siguiente.ToFen(),
                    IdUsuario: cmd.IdUsuario,
                    Color: participante.Color,
                    TipoMovimiento: ClasificarTipoMovimiento(elegida),
                    CasillaOrigen: origen.Name,
                    CasillaDestino: destino.Name,
                    Promocion: elegida.Promotion);
                await _movimientos.AgregarAsync(movimientoAplicado, ct).ConfigureAwait(false);

                // El tablero decide fin de partida: jaque mate o ahogado. Otras
                // formas de terminar (abandono, tiempo) se adjudican en sus casos.
                var partidaActualizada = partida;
                if (siguiente.IsTerminated)
                {
                    partidaActualizada = FinalizarPorTablero(partida, siguiente);
                    await _partidas.ActualizarAsync(partidaActualizada, ct).ConfigureAwait(false);
                }

                return Result.Success(new RealizarMovimientoResultado(
                    PartidaEstadoDto.DesdeTablero(
                        siguiente,
                        partidaActualizada.Id,
                        partidaActualizada.Codigo,
                        partidaActualizada.Estado,
                        partidaActualizada.Resultado,
                        partidaActualizada.MotivoFinalizacion,
                        participante.Color),
                    new MovimientoDto(
                        movimientoAplicado.Numero,
                        movimientoAplicado.Notacion,
                        movimientoAplicado.Fen,
                        cmd.IdUsuario,
                        participante.Color)));
            }, ct).ConfigureAwait(false);
        }
        catch (ConflictoConcurrenciaException)
        {
            return Result.Failure<RealizarMovimientoResultado>(new(
                ErrorCode.ConflictoConcurrencia,
                "Se detectó un conflicto de concurrencia al persistir el movimiento."));
        }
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
