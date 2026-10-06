using Chess.Api.Auth;
using Chess.Api.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

/// <summary>
/// Hub base del ajedrez. Requiere autenticación (JWT): la identidad de la
/// conexión proviene del token durante el handshake (véase Program.cs,
/// <c>OnMessageReceived</c> para el <c>access_token</c>), nunca de parámetros
/// que envíe el cliente.
///
/// Fase 11: solo infraestructura. No contiene reglas de negocio ni lógica de
/// partida; esas viven en Chess.Application (casos de uso) y Chess.Domain.
/// </summary>
[Authorize]
public sealed class ChessHub : Hub
{
    /// <summary>Ruta del endpoint de SignalR.</summary>
    public const string Ruta = "/hubs/chess";

    /// <summary>Convención de grupo por partida (válido para la fase real).</summary>
    public static string NombreGrupoPartida(int idPartida) => $"partida:{idPartida}";

    private readonly IRegistroConexionesActivas _registro;
    private readonly IParticipacionEnPartida _participacion;

    public ChessHub(IRegistroConexionesActivas registro, IParticipacionEnPartida participacion)
    {
        _registro = registro;
        _participacion = participacion;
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

        _registro.Agregar(idUsuario.Value, Context.ConnectionId);
        await base.OnConnectedAsync().ConfigureAwait(false);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // Abandona en SignalR todos los grupos registrados para la conexión y
        // retira la conexión del registro en memoria.
        foreach (var grupo in _registro.ObtenerGrupos(Context.ConnectionId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, grupo).ConfigureAwait(false);
        }

        _registro.Quitar(Context.ConnectionId);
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
}