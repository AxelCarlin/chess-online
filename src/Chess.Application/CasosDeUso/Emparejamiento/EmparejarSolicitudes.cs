using Chess.Application.Abstractions;
using Chess.Application.Abstractions.Persistence;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Chess.Domain;

namespace Chess.Application.CasosDeUso.Emparejamiento;

/// <summary>Intenta cruzar una solicitud pendiente con otra compatible.</summary>
public sealed record EmparejarSolicitudesResultado(
    bool OponenteEncontrado,
    int? IdPartida,
    int? IdOponente,
    Color? ColorDelUsuario)
{
    public static readonly EmparejarSolicitudesResultado SinOponente = new(false, null, null, null);
}

/// <summary>
/// Motor de matchmaking persistente: dado un IdSolicitud pendiente, encuentra
/// la solicitud compatible más antigua de otro usuario y, si existe, crea de
/// forma atómica el Emparejamiento → Partida → dos ParticipantePartida y deja
/// ambas solicitudes en estado Emparejada.
///
/// Concurrencia: el cruce corre dentro de una transacción que bloquea la fila
/// de la solicitud procesada (SELECT … FOR UPDATE) y la de la candidata
/// (SELECT … FOR UPDATE SKIP LOCKED). Dos intentos simultáneos sobre la misma
/// solicitud quedan serializados: el segundo observa la solicitud ya procesada
/// y no crea una segunda partida. Una partida comparte la transacción vía
/// <see cref="CrearPartida"/>; si cualquier escritura falla se revierte todo.
/// </summary>
public sealed class EmparejarSolicitudes
{
    private readonly IEmparejamientoRepository _emparejamiento;
    private readonly CrearPartida _crearPartida;
    private readonly ITransaccionBaseDatos _transacciones;

    public EmparejarSolicitudes(
        IEmparejamientoRepository emparejamiento,
        CrearPartida crearPartida,
        ITransaccionBaseDatos transacciones)
    {
        _emparejamiento = emparejamiento;
        _crearPartida = crearPartida;
        _transacciones = transacciones;
    }

    /// <summary>
    /// Procesa la solicitud <paramref name="idSolicitud"/>. Puede invocarse
    /// sola (toma su propia transacción) o dentro de una transacción abierta
    /// por el llamador, que se reutiliza (ver <see cref="ITransaccionBaseDatos"/>).
    /// </summary>
    public async Task<Result<EmparejarSolicitudesResultado>> EjecutarAsync(
        int idSolicitud,
        CancellationToken ct = default)
    {
        return await _transacciones.EjecutarEnTransaccionAsync(async () =>
        {
            // Bloquea la propia solicitud: cualquier otro cruce simultáneo espera
            // aquí y observa el estado ya actualizado (Pendiente → Emparejada).
            var propia = await _emparejamiento.ObtenerSolicitudParaEmparejarAsync(idSolicitud, ct).ConfigureAwait(false);
            if (propia is null)
            {
                return Result.Failure<EmparejarSolicitudesResultado>(new(
                    ErrorCode.EmparejamientoNoEncontrado,
                    "La solicitud de emparejamiento no existe."));
            }

            if (propia.Estado != EstadoSolicitudEmparejamiento.Pendiente)
            {
                return Result.Failure<EmparejarSolicitudesResultado>(new(
                    ErrorCode.SolicitudYaAtendida,
                    "La solicitud ya fue atendida y no puede emparejarse."));
            }

            // Candidata compatible más antigua (menor FechaSolicitud, desempate Id).
            // SKIP LOCKED: si otra transacción la está consumiendo, se omite y se
            // declara "sin oponente disponible" en lugar de esperar o duplicar.
            var candidata = await _emparejamiento.BuscarSolicitudCompatiblePendienteAsync(
                idSolicitud,
                propia.IdUsuario,
                propia.IdTipoPartida,
                propia.IdModalidadPartida,
                propia.IdConfiguracionPartida,
                ct).ConfigureAwait(false);

            if (candidata is null)
            {
                return Result.Success(EmparejarSolicitudesResultado.SinOponente);
            }

            // Regla determinista documentada: quien solicitó primero juega con
            // blancas. Como propia es la solicitud recién cruzada (más nueva que
            // cualquier candidata), propia queda con negras.
            var colorDelUsuario = Color.Black;

            // Partida EnCurso + dos participantes, con reglas del motor Chess.Domain.
            // Corre dentro de esta misma transacción (la de CrearPartida se reutiliza).
            var partida = await _crearPartida.EjecutarAsync(new CrearPartidaCommand(
                IdUsuarioBlanco: candidata.IdUsuario,
                IdUsuarioNegro: propia.IdUsuario,
                IdTipoPartida: propia.IdTipoPartida,
                IdModalidadPartida: propia.IdModalidadPartida,
                IdConfiguracionPartida: propia.IdConfiguracionPartida,
                IdUsuarioCrea: propia.IdUsuario), ct).ConfigureAwait(false);

            if (partida.IsFailure)
            {
                return Result.Failure<EmparejarSolicitudesResultado>(partida.Error!.Value);
            }

            var idPartida = partida.Value!.IdPartida;
            var ahora = DateTime.UtcNow;

            await _emparejamiento.AgregarEmparejamientoAsync(new EmparejamientoNuevoDatos(
                propia.Id,
                candidata.Id,
                idPartida,
                propia.IdUsuario), ct).ConfigureAwait(false);

            await _emparejamiento.ActualizarSolicitudAsync(propia with
            {
                Estado = EstadoSolicitudEmparejamiento.Emparejada,
                FechaAtencion = ahora,
            }, ct).ConfigureAwait(false);

            await _emparejamiento.ActualizarSolicitudAsync(candidata with
            {
                Estado = EstadoSolicitudEmparejamiento.Emparejada,
                FechaAtencion = ahora,
            }, ct).ConfigureAwait(false);

            return Result.Success(new EmparejarSolicitudesResultado(
                true,
                idPartida,
                candidata.IdUsuario,
                colorDelUsuario));
        }, ct).ConfigureAwait(false);
    }
}