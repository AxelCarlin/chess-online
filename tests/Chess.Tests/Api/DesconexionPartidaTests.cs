using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chess.Api.Hubs;
using Chess.Api.Realtime;
using Chess.Infrastructure.Persistence;
using Chess.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Api;

/// <summary>
/// Fábrica con período de gracia corto (2 s) para que los tests de
/// desconexión/reconexión no dependan de esperas largas.
/// </summary>
public sealed class ApiPruebaFactoryGraciaCorta : ApiPruebaFactory
{
    public const int GraciaSegundos = 2;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting($"{PartidaOptions.Seccion}:GraciaDesconexionSegundos", GraciaSegundos.ToString());
    }
}

/// <summary>
/// Fábrica con período de gracia amplio (8 s) para escenarios donde el reloj
/// debe agotarse durante la gracia (reloj corto 3 s &lt; gracia 8 s).
/// </summary>
public sealed class ApiPruebaFactoryGraciaAmplia : ApiPruebaFactory
{
    public const int GraciaSegundos = 8;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting($"{PartidaOptions.Seccion}:GraciaDesconexionSegundos", GraciaSegundos.ToString());
    }
}

/// <summary>
/// Escenarios de Fase 14: desconexión (última conexión), período de gracia,
/// reconexión, expiración del watchdog, protección contra doble finalización y
/// reloj agotado durante la gracia.
///
/// Reglas documentadas:
/// - Ambos jugadores desconectados: pierde el que primero expira; a igual
///   FechaLimite el orden es determinista por partida/usuario (procesado en el
///   watchdog con ordenación estable).
/// - El reloj NO se pausa por desconexión: si se agota durante la gracia,
///   gana quien corresponda por tiempo y la desconexión se retira sin efecto.
/// </summary>
[Collection("Postgres")]
public sealed class DesconexionPartidaTests : DesconexionPartidaTestsBase, IClassFixture<ApiPruebaFactoryGraciaCorta>
{
    public DesconexionPartidaTests(ApiPruebaFactoryGraciaCorta fabrica)
        : base(fabrica)
    {
    }

    [Fact]
    public async Task Desconexion_y_reconexion_dentro_de_la_gracia_no_finaliza_la_partida()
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

            var cA = await ConectarAsync(tokenA);
            var cB = await ConectarAsync(tokenB);
            conexiones.AddRange([cA, cB]);
            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            JugadorDesconectadoEvento? descB = null;
            JugadorReconectadoEvento? reconB = null;
            var finalizadas = 0;
            cB.On<JugadorDesconectadoEvento>("JugadorDesconectado", e => descB = e);
            cB.On<JugadorReconectadoEvento>("JugadorReconectado", e => reconB = e);
            cB.On<PartidaFinalizadaEvento>("PartidaFinalizada", _ => Interlocked.Increment(ref finalizadas));

            var gestor = ResolverGestor();

            // A pierde su única conexión: entra en período de gracia y B recibe la notificación.
            await cA.DisposeAsync();
            await EsperarHastaAsync(() => descB is not null);
            Assert.True(gestor.EstaDesconectado(idPartida.Value, idA));
            Assert.Equal(ApiPruebaFactoryGraciaCorta.GraciaSegundos, descB!.SegundosGracia);
            Assert.Equal("White", descB.Color);

            // A reconecta (nueva conexión) dentro de la gracia.
            var cA2 = await ConectarAsync(tokenA);
            conexiones.Add(cA2);
            var entrada = await cA2.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            Assert.True(entrada.Exito);
            Assert.Equal("EnCurso", entrada.Estado!.Estado);
            Assert.False(gestor.EstaDesconectado(idPartida.Value, idA)); // la gracia se canceló
            await EsperarHastaAsync(() => reconB is not null);
            Assert.Equal(idA, reconB!.IdUsuario);
            Assert.Equal("White", reconB.Color);

            // Tras superar la gracia la partida sigue EnCurso y no hubo finalización.
            await Task.Delay(TimeSpan.FromSeconds(ApiPruebaFactoryGraciaCorta.GraciaSegundos + 3));
            Assert.Equal(0, Volatile.Read(ref finalizadas));
            Assert.False(gestor.EstaDesconectado(idPartida.Value, idA));

