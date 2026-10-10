using Chess.Api.Auth;
using Chess.Api.Realtime;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Contracts;
using Chess.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

/// <summary>
/// Hub base del ajedrez. Requiere autenticación (JWT): la identidad de la
/// conexión proviene del token durante el handshake (véase Program.cs,
/// <c>OnMessageReceived</c> para el <c>access_token</c>), nunca de parámetros
/// que envíe el cliente.
///
/// Fase 12: flujo de partida (entrar a una partida del participante, mover con
/// validación en Chess.Application, notificación por grupo). Sin reglas de
/// negocio ni persistencia dentro del hub.
/// </summary>
[Authorize]
public sealed class ChessHub : Hub
{
    /// <summary>Ruta del endpoint de SignalR.</summary>
    public const string Ruta = "/hubs/chess";

    /// <summary>Convención de grupo por partida (válido para la fase real).</summary>
    public static string NombreGrupoPartida(int idPartida) => $"partida:{idPartida}";

    private readonly IRegistroConexionesActivas _registro;
    private readonly IAbortadorConexiones _abortador;
    private readonly IParticipacionEnPartida _participacion;
    private readonly RealizarMovimiento _realizarMovimiento;
    private readonly ObtenerEstadoPartida _obtenerEstado;
    private readonly AbandonarPartida _abandonarPartida;
    private readonly IGestorDesconexionesPartida _gestorDesconexiones;
    private readonly Chess.Application.Abstractions.Persistence.IPartidaRepository _partidas;

    public ChessHub(
        IRegistroConexionesActivas registro,
        IAbortadorConexiones abortador,
        IParticipacionEnPartida participacion,
        RealizarMovimiento realizarMovimiento,
        ObtenerEstadoPartida obtenerEstado,
        AbandonarPartida abandonarPartida,
        IGestorDesconexionesPartida gestorDesconexiones,
        Chess.Application.Abstractions.Persistence.IPartidaRepository partidas)
    {
        _registro = registro;
        _abortador = abortador;
        _participacion = participacion;
        _realizarMovimiento = realizarMovimiento;
        _obtenerEstado = obtenerEstado;
        _abandonarPartida = abandonarPartida;
        _gestorDesconexiones = gestorDesconexiones;
        _partidas = partidas;
    }

    public sealed record RespuestaPing(int IdUsuario, string ConnectionId, IReadOnlyList<string> Grupos);

    public sealed record RespuestaGrupo(bool Exito, string? Error, string? Grupo);

