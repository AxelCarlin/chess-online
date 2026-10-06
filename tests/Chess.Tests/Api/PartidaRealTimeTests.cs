using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Chess.Api.Hubs;
using Chess.Api.Realtime;
using Chess.Domain;
using Chess.Infrastructure.Persistence;
using Chess.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Api;

/// <summary>
/// Partida en tiempo real (Fase 12): lo mismo que SignalRConexionTests pero
/// para el flujo de juego. Cliente oficial con transporte LongPolling sobre el
/// TestServer; la misma identidad (token) alimenta al hub.
/// </summary>
[Collection("Postgres")]
public sealed class PartidaRealTimeTests : IClassFixture<ApiPruebaFactory>
{
    private const string PrefijoCorreos = "it-api-partida-";

    private const string DespuesE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";

    private readonly ApiPruebaFactory _fabrica;

    public PartidaRealTimeTests(ApiPruebaFactory fabrica) => _fabrica = fabrica;

    // ── DTO locales reflejando los contratos del hub (Fase 12) ──────────

    public sealed record EstadoRespuesta(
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
        bool Terminada);

    public sealed record EntradaPartida(bool Exito, string? Error, EstadoRespuesta? Estado);

    public sealed record RespuestaMovimiento(bool Exito, string? Error, string? CodigoError, EventoMovimiento? Evento);

    public sealed record EventoMovimiento(
        int IdPartida,
        int Numero,
        string Notacion,
        int IdUsuario,
        string Color,
        string Fen,
        string Estado,
        string? Resultado,
        string? MotivoFinalizacion,
        string Turno);

    private static string CorreoUnico() => $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev";

    private static readonly JsonSerializerOptions JsonOpcionesWeb = new(JsonSerializerDefaults.Web);

    private static object DatosRegistro(string correo) =>
        new { nombre = "Ana", correo, contrasena = "clave-#Segura1" };

    private static async Task<(int id, string token)> RegistrarYAutenticarAsync(HttpClient cliente, string correo)
    {
        await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
        var login = await cliente.PostAsJsonAsync("/api/auth/login", new { correo, contrasena = "clave-#Segura1" });
        var cuerpo = await login.Content.ReadFromJsonAsync<JsonElement>();
        return (cuerpo.GetProperty("usuario").GetProperty("id").GetInt32(),
            cuerpo.GetProperty("token").GetString()!);
    }

    private HubConnection CrearConexion(string token)
    {
        var baseUri = _fabrica.Server.BaseAddress.ToString().TrimEnd('/');
        return new HubConnectionBuilder()
            .WithUrl(baseUri + ChessHub.Ruta, opciones =>
            {
                opciones.Transports = HttpTransportType.LongPolling;
                opciones.HttpMessageHandlerFactory = _ => _fabrica.Server.CreateHandler();
                opciones.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
    }

    private IRegistroConexionesActivas ResolverRegistro() =>
        _fabrica.Services.GetRequiredService<IRegistroConexionesActivas>();

    private static async Task EsperarHastaAsync(Func<bool> condicion, TimeSpan? tiempo = null)
    {
        var limite = DateTime.UtcNow + (tiempo ?? TimeSpan.FromSeconds(3));
        while (DateTime.UtcNow < limite)
        {
            if (condicion())
                return;
            await Task.Delay(50);
        }

        throw new TimeoutException("La condición no se cumplió a tiempo.");
    }

    /// <summary>Crea partida real A↔B con A blancas (A solicita primero en matchmaking).</summary>
    private async Task<(int idPartida, List<int> idsSolicitudes, int idConfig)>
        CrearPartidaAsync(HttpClient cliente, string tokenA, string tokenB)
    {
        var idConfig = await CrearConfiguracionAsync();
        var cuerpo = new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig };

        var respA = await cliente.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/matchmaking/request")
        {
            Content = JsonContent.Create(cuerpo),
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", tokenA) },
        });
        var idSolicitudA = (await respA.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();

        var respB = await cliente.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/matchmaking/request")
        {
            Content = JsonContent.Create(cuerpo),
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", tokenB) },
        });
        var cuerpoB = await respB.Content.ReadFromJsonAsync<JsonElement>();
        var idSolicitudB = cuerpoB.GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();
        var idPartida = cuerpoB.GetProperty("emparejamiento").GetProperty("idPartida").GetInt32();

        return (idPartida, [idSolicitudA, idSolicitudB], idConfig);
    }

