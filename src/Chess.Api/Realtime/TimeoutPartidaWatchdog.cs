using Chess.Api.Hubs;
using Chess.Application.CasosDeUso.Partidas;
using Chess.Application.Catalogos;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Api.Realtime;

/// <summary>
/// Detección de finalizaciones por tiempo sin depender de que un jugador
/// mande un mensaje: cada ~1s recorre las partidas EnCurso y, si el reloj del
/// bando activo ya se agotó desde el último evento de reloj, llama al caso de
/// uso <see cref="FinalizarPartidaPorTiempo"/> (transaccional, con bloqueo de
/// fila sobre la partida) y, si se efectivamente finaliza, notifica al grupo.
/// No es la única fuente del tiempo: los movimientos/consultas también evalúan
/// y finalizan (mismo caso de uso, mismo lock), así que no hay doble
/// finalización. Los errores se registran y el barrido continúa.
/// </summary>
public sealed class TimeoutPartidaWatchdog : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHubContext<ChessHub> _hub;
    private readonly ILogger<TimeoutPartidaWatchdog> _logger;

    public TimeoutPartidaWatchdog(
        IServiceScopeFactory scopes,
        IHubContext<ChessHub> hub,
        ILogger<TimeoutPartidaWatchdog> logger)
    {
        _scopes = scopes;
        _hub = hub;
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
    }

    // Compartido con el hub: derivar el bando cuyo tiempo se agotó del resultado.
}