            using (var scope = _fabrica.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                var partida = await db.Partidas.FirstAsync(p => p.Id == idPartida.Value);
                Assert.Equal(2, partida.IdEstadoPartida); // EnCurso
                Assert.Null(partida.IdResultadoPartida);
            }
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            ResolverGestor().Limpiar();
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Desconexion_sin_reconexion_expira_y_finaliza_con_victoria_del_rival()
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

            var cA = await ConectarAsync(tokenA);
            var cB = await ConectarAsync(tokenB);
            conexiones.AddRange([cA, cB]);
            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            JugadorDesconectadoEvento? descB = null;
            PartidaFinalizadaEvento? finB = null;
            cB.On<JugadorDesconectadoEvento>("JugadorDesconectado", e => descB = e);
            cB.On<PartidaFinalizadaEvento>("PartidaFinalizada", e => finB = e);

            var gestor = ResolverGestor();

            // A (blancas) se desconecta; B, que sigue conectado, recibe la notificación.
            await cA.DisposeAsync();
            await EsperarHastaAsync(() => descB is not null);

            // El watchdog finaliza cuando vence la gracia (2 s + margen).
            await EsperarHastaAsync(() => finB is not null, TimeSpan.FromSeconds(15));

            Assert.Equal(idPartida.Value, finB!.IdPartida);
            Assert.Equal("Finalizada", finB.Estado);
            Assert.Equal("VictoriaNegras", finB.Resultado); // gana B (negras)
            Assert.Equal("Abandono", finB.MotivoFinalizacion);
            Assert.Equal("Black", finB.ColorGanador);
            Assert.Equal(idA, finB.IdUsuarioAbandono);
            Assert.False(gestor.EstaDesconectado(idPartida.Value, idA));

            using (var scope = _fabrica.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                var partida = await db.Partidas.FirstAsync(p => p.Id == idPartida.Value);
                Assert.Equal(3, partida.IdEstadoPartida); // Finalizada
                Assert.Equal(2, partida.IdResultadoPartida); // VictoriaNegras
                Assert.Equal(2, partida.IdMotivoFinalizacionPartida); // Abandono

                var eventos = await db.EventosPartida.Where(e => e.IdPartida == idPartida.Value).ToListAsync();
                Assert.Contains(eventos, e => e.IdTipoEventoPartida == 4 && e.IdUsuario == idA); // JugadorDesconectado
                Assert.Contains(eventos, e => e.IdTipoEventoPartida == 3 && e.IdUsuario == idA); // PartidaFinalizada
                Assert.DoesNotContain(eventos, e => e.IdTipoEventoPartida == 3 && e.IdUsuario == idB); // no doble finalización
            }
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            ResolverGestor().Limpiar();
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Abandono_voluntario_durante_una_gracia_pendiente_no_finaliza_dos_veces()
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

            var cA = await ConectarAsync(tokenA);
            var cB = await ConectarAsync(tokenB);
            conexiones.AddRange([cA, cB]);
            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            var finalizadasB = 0;
            cB.On<PartidaFinalizadaEvento>("PartidaFinalizada", _ => Interlocked.Increment(ref finalizadasB));

            var gestor = ResolverGestor();

            // A se desconecta: queda una gracia pendiente.
            await cA.DisposeAsync();
            await EsperarHastaAsync(() => gestor.EstaDesconectado(idPartida.Value, idA));

            // B abandona voluntariamente durante esa gracia → gana A (VictoriaBlancas).
            var abandono = await cB.InvokeAsync<RespuestaAbandono>("AbandonarPartidaAsync", idPartida.Value);
            Assert.True(abandono.Exito);

            // Cuando vence la gracia, el watchdog retira la desconexión de A sin
            // finalizar de nuevo (la partida ya está finalizada).
            await Task.Delay(TimeSpan.FromSeconds(ApiPruebaFactoryGraciaCorta.GraciaSegundos + 3));

            Assert.Equal(1, Volatile.Read(ref finalizadasB));
            Assert.False(gestor.EstaDesconectado(idPartida.Value, idA));

