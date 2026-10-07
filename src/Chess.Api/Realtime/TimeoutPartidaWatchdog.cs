using Chess.Api.Hubs;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Api.Realtime;

/// <summary>
/// Detección de finalizaciones sin depender de que un jugador mande un mensaje:
/// cada ~1s hace dos barridos.
///
/// 1. Tiempo (Fase 13): recorre las partidas EnCurso y, si el reloj del bando
///    activo ya se agotó desde el último evento de reloj, llama al caso de uso
///    <see cref="FinalizarPartidaPorTiempo"/> (transaccional, con bloqueo de
///    fila sobre la partida) y, si se efectivamente finaliza, notifica al grupo.
/// 2. Desconexiones expiradas (Fase 14): consulta <see cref="IGestorDesconexionesPartida"/>
///    y finaliza con <see cref="FinalizarPartidaPorDesconexion"/> las desconexiones
///    cuyo período de gracia ya venció. Si la partida ya terminó (por tiempo,
///    abandono, mate o reconexión), el resultado no es un error: se retira la
///    desconexión pendiente y NO se notifica de nuevo. Cuando ambos jugadores
///    están desconectados, el orden de procesamiento es determinista por
///    FechaLimite (y partida/usuario como desempate): pierde el primero que
///    expira.
///
/// No es la única fuente de finalización: movimientos/consultas/abandono usan
/// los mismos casos de uso y el mismo bloqueo de fila, así que no hay doble
/// finalización. Un fallo en una partida se registra y el barrido continúa.
/// </summary>
public sealed class TimeoutPartidaWatchdog : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<ChessHub> _hub;
    private readonly IGestorDesconexionesPartida _gestorDesconexiones;
    private readonly ILogger<TimeoutPartidaWatchdog> _logger;

    public TimeoutPartidaWatchdog(
        IServiceScopeFactory scopes,
        IHubContext<ChessHub> hub,
        IGestorDesconexionesPartida gestorDesconexiones,
        ILogger<TimeoutPartidaWatchdog> logger)
    {
        _scopes = scopes;
        _hub = hub;
        _gestorDesconexiones = gestorDesconexiones;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Cierre limpio del host.
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "TimeoutPartidaWatchdog: fallo en una pasada.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // apagado
            }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var partidas = scope.ServiceProvider.GetRequiredService<Chess.Application.Abstractions.Persistence.IPartidaRepository>();
        var ids = await partidas.ObtenerIdsEnCursoAsync(ct).ConfigureAwait(false);

        foreach (var id in ids)
        {
            using var alcanceUno = _scopes.CreateScope();
            var finalizador = alcanceUno.ServiceProvider.GetRequiredService<FinalizarPartidaPorTiempo>();
            var resultado = await finalizador.EjecutarAsync(id, ct).ConfigureAwait(false);

            if (resultado.IsSuccess)
            {
                var estado = resultado.Value!;
                var evento = new ChessHub.RelojAgotadoEvento(
                    estado.IdPartida,
                    estado.Estado.ToString(),
                    estado.Resultado?.ToString(),
                    estado.Motivo?.ToString(),
                    ChessHub.ColorQuePerdioTiempo(estado.Resultado),
                    estado.Fen,
                    DateTime.UtcNow);

                await _hub.Clients.Group(ChessHub.NombreGrupoPartida(estado.IdPartida))
                    .SendAsync("RelojAgotado", evento, ct)
                    .ConfigureAwait(false);

                if (estado.Reloj is not null)
                {
                    var eventoRelojEst = new ChessHub.EstadoRelojActualizadoEvento(
                        estado.IdPartida,
                        estado.Reloj.TiempoBlancoRestante,
                        estado.Reloj.TiempoNegroRestante,
                        estado.Reloj.ColorActivo,
                        estado.Estado.ToString(),
                        estado.Resultado?.ToString(),
                        estado.Reloj.FechaServidor);

                    await _hub.Clients.Group(ChessHub.NombreGrupoPartida(estado.IdPartida))
                        .SendAsync("EstadoRelojActualizado", eventoRelojEst, ct)
                        .ConfigureAwait(false);
                }
            }
        }

        await ProcesarDesconexionesExpiradasAsync(ct).ConfigureAwait(false);
    }

    private async Task ProcesarDesconexionesExpiradasAsync(CancellationToken ct)
    {
        var expiradas = _gestorDesconexiones.ObtenerDesconexionesExpiradas(DateTime.UtcNow);
        if (expiradas.Count == 0)
        {
            return;
        }

        // Orden determinista: primero el que expira antes; desempates por
        // partida y usuario para que el resultado no dependa del orden del
        // diccionario (relevante cuando los dos jugadores están desconectados).
        foreach (var desconexion in expiradas
                     .OrderBy(d => d.FechaLimite)
                     .ThenBy(d => d.IdPartida)
                     .ThenBy(d => d.IdUsuario))
        {
            try
            {
                using var alcance = _scopes.CreateScope();
                var finalizador = alcance.ServiceProvider
                    .GetRequiredService<FinalizarPartidaPorDesconexion>();
                var resultado = await finalizador.EjecutarAsync(
                        new FinalizarPartidaPorDesconexionCommand(
                            desconexion.IdPartida,
                            desconexion.IdUsuario),
                        ct)
                    .ConfigureAwait(false);

                // Resultado manejado (éxito o partida ya terminada/inexistente):
                // la desconexión pendiente ya no aplica y se retira.
                _gestorDesconexiones.RemoverDesconexion(desconexion.IdPartida, desconexion.IdUsuario);

                if (resultado.IsSuccess)
                {
                    await NotificarFinalizacionPorDesconexionAsync(resultado.Value!, desconexion.IdUsuario, ct)
                        .ConfigureAwait(false);
                }
                else
                {
                    _logger.LogInformation(
                        "Watchdog: desconexión de la partida {IdPartida} (usuario {IdUsuario}) sin efecto: {Motivo}",
                        desconexion.IdPartida,
                        desconexion.IdUsuario,
                        resultado.Error!.Value.Message);
                }
            }
            catch (Exception ex)
            {
                // No se retira la desconexión: se reintenta en la siguiente
                // pasada. Un fallo nunca tumba el ciclo del watchdog.
                _logger.LogError(ex,
                    "Watchdog: no se pudo finalizar por desconexión la partida {IdPartida} (usuario {IdUsuario}).",
                    desconexion.IdPartida,
                    desconexion.IdUsuario);
            }
        }
    }

    private async Task NotificarFinalizacionPorDesconexionAsync(
        Chess.Application.Contracts.PartidaEstadoDto estado,
        int idUsuarioDesconectado,
        CancellationToken ct)
    {
        var colorGanador = estado.Resultado == ResultadoPartida.VictoriaBlancas
            ? "White"
            : estado.Resultado == ResultadoPartida.VictoriaNegras
                ? "Black"
                : null;

        var evento = new ChessHub.PartidaFinalizadaEvento(
            estado.IdPartida,
            estado.Estado.ToString(),
            estado.Resultado?.ToString(),
            estado.Motivo?.ToString(),
            colorGanador,
            idUsuarioDesconectado,
            DateTime.UtcNow);

        await _hub.Clients.Group(ChessHub.NombreGrupoPartida(estado.IdPartida))
            .SendAsync("PartidaFinalizada", evento, ct)
            .ConfigureAwait(false);

        if (estado.Reloj is not null)
        {
            var eventoReloj = new ChessHub.EstadoRelojActualizadoEvento(
                estado.IdPartida,
                estado.Reloj.TiempoBlancoRestante,
                estado.Reloj.TiempoNegroRestante,
                estado.Reloj.ColorActivo,
                estado.Estado.ToString(),
                estado.Resultado?.ToString(),
                estado.Reloj.FechaServidor);

            await _hub.Clients.Group(ChessHub.NombreGrupoPartida(estado.IdPartida))
                .SendAsync("EstadoRelojActualizado", eventoReloj, ct)
                .ConfigureAwait(false);
        }
    }

    // Compartido con el hub: derivar el bando cuyo tiempo se agotó del resultado.
}