    private async Task<int> CrearConfiguracionAsync()
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        return await PruebasDatos.CrearConfiguracionAsync(db);
    }

    private async Task LimpiarAsync(int? idPartida, IReadOnlyCollection<string> correos, IEnumerable<int> idsSolicitudes, IEnumerable<int> idsConfiguraciones)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idsUsuarios = await db.Usuarios.Where(u => correos.Contains(u.Correo)).Select(u => u.Id).ToListAsync();
        await PruebasDatos.LimpiarAsync(db, idPartida, idsSolicitudes, idsUsuarios, idsConfiguraciones);
    }

    private async Task<HubConnection> ConectarYEntrarAsync(string token, int idPartida)
    {
        var conexion = CrearConexion(token);
        await conexion.StartAsync();
        return conexion;
    }

    // ------------------------------------------------------------------

    [Fact]
    public async Task Entrar_a_una_partida_devuelve_estado_inicial()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        int? idPartida = null;
        List<int> solicitudes = [];
        int config = 0;
        var conexiones = new List<HubConnection>();
        try
        {
            var (idA, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (_, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            (idPartida, solicitudes, config) = await CrearPartidaAsync(cliente, tokenA, tokenB);

            var cA = await ConectarYEntrarAsync(tokenA, idPartida.Value);
            conexiones.Add(cA);
            var respuesta = await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            Assert.True(respuesta.Exito);
            Assert.Null(respuesta.Error);
            var estado = Assert.IsType<EstadoRespuesta>(respuesta.Estado);
            Assert.Equal("EnCurso", estado.Estado);
            Assert.Equal(Fen.Initial, estado.Fen);
            Assert.Equal("White", estado.ColorDelUsuario);
            Assert.Equal("White", estado.Turno);
            Assert.False(estado.Terminada);
            Assert.Equal(idPartida, estado.IdPartida);

            // El grupo en memoria registra que la conexión entró.
            Assert.Contains(ChessHub.NombreGrupoPartida(idPartida.Value), ResolverRegistro().ObtenerGrupos(cA.ConnectionId!));
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task No_participante_no_puede_entrar_ni_mover()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        var correoC = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        int? idPartida = null;
        List<int> solicitudes = [];
        int config = 0;
        var conexiones = new List<HubConnection>();
        try
        {
            var (_, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (_, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            var (_, tokenC) = await RegistrarYAutenticarAsync(cliente, correoC);
            (idPartida, solicitudes, config) = await CrearPartidaAsync(cliente, tokenA, tokenB);

            var cC = await ConectarYEntrarAsync(tokenC, idPartida.Value);
            conexiones.Add(cC);

            var entra = await cC.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            Assert.False(entra.Exito);
            Assert.Contains("no participa", entra.Error!, StringComparison.OrdinalIgnoreCase);

            // Tampoco puede atribuirse un movimiento: la autorización ignora que la conexión intente forzarlo.
            var mueve = await cC.InvokeAsync<RespuestaMovimiento>("RealizarMovimientoAsync",
                new { idPartida = idPartida.Value, origen = "e2", destino = "e4", promocion = (string?)null });
            Assert.False(mueve.Exito);
            Assert.Equal("UsuarioNoParticipante", mueve.CodigoError);
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            await LimpiarAsync(idPartida, [correoA, correoB, correoC], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Movimiento_valido_emite_evento_y_oponente_lo_recibe()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        int? idPartida = null;
        List<int> solicitudes = [];
        int config = 0;
        var conexiones = new List<HubConnection>();
        try
        {
            var (idA, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (idB, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            (idPartida, solicitudes, config) = await CrearPartidaAsync(cliente, tokenA, tokenB);

            var cA = await ConectarYEntrarAsync(tokenA, idPartida.Value);
            var cB = await ConectarYEntrarAsync(tokenB, idPartida.Value);
            conexiones.AddRange([cA, cB]);

            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            var eventoB = new TaskCompletionSource<EventoMovimiento>();
            cB.On<JsonElement>("MovimientoAplicado", j =>
                eventoB.TrySetResult(j.Deserialize<EventoMovimiento>(JsonOpcionesWeb)!));

            var respA = await cA.InvokeAsync<RespuestaMovimiento>("RealizarMovimientoAsync",
                new { idPartida = idPartida.Value, origen = "e2", destino = "e4", promocion = (string?)null });

            Assert.True(respA.Exito);
            Assert.Null(respA.Error);
            Assert.NotNull(respA.Evento);
            Assert.Equal(1, respA.Evento!.Numero);
            Assert.Equal("e2e4", respA.Evento!.Notacion);
            Assert.Equal(idA, respA.Evento!.IdUsuario);
            Assert.Equal("White", respA.Evento!.Color);
            Assert.Equal(DespuesE4, respA.Evento!.Fen);
            Assert.Equal("EnCurso", respA.Evento!.Estado);
            Assert.Equal("Black", respA.Evento!.Turno);

            var recibido = await eventoB.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(1, recibido.Numero);
            Assert.Equal("e2e4", recibido.Notacion);
            Assert.Equal(idA, recibido.IdUsuario);
            Assert.Equal(DespuesE4, recibido.Fen);

            // El movimiento quedó persistido con el numero y casillas correctas.
            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persistido = Assert.Single(await db.Movimientos.Where(m => m.IdPartida == idPartida).ToListAsync());
            Assert.Equal(1, persistido.Numero);
            Assert.Equal(idA, persistido.IdUsuario);
            Assert.Equal(DespuesE4, persistido.FEN);
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Movimiento_ilegal_y_fuera_de_turno_no_emiten_evento()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        int? idPartida = null;
        List<int> solicitudes = [];
        int config = 0;
        var conexiones = new List<HubConnection>();
        try
        {
            var (_, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (_, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            (idPartida, solicitudes, config) = await CrearPartidaAsync(cliente, tokenA, tokenB);

            var cA = await ConectarYEntrarAsync(tokenA, idPartida.Value);
            var cB = await ConectarYEntrarAsync(tokenB, idPartida.Value);
            conexiones.AddRange([cA, cB]);

            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            var eventoB = new TaskCompletionSource<EventoMovimiento>();
            cB.On<JsonElement>("MovimientoAplicado", j => eventoB.TrySetResult(j.Deserialize<EventoMovimiento>(JsonOpcionesWeb)!));

            // A intenta mover con la pieza del rival (ilegal y fuera de turno).
            var inválido = await cA.InvokeAsync<RespuestaMovimiento>("RealizarMovimientoAsync",
                new { idPartida = idPartida.Value, origen = "e7", destino = "e5", promocion = (string?)null });
            Assert.False(inválido.Exito);
            Assert.Equal("MovimientoIlegal", inválido.CodigoError);

            // B mueve fuera de turno (aún toca blancas).
            var fueraTurno = await cB.InvokeAsync<RespuestaMovimiento>("RealizarMovimientoAsync",
                new { idPartida = idPartida.Value, origen = "e7", destino = "e5", promocion = (string?)null });
            Assert.False(fueraTurno.Exito);
            Assert.Equal("TurnoIncorrecto", fueraTurno.CodigoError);

            var confirmacion = await Task.WhenAny(eventoB.Task, Task.Delay(600));
            Assert.False(eventoB.Task.IsCompleted, "No debe emitirse MovimientoAplicado ante movimientos rechazados.");
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Identidad_del_movimiento_sale_del_token_aun_forcando_id_usuario()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        int? idPartida = null;
        List<int> solicitudes = [];
        int config = 0;
        var conexiones = new List<HubConnection>();
        try
        {
            var (idA, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (idB, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            (idPartida, solicitudes, config) = await CrearPartidaAsync(cliente, tokenA, tokenB);

            var cA = await ConectarYEntrarAsync(tokenA, idPartida.Value);
            conexiones.Add(cA);
            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            // El cliente envía un IdUsuario ajeno en el body: lo ignora el contrato.
            var respA = await cA.InvokeAsync<RespuestaMovimiento>("RealizarMovimientoAsync",
                new { idPartida = idPartida.Value, origen = "e2", destino = "e4", promocion = (string?)null, idUsuario = idB });

            Assert.True(respA.Exito);
            Assert.Equal(idA, respA.Evento!.IdUsuario);

            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persistido = Assert.Single(await db.Movimientos.Where(m => m.IdPartida == idPartida).ToListAsync());
            Assert.Equal(idA, persistido.IdUsuario);
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Dos_invocaciones_simutaneas_del_mismo_jugador_no_duplican()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        int? idPartida = null;
        List<int> solicitudes = [];
        int config = 0;
        var conexiones = new List<HubConnection>();
        try
        {
            var (_, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (_, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);
            (idPartida, solicitudes, config) = await CrearPartidaAsync(cliente, tokenA, tokenB);

            // A abre DOS conexiones (dos pestañas) y envía el mismo movimiento
            // desde ambas: el servidor serializa con la fila bloqueada de Partida
            // y sobrevive un solo movimiento.
            var cA1 = await ConectarYEntrarAsync(tokenA, idPartida.Value);
            var cA2 = await ConectarYEntrarAsync(tokenA, idPartida.Value);
            conexiones.AddRange([cA1, cA2]);
            await cA1.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cA2.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            var r1 = cA1.InvokeAsync<RespuestaMovimiento>("RealizarMovimientoAsync",
                new { idPartida = idPartida.Value, origen = "e2", destino = "e4", promocion = (string?)null });
            var r2 = cA2.InvokeAsync<RespuestaMovimiento>("RealizarMovimientoAsync",
                new { idPartida = idPartida.Value, origen = "e2", destino = "e4", promocion = (string?)null });
            var resultados = await Task.WhenAll(r1, r2);

            Assert.Single(resultados, r => r.Exito);
            var fracaso = resultados.Single(r => !r.Exito);
            Assert.Equal("TurnoIncorrecto", fracaso.CodigoError);

            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var movimientos = await db.Movimientos.Where(m => m.IdPartida == idPartida).ToListAsync();
            Assert.Single(movimientos);
            Assert.Equal(1, movimientos[0].Numero);
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }
}