            using (var scope = _fabrica.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                var partida = await db.Partidas.FirstAsync(p => p.Id == idPartida.Value);
                Assert.Equal(3, partida.IdEstadoPartida); // Finalizada
                Assert.Equal(1, partida.IdResultadoPartida); // VictoriaBlancas (gana A)
                Assert.Equal(2, partida.IdMotivoFinalizacionPartida); // Abandono

                // Exactamente un evento PartidaFinalizada (el del abandono).
                var finalizadasDb = await db.EventosPartida
                    .Where(e => e.IdPartida == idPartida.Value && e.IdTipoEventoPartida == 3)
                    .ToListAsync();
                Assert.Single(finalizadasDb);
            }
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            ResolverGestor().Limpiar();
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Ambos_jugadores_desconectados_finaliza_por_el_que_primero_expira()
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

            var cA = await ConectarAsync(tokenA);
            var cB = await ConectarAsync(tokenB);
            conexiones.AddRange([cA, cB]);
            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            var gestor = ResolverGestor();

            // A (blancas) se desconecta primero y B (negras) después: A expira
            // antes (FechaLimite menor) y pierde → gana B (VictoriaNegras).
            await cA.DisposeAsync();
            await EsperarHastaAsync(() => gestor.EstaDesconectado(idPartida.Value, idA));
            await cB.DisposeAsync();
            await EsperarHastaAsync(() => gestor.EstaDesconectado(idPartida.Value, idB));

            // El watchdog procesa primero a A (orden por FechaLimite) y finaliza;
            // la desconexión de B expira un instante después y se retira sin
            // efecto (una sola finalización).
            await EsperarHastaAsync(() => PartidaFinalizadaEnDbAsync(idPartida.Value), TimeSpan.FromSeconds(15));
            await EsperarHastaAsync(
                () => !gestor.EstaDesconectado(idPartida.Value, idA)
                   && !gestor.EstaDesconectado(idPartida.Value, idB),
                TimeSpan.FromSeconds(10));

            Assert.False(gestor.EstaDesconectado(idPartida.Value, idA));
            Assert.False(gestor.EstaDesconectado(idPartida.Value, idB));

            using (var scope = _fabrica.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                var partida = await db.Partidas.FirstAsync(p => p.Id == idPartida.Value);
                Assert.Equal(3, partida.IdEstadoPartida); // Finalizada
                Assert.Equal(2, partida.IdResultadoPartida); // VictoriaNegras (gana B)
                Assert.Equal(2, partida.IdMotivoFinalizacionPartida); // Abandono

                var eventosFinalizacion = await db.EventosPartida
                    .Where(e => e.IdPartida == idPartida.Value && e.IdTipoEventoPartida == 3)
                    .ToListAsync();
                Assert.Single(eventosFinalizacion); // una sola finalización
                Assert.Equal(idA, eventosFinalizacion[0].IdUsuario); // por la desconexión de A
            }
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            ResolverGestor().Limpiar();
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }

    [Fact]
    public async Task Un_jugador_con_dos_conexiones_cerrar_una_no_registra_desconexion()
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

            // A abre DOS conexiones y ambas entran a la partida.
            var cA1 = await ConectarAsync(tokenA);
            var cA2 = await ConectarAsync(tokenA);
            var cB = await ConectarAsync(tokenB);
            conexiones.AddRange([cA1, cA2, cB]);
            await cA1.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cA2.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            var desconectados = 0;
            cB.On<JugadorDesconectadoEvento>("JugadorDesconectado", _ => Interlocked.Increment(ref desconectados));

            var gestor = ResolverGestor();

            // Cierra SOLO una de sus dos conexiones: sigue teniendo conexión en el grupo.
            await cA1.DisposeAsync();
            await EsperarSilenciosoAsync(800);

            Assert.False(gestor.EstaDesconectado(idPartida.Value, idA));
            Assert.Equal(0, Volatile.Read(ref desconectados));
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            ResolverGestor().Limpiar();
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }
}

/// <summary>
/// Caso: el reloj se agota durante la gracia → gana quien corresponda por
/// tiempo (una sola finalización, motivo TiempoAgotado) y la desconexión se
/// retira sin efecto.
/// </summary>
[Collection("Postgres")]
public sealed class DesconexionPartidaRelojTests : DesconexionPartidaTestsBase, IClassFixture<ApiPruebaFactoryGraciaAmplia>
{
    public DesconexionPartidaRelojTests(ApiPruebaFactoryGraciaAmplia fabrica)
        : base(fabrica)
    {
    }

