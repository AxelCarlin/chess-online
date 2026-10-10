using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Clasificacion;
using Chess.Application.Catalogos;
using Chess.Application.Contracts;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Partidas;

/// <summary>
/// Caso de uso de apoyo para el watchdog y para rutas alternativas de
/// finalización: determina si el color que tiene el turno agotó su tiempo y, de
/// ser así, finaliza la partida con <c>MotivoFinalizacionPartida.TiempoAgotado</c>
/// y resultado Victorias del lado contrario, persistiendo el evento de reloj
/// (tipo ...) en la misma transacción. No aplica movimientos.
/// </summary>
public sealed class FinalizarPartidaPorTiempo
{
    private readonly IPartidaRepository _partidas;
    private readonly IMovimientoRepository _movimientos;
    private readonly ITransaccionBaseDatos _transacciones;
    private readonly IRelojPartidaRepository _relojes;
    private readonly LiquidarPartidaFin? _liquidacion;

    public FinalizarPartidaPorTiempo(
        IPartidaRepository partidas,
        IMovimientoRepository movimientos,
        ITransaccionBaseDatos transacciones,
        IRelojPartidaRepository relojes,
        LiquidarPartidaFin? liquidacion = null)
    {
        _partidas = partidas;
        _movimientos = movimientos;
        _transacciones = transacciones;
        _relojes = relojes;
        _liquidacion = liquidacion;
    }

    public async Task<Result<PartidaEstadoDto>> EjecutarAsync(int idPartida, CancellationToken ct = default)
    {
        return await _transacciones.EjecutarEnTransaccionAsync(async () =>
        {
            var partida = await _partidas.ObtenerPorIdConBloqueoAsync(idPartida, ct).ConfigureAwait(false);
            if (partida is null)
            {
                return Result.Failure<PartidaEstadoDto>(new(
                    ErrorCode.PartidaNoEncontrada, "La partida no existe."));
            }

            if (partida.Estado == EstadoPartida.Finalizada)
            {
                return Result.Failure<PartidaEstadoDto>(new(
                    ErrorCode.PartidaTerminada, "La partida ya terminó."));
            }

            var tablero = await EstadoTablero.CargarAsync(_movimientos, partida.Id, ct).ConfigureAwait(false);
            if (tablero.IsTerminated)
            {
                return Result.Failure<PartidaEstadoDto>(new(
                    ErrorCode.PartidaTerminada, "La posición ya está terminada."));
            }

            var reloj = await _relojes.ObtenerPorIdPartidaAsync(partida.Id, ct).ConfigureAwait(false);
            if (reloj is null)
            {
                return Result.Failure<PartidaEstadoDto>(new(
                    ErrorCode.OperacionInvalida, "La partida no tiene reloj registrado."));
            }

            var ahora = DateTime.UtcNow;
            var ultimoEvento = await _relojes.ObtenerUltimoEventoAsync(reloj.IdRelojPartida, ct).ConfigureAwait(false);
            var anchor = ultimoEvento?.FechaEvento ?? partida.FechaInicio ?? ahora;
            var colorActivo = tablero.Position.ToMove;
            var seededActivo = colorActivo == Color.White ? reloj.TiempoBlanco : reloj.TiempoNegro;
            var transcurrido = (int)Math.Max(0, (ahora - anchor).TotalSeconds);
            var restanteActivo = Math.Max(0, seededActivo - transcurrido);

            if (restanteActivo > 0)
            {
                return Result.Failure<PartidaEstadoDto>(new(
                    ErrorCode.OperacionInvalida, "El tiempo activo aún no se ha agotado."));
            }

            var resultado = colorActivo == Color.White
                ? ResultadoPartida.VictoriaNegras
                : ResultadoPartida.VictoriaBlancas;

            var newTB = colorActivo == Color.White ? 0 : reloj.TiempoBlanco;
            var newTN = colorActivo == Color.Black ? 0 : reloj.TiempoNegro;
            await _relojes.ActualizarTiemposAsync(reloj.IdRelojPartida, newTB, newTN, ct).ConfigureAwait(false);

            var perdedor = await _partidas.ObtenerParticipantePorColorAsync(partida.Id, colorActivo, ct).ConfigureAwait(false);
            if (perdedor is not null)
            {
                await _relojes.AgregarEventoAsync(reloj.IdRelojPartida,
                    new EventoRelojNuevo(perdedor.IdUsuario, (int)TipoEventoReloj.TiempoAgotado, 0, ahora), ct).ConfigureAwait(false);
            }

            var finalizada = partida with
            {
                Estado = EstadoPartida.Finalizada,
                Resultado = resultado,
                MotivoFinalizacion = MotivoFinalizacionPartida.TiempoAgotado,
                FechaFin = ahora,
            };
            await _partidas.ActualizarAsync(finalizada, ct).ConfigureAwait(false);

            await LiquidarPartidaFin
                .LiquidarObligatorioAsync(_liquidacion, partida.Id, ct)
                .ConfigureAwait(false);

            return Result.Success(PartidaEstadoDto.DesdeTablero(
                tablero,
                partida.Id,
                partida.Codigo,
                EstadoPartida.Finalizada,
                resultado,
                MotivoFinalizacionPartida.TiempoAgotado,
                null) with
            {
                Reloj = new EstadoRelojDto(newTB, newTN, ColorActivo: null, ahora),
            });
        }, ct).ConfigureAwait(false);
    }
}
