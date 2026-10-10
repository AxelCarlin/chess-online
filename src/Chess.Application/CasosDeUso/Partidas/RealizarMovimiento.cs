using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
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
/// bloqueada, lee el reloj para verificar timeout, reconstruye el tablero desde el
/// último FEN, valida en el dominio, inserta el movimiento, ajusta el contador
/// (consumo + incremento), cambia el bando activo y, si el tablero terminó,
/// finaliza la partida. Si cualquier escritura falla, la transacción revierte todo.
/// Errores de negocio (incluido "agotado el tiempo") regresan <see cref="Result"/>.
///
/// Concurrencia: un segundo intento sobre la misma partida espera el bloqueo y
/// observa el estado ya actualizado (turno, último FEN, último evento de reloj,
/// finalización) — por lo que no puede producir un mismo Numero de movimiento ni
/// un doble incremento/timeout. La restricción única <c>(IdPartida, Numero)</c>
/// es la última línea contra una colisión, y allí se traduce a
/// <c>ErrorCode.ConflictoConcurrencia</c>.
///
/// Interpretación temporal: <c>TiempoBlanco</c>/<c>TiempoNegro</c> guardan los
/// segundos restantes registrados al <c>FechaEvento</c> del último
/// <c>EventoReloj</c>; el color activo descuenta desde ese ancla (ver
/// <see cref="EstadoReloj"/>).
/// </summary>
public sealed class RealizarMovimiento
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;
    private readonly ITransaccionBaseDatos _transacciones;
    private readonly IRelojPartidaRepository? _relojes;
    private readonly LiquidarPartidaFin? _liquidacion;

    public RealizarMovimiento(
        IPartidaRepository partidas,
        IMovimientoRepository movimientos,
        ITransaccionBaseDatos transacciones,
        IRelojPartidaRepository? relojes = null,
        LiquidarPartidaFin? liquidacion = null)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _transacciones = transacciones;
        _relojes = relojes;
        _liquidacion = liquidacion;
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

                var ahora = DateTime.UtcNow;
                var reloj = _relojes is null ? null : await _relojes.ObtenerPorIdPartidaAsync(partida.Id, ct).ConfigureAwait(false);
                var ultimoEvento = reloj is null ? null : await _relojes!.ObtenerUltimoEventoAsync(reloj.IdRelojPartida, ct).ConfigureAwait(false);

                // ── Reloj: timeout del lado activo antes de validar la jugada ──
                if (reloj is not null)
                {
                    var colorActivoClock = tablero.Position.ToMove;
                    var seededActivo = colorActivoClock == Color.White ? reloj.TiempoBlanco : reloj.TiempoNegro;
                    var anchor = ultimoEvento?.FechaEvento ?? partida.FechaInicio ?? ahora;
                    var transcurrido = (int)Math.Max(0, (ahora - anchor).TotalSeconds);
                    var restanteActivo = Math.Max(0, seededActivo - transcurrido);

                    if (restanteActivo == 0)
                    {
                        var resultado = colorActivoClock == Color.White
                            ? ResultadoPartida.VictoriaNegras
                            : ResultadoPartida.VictoriaBlancas;

                        var newTBTimeout = colorActivoClock == Color.White ? 0 : reloj.TiempoBlanco;
                        var newTNTimeout = colorActivoClock == Color.Black ? 0 : reloj.TiempoNegro;
                        await _relojes!.ActualizarTiemposAsync(reloj.IdRelojPartida, newTBTimeout, newTNTimeout, ct).ConfigureAwait(false);

                        var perdedorTimeout = await _partidas.ObtenerParticipantePorColorAsync(partida.Id, colorActivoClock, ct).ConfigureAwait(false);
                        if (perdedorTimeout is not null)
                        {
                            await _relojes!.AgregarEventoAsync(reloj.IdRelojPartida,
                                new EventoRelojNuevo(perdedorTimeout.IdUsuario, (int)TipoEventoReloj.TiempoAgotado, 0, ahora), ct).ConfigureAwait(false);
                        }

                        var finalizadaPorTiempo = partida with
                        {
                            Estado = EstadoPartida.Finalizada,
                            Resultado = resultado,
                            MotivoFinalizacion = MotivoFinalizacionPartida.TiempoAgotado,
                            FechaFin = ahora,
                        };
                        await _partidas.ActualizarAsync(finalizadaPorTiempo, ct).ConfigureAwait(false);

                        await LiquidarPartidaFin
                            .LiquidarObligatorioAsync(_liquidacion, partida.Id, ct)
                            .ConfigureAwait(false);

                        return Result.Success(new RealizarMovimientoResultado(
                            PartidaEstadoDto.DesdeTablero(
                                tablero,
                                partida.Id,
                                partida.Codigo,
                                EstadoPartida.Finalizada,
                                resultado,
                                MotivoFinalizacionPartida.TiempoAgotado,
                                participante.Color) with
                            {
                                Reloj = new EstadoRelojDto(newTBTimeout, newTNTimeout, ColorActivo: null, ahora),
                            },
                            MovimientoAplicado: null!));
                    }
                }

                // ── Validación normal del movimiento ──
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

                // El cliente no conoce enroque/en-passant: solo indica origen,
                // destino y (opcional) pieza de promoción; el motor elige la
                // variante exacta del movimiento legal.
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

                // ── Reloj: pausa del lado activo (+ incremento), arranque del oponente ──
                RelojPartidaDatos? relojPost = null;
                if (reloj is not null)
                {
                    var moverColor = participante.Color;
                    var seededMover = moverColor == Color.White ? reloj.TiempoBlanco : reloj.TiempoNegro;
                    var anchor = ultimoEvento?.FechaEvento ?? partida.FechaInicio ?? ahora;
                    var transcurrido = (int)Math.Max(0, (ahora - anchor).TotalSeconds);
                    var postMove = Math.Max(0, seededMover - transcurrido) + reloj.Incremento;

                    var newTB = moverColor == Color.White ? postMove : reloj.TiempoBlanco;
                    var newTN = moverColor == Color.Black ? postMove : reloj.TiempoNegro;

                    await _relojes!.ActualizarTiemposAsync(reloj.IdRelojPartida, newTB, newTN, ct).ConfigureAwait(false);
                    await _relojes.AgregarEventoAsync(reloj.IdRelojPartida,
                        new EventoRelojNuevo(cmd.IdUsuario, (int)TipoEventoReloj.Pausado, postMove, ahora), ct).ConfigureAwait(false);

                    var rival = await _partidas.ObtenerParticipantePorColorAsync(partida.Id, moverColor.Opponent(), ct).ConfigureAwait(false);
                    if (rival is not null)
                    {
                        var restanteRival = moverColor == Color.White ? newTN : newTB;
                        await _relojes.AgregarEventoAsync(reloj.IdRelojPartida,
                            new EventoRelojNuevo(rival.IdUsuario, (int)TipoEventoReloj.Iniciado, restanteRival, ahora), ct).ConfigureAwait(false);
                    }

                    relojPost = reloj with { TiempoBlanco = newTB, TiempoNegro = newTN };
                }

                // El tablero decide fin de partida: jaque mate o ahogado. Otras
                // formas de terminar (abandono, tiempo) se adjudican en sus casos.
                var partidaActualizada = partida;
                if (siguiente.IsTerminated)
                {
                    partidaActualizada = FinalizarPorTablero(partida, siguiente);
                    await _partidas.ActualizarAsync(partidaActualizada, ct).ConfigureAwait(false);

                    await LiquidarPartidaFin
                        .LiquidarObligatorioAsync(_liquidacion, partidaActualizada.Id, ct)
                        .ConfigureAwait(false);
                }

                // Estado del reloj para el estado resultante: el turno pasa y
                // 0 segundos han transcurrido desde el último ancla (=ahora).
                EstadoRelojDto? nuevoReloj = null;
                if (relojPost is not null)
                {
                    nuevoReloj = new EstadoRelojDto(
                        relojPost.TiempoBlanco,
                        relojPost.TiempoNegro,
                        siguiente.IsTerminated ? null : siguiente.Position.ToMove.ToString(),
                        ahora);
                }

                return Result.Success(new RealizarMovimientoResultado(
                    PartidaEstadoDto.DesdeTablero(
                        siguiente,
                        partidaActualizada.Id,
                        partidaActualizada.Codigo,
                        partidaActualizada.Estado,
                        partidaActualizada.Resultado,
                        partidaActualizada.MotivoFinalizacion,
                        participante.Color) with
                    {
                        Reloj = nuevoReloj,
                    },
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