    [Fact]
    public async Task Reloj_agotado_durante_la_gracia_genera_una_sola_finalizacion_por_tiempo()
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
            // Reloj corto (3 s): se agota durante la gracia de 8 s.
            (idPartida, solicitudes, config) = await CrearPartidaAsync(cliente, tokenA, tokenB, tiempoInicial: 3, incremento: 0);

            var cA = await ConectarAsync(tokenA);
            var cB = await ConectarAsync(tokenB);
            conexiones.AddRange([cA, cB]);
            await cA.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);
            await cB.InvokeAsync<EntradaPartida>("UnirseAPartidaAsync", idPartida.Value);

            RelojAgotadoEvento? agotadoB = null;
            var finalizadasB = 0;
            cB.On<RelojAgotadoEvento>("RelojAgotado", e => agotadoB = e);
            cB.On<PartidaFinalizadaEvento>("PartidaFinalizada", _ => Interlocked.Increment(ref finalizadasB));

            var gestor = ResolverGestor();

            // A (blancas, cuya gracia NO pausa el reloj) se desconecta.
            await cA.DisposeAsync();
            await EsperarHastaAsync(() => gestor.EstaDesconectado(idPartida.Value, idA));

            // El reloj se agota durante la gracia: el watchdog finaliza por tiempo.
            await EsperarHastaAsync(() => agotadoB is not null, TimeSpan.FromSeconds(12));

            Assert.Equal(idPartida.Value, agotadoB!.IdPartida);
            Assert.Equal("TiempoAgotado", agotadoB.MotivoFinalizacion);
            Assert.Equal("VictoriaNegras", agotadoB.Resultado);
            Assert.Equal("White", agotadoB.ColorPerdedorPorTiempo);

            // Una vez vencida la gracia, la desconexión de A se retira sin efecto
            // y NO hay una segunda finalización.
            await EsperarHastaAsync(() => !gestor.EstaDesconectado(idPartida.Value, idA), TimeSpan.FromSeconds(15));
            await EsperarSilenciosoAsync(1500);

            Assert.Equal(0, Volatile.Read(ref finalizadasB));

            using (var scope = _fabrica.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
                var partida = await db.Partidas.FirstAsync(p => p.Id == idPartida.Value);
                Assert.Equal(3, partida.IdEstadoPartida); // Finalizada
                Assert.Equal(2, partida.IdResultadoPartida); // VictoriaNegras
                Assert.Equal(3, partida.IdMotivoFinalizacionPartida); // TiempoAgotado (no Abandono)

                // El tiempo no escribe EventoPartida de finalización; lo que debe
                // quedar claro es que la desconexión NUNCA finalizó la partida ni
                // escribió su evento de finalización.
                var finalizadasPorDesconexion = await db.EventosPartida
                    .Where(e => e.IdPartida == idPartida.Value && e.IdTipoEventoPartida == 3)
                    .ToListAsync();
                Assert.Empty(finalizadasPorDesconexion); // sin finalización por desconexión

                // La auditoría de la desconexión sí quedó registrada.
                var eventosDesconexion = await db.EventosPartida
                    .Where(e => e.IdPartida == idPartida.Value && e.IdTipoEventoPartida == 4)
                    .ToListAsync();
                Assert.Single(eventosDesconexion);

                // Única finalización por tiempo: un solo evento RelojAgotado.
                var eventosTiempo = await db.EventosReloj
                    .Where(e => e.IdRelojPartidaNavigation.IdPartida == idPartida.Value && e.IdTipoEventoReloj == 3)
                    .ToListAsync();
                Assert.Single(eventosTiempo);
            }
        }
        finally
        {
            foreach (var c in conexiones) { await c.DisposeAsync(); }
            ResolverGestor().Limpiar();
            await LimpiarAsync(idPartida, [correoA, correoB], solicitudes, [config]);
        }
    }
}

/// <summary>Base con los ayudantes compartidos de los tests de desconexión.</summary>
public abstract class DesconexionPartidaTestsBase
{
    private const string PrefijoCorreos = "it-api-desconexion-";

    protected readonly ApiPruebaFactory _fabrica;

    protected DesconexionPartidaTestsBase(ApiPruebaFactory fabrica) => _fabrica = fabrica;

    // ── Contratos locales (mismos que expone ChessHub) ─────────────────────