    public override async Task OnConnectedAsync()
    {
        // [Authorize] ya garantiza que el handshake trajo un JWT válido; el claim
        // "sub" es la identidad de la conexión (mismo origen que ICurrentUser).
        var idUsuario = Context.User!.ObtenerIdUsuario();
        if (idUsuario is null)
        {
            Context.Abort();
            return;
        }

        _registro.Agregar(idUsuario.Value, Context.ConnectionId, Context.User?.ObtenerJti());

        // Ronda U: publica cómo forzar el cierre de esta conexión para que la
        // revocación de sesión alcance a las conexiones ya establecidas (la
        // autenticación solo corre en el handshake).
        _abortador.Registrar(Context.ConnectionId, Context.Abort);

        await base.OnConnectedAsync().ConfigureAwait(false);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var idUsuario = Context.User?.ObtenerIdUsuario();
        var grupos = _registro.ObtenerGrupos(Context.ConnectionId).ToList();

        // Abandona en SignalR todos los grupos registrados para la conexión y
        // retira la conexión del registro en memoria.
        foreach (var grupo in grupos)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, grupo).ConfigureAwait(false);
        }

        _registro.Quitar(Context.ConnectionId);
        _abortador.Quitar(Context.ConnectionId);

        if (idUsuario is not null)
        {
            foreach (var grupo in grupos)
            {
                if (grupo.StartsWith("partida:", StringComparison.Ordinal)
                    && int.TryParse(grupo["partida:".Length..], out var idPartida))
                {
                    // Si el usuario ya no mantiene ninguna otra conexión activa en esta partida
                    if (!_registro.UsuarioTieneConexionEnGrupo(idUsuario.Value, grupo))
                    {
                        var partida = await _partidas.ObtenerPorIdAsync(idPartida).ConfigureAwait(false);
                        if (partida is { Estado: Chess.Application.Catalogos.EstadoPartida.EnCurso })
                        {
                            var participante = await _partidas.ObtenerParticipanteAsync(idPartida, idUsuario.Value).ConfigureAwait(false);
                            if (participante is not null)
                            {
                                var gracia = _gestorDesconexiones.GraciaSegundosPorDefecto;
                                _gestorDesconexiones.RegistrarDesconexion(idPartida, idUsuario.Value, TimeSpan.FromSeconds(gracia));

                                // Auditoría persistente de la desconexión (solo cuando la
                                // partida sigue en curso y era la última conexión del usuario).
                                await _partidas.AgregarEventoPartidaAsync(
                                    new Chess.Application.Abstractions.Persistence.EventoPartidaDatos(
                                        idPartida,
                                        idUsuario.Value,
                                        Chess.Application.Catalogos.TipoEventoPartida.JugadorDesconectado,
                                        $"Jugador {(participante.Color == Color.White ? "blanco" : "negro")} desconectado.",
                                        DateTime.UtcNow),
                                    CancellationToken.None)
                                    .ConfigureAwait(false);

                                var eventoDesc = new JugadorDesconectadoEvento(
                                    idPartida,
                                    idUsuario.Value,
                                    participante.Color.ToString(),
                                    gracia,
                                    DateTime.UtcNow);

                                await Clients.Group(grupo)
                                    .SendAsync("JugadorDesconectado", eventoDesc, CancellationToken.None)
                                    .ConfigureAwait(false);
                            }
                        }
                    }
                }
            }
        }

        await base.OnDisconnectedAsync(exception).ConfigureAwait(false);
    }

    /// <summary>
    /// Método mínimo para comprobar conexión e identidad: devuelve el id del
    /// usuario derivado exclusivamente del JWT más el ConnectionId y los grupos
    /// del proceso. Sin parámetros de cliente involucrados en la identidad.
    /// </summary>
    public RespuestaPing PingAsync()
    {
        var idUsuario = Context.User!.ObtenerIdUsuario()!;
        IReadOnlyList<string> grupos = _registro.ObtenerGrupos(Context.ConnectionId).ToArray();
        return new RespuestaPing(idUsuario.Value, Context.ConnectionId, grupos);
    }

    /// <summary>
    /// Asocia la conexión autenticada al grupo de una partida
    /// (<c>partida:{idPartida}</c>). Validación mínima antes de unir: el usuario
    /// debe ser participante de la partida. No permite unirse a grupos
    /// arbitrarios; la autorización completa de pertenencia se implementa con la
    /// partida en tiempo real.
    ///
    /// Nota: no se usa un parámetro <c>CancellationToken</c> porque el despacho
    /// de SignalR de esta configuración no admite ese parámetro junto con los
    /// argumentos del cliente (la invocación se rechaza sin ejecutar el método);
    /// la fase real podrá replantearlo con IHubContext fuera del hub.
    /// </summary>
    public async Task<RespuestaGrupo> UnirseAGrupoDePartidaAsync(int idPartida)
    {
        var idUsuario = Context.User!.ObtenerIdUsuario();
        if (idUsuario is null)
        {
            return new RespuestaGrupo(false, "Identidad no disponible.", null);
        }

        if (!await _participacion.UsuarioParticipaAsync(idUsuario.Value, idPartida, CancellationToken.None).ConfigureAwait(false))
        {
            return new RespuestaGrupo(false, "No eres participante de la partida.", null);
        }

        var grupo = NombreGrupoPartida(idPartida);
        _registro.AgregarAGrupo(Context.ConnectionId, grupo);
        await Groups.AddToGroupAsync(Context.ConnectionId, grupo, CancellationToken.None).ConfigureAwait(false);

        return new RespuestaGrupo(true, null, grupo);
    }

    /// <summary>
    /// Fase 12: entrar a una partida. Comprueba partida existente y participación
    /// (vía <see cref="ObtenerEstadoPartida"/>), añade la conexión al grupo
    /// <c>partida:{idPartida}</c> y devuelve el estado actual del motor (sin
    /// construirse desde el cliente).
    /// </summary>
    public async Task<RespuestaEntradaPartida> UnirseAPartidaAsync(int idPartida)
    {
        var idUsuario = Context.User!.ObtenerIdUsuario();
        if (idUsuario is null)
        {
            return new RespuestaEntradaPartida(false, "Identidad no disponible.", null);
        }

        var estado = await _obtenerEstado.EjecutarAsync(new ObtenerEstadoPartidaCommand(idPartida, idUsuario.Value)).ConfigureAwait(false);
        if (estado.IsFailure)
        {
            return new RespuestaEntradaPartida(false, estado.Error!.Value.Message, null);
        }

        var grupo = NombreGrupoPartida(idPartida);
        _registro.AgregarAGrupo(Context.ConnectionId, grupo);
        await Groups.AddToGroupAsync(Context.ConnectionId, grupo, CancellationToken.None).ConfigureAwait(false);

        if (_gestorDesconexiones.CancelarDesconexion(idPartida, idUsuario.Value))
        {
            var colorStr = estado.Value!.ColorDelUsuario?.ToString() ?? "White";
            var eventoRecon = new JugadorReconectadoEvento(
                idPartida,
                idUsuario.Value,
                colorStr,
                DateTime.UtcNow);

            await Clients.Group(grupo).SendAsync("JugadorReconectado", eventoRecon, CancellationToken.None).ConfigureAwait(false);
        }

        return new RespuestaEntradaPartida(true, null, PartidaEstadoRespuesta.Desde(estado.Value!));
    }

    /// <summary>
    /// Fase 12: aplica una jugada. El servidor determina el estado real: nunca
    /// se aceptan IdUsuario, bando, FEN o resultado en la petición; solo origen,
    /// destino (y promoción). Éxito → notifica al grupo <c>partida:{id}</c> y
    /// devuelve el evento; error de negocio → respuesta <c>Exito=false</c> sin
    /// evento. La transacción ya confirmó antes de notificar.
    /// </summary>
    public async Task<RespuestaMovimiento> RealizarMovimientoAsync(MoverPiezaSolicitud solicitud)
    {
        var idUsuario = Context.User!.ObtenerIdUsuario();
        if (idUsuario is null)
        {
            return new RespuestaMovimiento(false, "Identidad no disponible.", "UsuarioNoAutenticado", null);
        }

        if (solicitud.IdPartida <= 0 || string.IsNullOrWhiteSpace(solicitud.Origen) || string.IsNullOrWhiteSpace(solicitud.Destino))
        {
            return new RespuestaMovimiento(false, "La solicitud de movimiento está mal formada.", "MovimientoMalFormado", null);
        }

        PieceType? promocion = null;
        if (!string.IsNullOrWhiteSpace(solicitud.Promocion))
        {
            // Parseo tolerante de entrada ("queen", "Queen"…); si no es una pieza válida, error.
            var canonico = solicitud.Promocion!.Trim().ToLowerInvariant() switch
            {
                "q" or "queen" or "reina" => PieceType.Queen,
                "r" or "rook" or "torre" => PieceType.Rook,
                "b" or "bishop" or "alfil" => PieceType.Bishop,
                "n" or "knight" or "caballo" => PieceType.Knight,
                _ => (PieceType?)null,
            };
            if (canonico is null)
            {
                return new RespuestaMovimiento(false, "La pieza de promoción no es válida (queen/reina, rook/torre, bishop/alfil, knight/caballo).", "MovimientoMalFormado", null);
            }

            promocion = canonico;
        }

        var resultado = await _realizarMovimiento.EjecutarAsync(
            new RealizarMovimientoCommand(solicitud.IdPartida, idUsuario.Value, solicitud.Origen, solicitud.Destino, promocion)).ConfigureAwait(false);

        if (resultado.IsFailure)
        {
            return new RespuestaMovimiento(false, resultado.Error!.Value.Message, resultado.Error!.Value.Code.ToString(), null);
        }

        var dto = resultado.Value!.PartidaEstado;
        var aplicado = resultado.Value!.MovimientoAplicado;

        if (aplicado is null)
        {
            // Protocolo Fase 13: el clock de la partida expiró — la "jugada" en
            // cuestión no se aplicó; la propia partida acabó de forma atómica
            // dentro del caso de uso y lo comunica el grupo fuera de respuesta:
            if (dto.Motivo is Chess.Application.Catalogos.MotivoFinalizacionPartida.TiempoAgotado)
            {
                var eventoAgotado = new RelojAgotadoEvento(
                    dto.IdPartida,
                    dto.Estado.ToString(),
                    dto.Resultado?.ToString(),
                    dto.Motivo?.ToString(),
                    ColorQuePerdioTiempo(dto.Resultado),
                    dto.Fen,
                    DateTime.UtcNow);

                await Clients.Group(NombreGrupoPartida(dto.IdPartida))
                    .SendAsync("RelojAgotado", eventoAgotado, CancellationToken.None)
                    .ConfigureAwait(false);

                if (dto.Reloj is not null)
                {
                    var eventoRelojEst = new EstadoRelojActualizadoEvento(
                        dto.IdPartida,
                        dto.Reloj.TiempoBlancoRestante,
                        dto.Reloj.TiempoNegroRestante,
                        dto.Reloj.ColorActivo,
                        dto.Estado.ToString(),
                        dto.Resultado?.ToString(),
                        dto.Reloj.FechaServidor);

                    await Clients.Group(NombreGrupoPartida(dto.IdPartida))
                        .SendAsync("EstadoRelojActualizado", eventoRelojEst, CancellationToken.None)
                        .ConfigureAwait(false);
                }

                return new RespuestaMovimiento(false, "El tiempo del jugador activo se agotó: la partida terminó.", "TiempoAgotado", null);
            }

            // Sin jugada y sin timeout: caso de negocio inesperado.
            return new RespuestaMovimiento(false, "La partida no admitió la jugada.", "SinMovimiento", null);
        }

        var evento = new MovimientoAplicadoEvento(
            IdPartida: dto.IdPartida,
            Numero: aplicado.Numero,
            Notacion: aplicado.Notacion,
            IdUsuario: idUsuario.Value,
            Color: aplicado.Color.ToString(),
            Fen: dto.Fen,
            Estado: dto.Estado.ToString(),
            Resultado: dto.Resultado?.ToString(),
            MotivoFinalizacion: dto.Motivo?.ToString(),
            Turno: dto.Turno.ToString(),
            EsJaque: dto.EsJaque,
            MovimientosLegales: dto.MovimientosLegales);

        // Solo después de confirmar la transacción PostgreSQL se notifica al grupo.
        var grupo = NombreGrupoPartida(dto.IdPartida);
        await Clients.Group(grupo).SendAsync("MovimientoAplicado", evento, CancellationToken.None).ConfigureAwait(false);

        EstadoRelojActualizadoEvento? eventoReloj = null;
        if (dto.Reloj is not null)
        {
            eventoReloj = new EstadoRelojActualizadoEvento(
                dto.IdPartida,
                dto.Reloj.TiempoBlancoRestante,
                dto.Reloj.TiempoNegroRestante,
                dto.Reloj.ColorActivo,
                dto.Estado.ToString(),
                dto.Resultado?.ToString(),
                dto.Reloj.FechaServidor);

            await Clients.Group(grupo).SendAsync("EstadoRelojActualizado", eventoReloj, CancellationToken.None).ConfigureAwait(false);
        }

        return new RespuestaMovimiento(true, null, null, evento);
    }

    /// <summary>
    /// Fase 14: abandono voluntario de la partida. El usuario autenticado por JWT
    /// abandona la partida, otorgando la victoria a su oponente. Se finaliza de forma
    /// transaccional, se detiene el reloj y se notifica al grupo.
    /// </summary>
    public async Task<RespuestaAbandono> AbandonarPartidaAsync(int idPartida)
    {
        var idUsuario = Context.User!.ObtenerIdUsuario();
        if (idUsuario is null)
        {
            return new RespuestaAbandono(false, "Identidad no disponible.", "UsuarioNoAutenticado");
        }

        var resultado = await _abandonarPartida.EjecutarAsync(
            new AbandonarPartidaCommand(idPartida, idUsuario.Value)).ConfigureAwait(false);

        if (resultado.IsFailure)
        {
            return new RespuestaAbandono(false, resultado.Error!.Value.Message, resultado.Error!.Value.Code.ToString());
        }

        var dto = resultado.Value!;
        _gestorDesconexiones.CancelarDesconexion(idPartida, idUsuario.Value);

        var colorGanador = dto.Resultado == Chess.Application.Catalogos.ResultadoPartida.VictoriaBlancas
            ? "White"
            : dto.Resultado == Chess.Application.Catalogos.ResultadoPartida.VictoriaNegras
                ? "Black"
                : null;

        var evento = new PartidaFinalizadaEvento(
            dto.IdPartida,
            dto.Estado.ToString(),
            dto.Resultado?.ToString(),
            dto.Motivo?.ToString(),
            colorGanador,
            idUsuario.Value,
            DateTime.UtcNow);

        var grupo = NombreGrupoPartida(dto.IdPartida);
        await Clients.Group(grupo).SendAsync("PartidaFinalizada", evento, CancellationToken.None).ConfigureAwait(false);
        await Clients.Group(grupo).SendAsync("PartidaAbandonada", evento, CancellationToken.None).ConfigureAwait(false);

        if (dto.Reloj is not null)
        {
            var eventoReloj = new EstadoRelojActualizadoEvento(
                dto.IdPartida,
                dto.Reloj.TiempoBlancoRestante,
                dto.Reloj.TiempoNegroRestante,
                dto.Reloj.ColorActivo,
                dto.Estado.ToString(),
                dto.Resultado?.ToString(),
                dto.Reloj.FechaServidor);

            await Clients.Group(grupo).SendAsync("EstadoRelojActualizado", eventoReloj, CancellationToken.None).ConfigureAwait(false);
        }

        return new RespuestaAbandono(true, null, null);
    }

    // ── Contratos expuestos al cliente SignalR (Fase 12, 13, 14) ─────────

    public sealed record MoverPiezaSolicitud(int IdPartida, string Origen, string Destino, string? Promocion = null);

    public sealed record RespuestaEntradaPartida(bool Exito, string? Error, PartidaEstadoRespuesta? Estado);

    public sealed record RespuestaMovimiento(bool Exito, string? Error, string? CodigoError, MovimientoAplicadoEvento? Evento);

    public sealed record RespuestaAbandono(bool Exito, string? Error, string? CodigoError);

    /// <summary>Evento estable que reciben los clientes del grupo <c>partida:{id}</c>.</summary>
    public sealed record MovimientoAplicadoEvento(
        int IdPartida,
        int Numero,
        string Notacion,
        int IdUsuario,
        string Color,
        string Fen,
        string Estado,
        string? Resultado,
        string? MotivoFinalizacion,
        string Turno,
        bool EsJaque,
        IReadOnlyList<string> MovimientosLegales);

    /// <summary>Estado del reloj al momento de un cambio (movimiento/timeout).</summary>
    public sealed record EstadoRelojActualizadoEvento(
        int IdPartida,
        int TiempoBlancoRestante,
        int TiempoNegroRestante,
        string? ColorActivo,
        string Estado,
        string? Resultado,
        DateTime FechaServidor);

    /// <summary>La partida terminó por agotamiento del tiempo del bando <see cref="ColorPerdedorPorTiempo"/>.</summary>
    public sealed record RelojAgotadoEvento(
        int IdPartida,
        string Estado,
        string? Resultado,
        string? MotivoFinalizacion,
        string ColorPerdedorPorTiempo,
        string Fen,
        DateTime FechaServidor);

    /// <summary>Notificación de partida finalizada (abandono voluntario o desconexión).</summary>
    public sealed record PartidaFinalizadaEvento(
        int IdPartida,
        string Estado,
        string? Resultado,
        string? MotivoFinalizacion,
        string? ColorGanador,
        int IdUsuarioAbandono,
        DateTime FechaServidor);

    /// <summary>Notificación de que un participante perdió sus conexiones activas para la partida.</summary>
    public sealed record JugadorDesconectadoEvento(
        int IdPartida,
        int IdUsuario,
        string Color,
        int SegundosGracia,
        DateTime FechaServidor);

    /// <summary>Notificación de que un participante se reconectó dentro del período de gracia.</summary>
    public sealed record JugadorReconectadoEvento(
        int IdPartida,
        int IdUsuario,
        string Color,
        DateTime FechaServidor);

    /// <summary>Util: bando cuyo tiempo se agotó derivada del resultado.</summary>
    public static string ColorQuePerdioTiempo(Chess.Application.Catalogos.ResultadoPartida? resultado) =>
        resultado == Chess.Application.Catalogos.ResultadoPartida.VictoriaBlancas
            ? "Black"
            : resultado == Chess.Application.Catalogos.ResultadoPartida.VictoriaNegras
                ? "White"
                : "N/A";
}