    public sealed record JugadorDesconectadoEvento(
        int IdPartida,
        int IdUsuario,
        string Color,
        int SegundosGracia,
        DateTime FechaServidor);

    public sealed record JugadorReconectadoEvento(
        int IdPartida,
        int IdUsuario,
        string Color,
        DateTime FechaServidor);

    public sealed record PartidaFinalizadaEvento(
        int IdPartida,
        string Estado,
        string? Resultado,
        string? MotivoFinalizacion,
        string? ColorGanador,
        int IdUsuarioAbandono,
        DateTime FechaServidor);

    public sealed record RelojAgotadoEvento(
        int IdPartida,
        string Estado,
        string? Resultado,
        string? MotivoFinalizacion,
        string ColorPerdedorPorTiempo,
        string Fen,
        DateTime FechaServidor);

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

    public sealed record RespuestaAbandono(bool Exito, string? Error, string? CodigoError);

    // ── Ayudantes ───────────────────────────────────────────────────────────

    protected static string CorreoUnico() => $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev";

    private static object DatosRegistro(string correo) =>
        new { nombre = "Ana", correo, contrasena = "clave-#Segura1" };

    protected static async Task<(int id, string token)> RegistrarYAutenticarAsync(HttpClient cliente, string correo)
    {
        await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
        var login = await cliente.PostAsJsonAsync("/api/auth/login", new { correo, contrasena = "clave-#Segura1" });
        var cuerpo = await login.Content.ReadFromJsonAsync<JsonElement>();
        return (cuerpo.GetProperty("usuario").GetProperty("id").GetInt32(),
            cuerpo.GetProperty("token").GetString()!);
    }

    protected HubConnection CrearConexion(string token)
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

    protected IGestorDesconexionesPartida ResolverGestor() =>
        _fabrica.Services.GetRequiredService<IGestorDesconexionesPartida>();

    protected static async Task EsperarHastaAsync(Func<bool> condicion, TimeSpan? tiempo = null)
    {
        var limite = DateTime.UtcNow + (tiempo ?? TimeSpan.FromSeconds(5));
        while (DateTime.UtcNow < limite)
        {
            if (condicion())
                return;
            await Task.Delay(100);
        }

        throw new TimeoutException("La condición no se cumplió a tiempo.");
    }

    protected static async Task EsperarHastaAsync(Func<Task<bool>> condicion, TimeSpan? tiempo = null)
    {
        var limite = DateTime.UtcNow + (tiempo ?? TimeSpan.FromSeconds(5));
        while (DateTime.UtcNow < limite)
        {
            if (await condicion())
                return;
            await Task.Delay(100);
        }

        throw new TimeoutException("La condición no se cumplió a tiempo.");
    }

    protected static Task EsperarSilenciosoAsync(int milisegundos) => Task.Delay(milisegundos);

    protected async Task<bool> PartidaFinalizadaEnDbAsync(int idPartida)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        return await db.Partidas.AnyAsync(p => p.Id == idPartida && p.IdEstadoPartida == 3);
    }

    /// <summary>Crea partida real A↔B con A blancas (A solicita primero en matchmaking).</summary>
    protected async Task<(int idPartida, List<int> idsSolicitudes, int idConfig)>
        CrearPartidaAsync(HttpClient cliente, string tokenA, string tokenB, int tiempoInicial = 600, int incremento = 0)
    {
        var idConfig = await CrearConfiguracionAsync(tiempoInicial, incremento);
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

    private async Task<int> CrearConfiguracionAsync(int tiempoInicial = 600, int incremento = 0)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        return await PruebasDatos.CrearConfiguracionAsync(db, tiempoInicial, incremento);
    }

    protected async Task LimpiarAsync(int? idPartida, IReadOnlyCollection<string> correos, IEnumerable<int> idsSolicitudes, IEnumerable<int> idsConfiguraciones)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idsUsuarios = await db.Usuarios.Where(u => correos.Contains(u.Correo)).Select(u => u.Id).ToListAsync();
        await PruebasDatos.LimpiarAsync(db, idPartida, idsSolicitudes, idsUsuarios, idsConfiguraciones);
    }

    protected async Task<HubConnection> ConectarAsync(string token)
    {
        var conexion = CrearConexion(token);
        await conexion.StartAsync();
        return conexion;
    }
}