/// <summary>
/// Estado de partida en cliente: enums como cadenas (igual que la Fase 10),
/// sin entidades EF. Construida desde el mismo <see cref="PartidaEstadoDto"/>
/// del caso de uso, solo reorganiza, con reloj si existe.
/// </summary>
public sealed record PartidaEstadoRespuesta(
    int IdPartida,
    string Codigo,
    string Estado,
    string? Resultado,
    string? MotivoFinalizacion,
    string? ColorDelUsuario,
    string Turno,
    string Fen,
    int HalfmoveClock,
    int FullmoveNumber,
    bool EsJaque,
    bool Terminada,
    IReadOnlyList<string> MovimientosLegales,
    EstadoRelojRespuesta? Reloj = null)
{
    public static PartidaEstadoRespuesta Desde(PartidaEstadoDto dto) =>
        new(
            dto.IdPartida,
            dto.Codigo,
            dto.Estado.ToString(),
            dto.Resultado?.ToString(),
            dto.Motivo?.ToString(),
            dto.ColorDelUsuario?.ToString(),
            dto.Turno.ToString(),
            dto.Fen,
            dto.HalfmoveClock,
            dto.FullmoveNumber,
            dto.EsJaque,
            dto.Terminada,
            dto.MovimientosLegales,
            dto.Reloj is null
                ? null
                : new EstadoRelojRespuesta(
                    dto.Reloj.TiempoBlancoRestante,
                    dto.Reloj.TiempoNegroRestante,
                    dto.Reloj.ColorActivo,
                    dto.Reloj.FechaServidor));
}

/// <summary>Estado del reloj proyectado para el cliente.</summary>
public sealed record EstadoRelojRespuesta(
    int TiempoBlancoRestante,
    int TiempoNegroRestante,
    string? ColorActivo,
    DateTime FechaServidor);
