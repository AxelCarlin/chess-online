using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chess.Infrastructure.Persistence;
using Chess.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Api;

/// <summary>
/// Endpoints del matchmaking contra la API real (JWT + PostgreSQL): autenticación
/// obligatoria, identidad no manipulable vía IdUsuario, flujo completo de cruce y
/// consulta de estado solo del usuario autenticado.
/// </summary>
[Collection("Postgres")]
public sealed class MatchmakingEndpointsTests : IClassFixture<ApiPruebaFactory>
{
    private const string PrefijoCorreos = "it-api-mt-";

    private readonly ApiPruebaFactory _fabrica;

    public MatchmakingEndpointsTests(ApiPruebaFactory fabrica) => _fabrica = fabrica;

    private static string CorreoUnico() => $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev";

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

    private static HttpRequestMessage PeticionConToken(HttpMethod metodo, string ruta, string token, object? cuerpo = null) =>
        new(metodo, ruta)
        {
            Content = cuerpo is null ? null : JsonContent.Create(cuerpo),
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
        };

    private async Task<int> CrearConfiguracionAsync()
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        return await PruebasDatos.CrearConfiguracionAsync(db);
    }

    private async Task LimpiarAsync(
        int? idPartida = null,
        IEnumerable<string>? correos = null,
        IEnumerable<int>? idsSolicitudes = null,
        IEnumerable<int>? idsConfiguraciones = null,
        CancellationToken ct = default)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var idsUsuarios = correos is null
            ? null
            : await db.Usuarios.Where(u => correos.Contains(u.Correo)).Select(u => u.Id).ToListAsync(ct);
        await PruebasDatos.LimpiarAsync(db, idPartida, idsSolicitudes, idsUsuarios, idsConfiguraciones, ct);
    }

    [Fact]
    public async Task Endpoints_de_matchmaking_sin_token_devuelven_401()
    {
        using var cliente = _fabrica.CreateClient();

        var request = await cliente.PostAsJsonAsync("/api/matchmaking/request",
            new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = 1 });
        var cancel = await cliente.PostAsJsonAsync("/api/matchmaking/cancel", new { idSolicitud = 1 });
        var status = await cliente.GetAsync("/api/matchmaking/status");
        var catalogos = await cliente.GetAsync("/api/matchmaking/catalogos");

        Assert.Equal(HttpStatusCode.Unauthorized, request.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, cancel.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, status.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, catalogos.StatusCode);
    }

    [Fact]
    public async Task Catalogos_devuelve_tipos_modalidades_y_una_configuracion_canonica_por_combo()
    {
        var correo = CorreoUnico();
        var tiempo = 900 + (Math.Abs(Guid.NewGuid().GetHashCode()) % 100_000);

        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        // Dos filas con el mismo combo (tiempo, incremento, modalidad): el
        // catálogo debe colapsarlas a una sola opción canónica.
        var id1 = await PruebasDatos.CrearConfiguracionAsync(db, tiempo, 0);
        var id2 = await PruebasDatos.CrearConfiguracionAsync(db, tiempo, 0);

        using var cliente = _fabrica.CreateClient();
        try
        {
            var (_, token) = await RegistrarYAutenticarAsync(cliente, correo);

            var respuesta = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Get, "/api/matchmaking/catalogos", token));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

            var tipos = cuerpo.GetProperty("tiposPartida").EnumerateArray().ToList();
            Assert.Contains(tipos, t => t.GetProperty("id").GetInt32() == 1
                && t.GetProperty("descripcion").GetString() == "En línea");
            Assert.Contains(cuerpo.GetProperty("modalidadesPartida").EnumerateArray(),
                m => m.GetProperty("id").GetInt32() == 1);

            var delCombo = cuerpo.GetProperty("configuraciones").EnumerateArray()
                .Where(c => c.GetProperty("tiempoInicial").GetInt32() == tiempo)
                .ToList();
            var config = Assert.Single(delCombo);
            Assert.Equal(Math.Min(id1, id2), config.GetProperty("id").GetInt32());
            Assert.Equal(1, config.GetProperty("idModalidadTiempo").GetInt32());
            Assert.False(string.IsNullOrEmpty(config.GetProperty("modalidadTiempo").GetString()));

            // Ninguna combinación (tiempo, incremento, modalidad) se repite.
            var combos = cuerpo.GetProperty("configuraciones").EnumerateArray()
                .Select(c =>
                    $"{c.GetProperty("tiempoInicial").GetInt32()}-{c.GetProperty("incremento").GetInt32()}-{c.GetProperty("idModalidadTiempo").GetInt32()}")
                .ToList();
            Assert.Equal(combos.Count, combos.Distinct().Count());
        }
        finally
        {
            await LimpiarAsync(correos: [correo], idsConfiguraciones: [id1, id2]);
        }
    }

    [Fact]
    public async Task Request_autenticado_crea_solicitud_pendiente()
    {
        var correo = CorreoUnico();
        var idConfig = await CrearConfiguracionAsync();
        using var cliente = _fabrica.CreateClient();
        int? idSolicitud = null;
        try
        {
            var (_, token) = await RegistrarYAutenticarAsync(cliente, correo);

            var respuesta = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", token,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig }));

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            var solicitud = cuerpo.GetProperty("solicitud");
            idSolicitud = solicitud.GetProperty("idSolicitud").GetInt32();
            Assert.True(idSolicitud > 0);
            Assert.Equal("Pendiente", solicitud.GetProperty("estado").GetString());
            Assert.True(solicitud.GetProperty("idPartida").ValueKind == JsonValueKind.Null);
            Assert.True(cuerpo.GetProperty("emparejamiento").ValueKind == JsonValueKind.Null);
        }
        finally
        {
            await LimpiarAsync(idsSolicitudes: idSolicitud is null ? null : [idSolicitud.Value],
                correos: [correo], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Request_ignora_el_IdUsuario_que_envia_el_cliente()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        var idConfig = await CrearConfiguracionAsync();
        using var cliente = _fabrica.CreateClient();
        int? idSolicitud = null;
        try
        {
            var (idA, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (idB, _) = await RegistrarYAutenticarAsync(cliente, correoB);

            // El cliente intenta crear una solicitud a nombre de idB…
            var respuesta = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", tokenA,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig, idUsuario = idB }));

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            idSolicitud = (await respuesta.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();

            // …pero la solicitud quedó registrada para el autenticado (idA).
            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persistida = await db.SolicitudesEmparejamiento.FirstAsync(s => s.Id == idSolicitud);
            Assert.Equal(idA, persistida.IdUsuario);
            Assert.NotEqual(idB, persistida.IdUsuario);
        }
        finally
        {
            await LimpiarAsync(idsSolicitudes: idSolicitud is null ? null : [idSolicitud.Value],
                correos: [correoA, correoB], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Request_duplicado_con_pendiente_devuelve_conflict()
    {
        var correo = CorreoUnico();
        var idConfig = await CrearConfiguracionAsync();
        using var cliente = _fabrica.CreateClient();
        int? idSolicitud = null;
        try
        {
            var (_, token) = await RegistrarYAutenticarAsync(cliente, correo);
            var cuerpoBase = new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig };

            var primera = await cliente.SendAsync(PeticionConToken(HttpMethod.Post, "/api/matchmaking/request", token, cuerpoBase));
            Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
            idSolicitud = (await primera.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();

            // Duplicado con otra configuración: incompatible con la pendiente.
            var duplicadoIncompatible = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", token,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig + 1 }));

            Assert.Equal(HttpStatusCode.Conflict, duplicadoIncompatible.StatusCode);
        }
        finally
        {
            await LimpiarAsync(idsSolicitudes: idSolicitud is null ? null : [idSolicitud.Value],
                correos: [correo], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Request_con_parametros_invalidos_devuelve_bad_request()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (_, token) = await RegistrarYAutenticarAsync(cliente, correo);

            var respuesta = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", token,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = 999999 }));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }
        finally
        {
            await LimpiarAsync(correos: [correo]);
        }
    }

    [Fact]
    public async Task Cancel_cancela_la_solicitud_propia_y_no_permite_duplicar_la_cancelacion()
    {
        var correo = CorreoUnico();
        var idConfig = await CrearConfiguracionAsync();
        using var cliente = _fabrica.CreateClient();
        var solicitudesCreadas = new List<int>();
        try
        {
            var (idUsuario, token) = await RegistrarYAutenticarAsync(cliente, correo);
            var creada = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", token,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig }));
            var primeraSolicitud = (await creada.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();
            solicitudesCreadas.Add(primeraSolicitud);

            var cancelada = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/cancel", token, new { idSolicitud = primeraSolicitud }));

            Assert.Equal(HttpStatusCode.OK, cancelada.StatusCode);

            // Cancelar de nuevo (ya atendida) no se permite.
            var segunda = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/cancel", token, new { idSolicitud = primeraSolicitud }));
            Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);

            // Una solicitud de otro usuario se trata como inexistente.
            var ajena = new HttpRequestMessage(HttpMethod.Post, "/api/matchmaking/cancel")
            {
                Content = JsonContent.Create(new { idSolicitud = 1 }),
                Headers = { Authorization = new AuthenticationHeaderValue("Bearer", token) },
            };
            var respuestaAjena = await cliente.SendAsync(ajena);
            Assert.Equal(HttpStatusCode.NotFound, respuestaAjena.StatusCode);

            // La cancelación libera al usuario para solicitar de nuevo.
            var nueva = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", token,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig }));
            Assert.Equal(HttpStatusCode.Created, nueva.StatusCode);
            var nuevaSolicitud = (await nueva.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();
            solicitudesCreadas.Add(nuevaSolicitud);
            Assert.Equal(idUsuario, await ObtenerDuenoSolicitudAsync(nuevaSolicitud));
        }
        finally
        {
            await LimpiarAsync(idsSolicitudes: solicitudesCreadas,
                correos: [correo], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Status_expone_solo_la_solicitud_del_usuario_autenticado()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        var idConfig = await CrearConfiguracionAsync();
        using var cliente = _fabrica.CreateClient();
        int? idSolicitud = null;
        try
        {
            var (_, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (_, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);

            // Sin solicitudes, el estado del usuario B es inexistente.
            var sinSolicitud = await cliente.SendAsync(PeticionConToken(HttpMethod.Get, "/api/matchmaking/status", tokenB));
            Assert.Equal(HttpStatusCode.NotFound, sinSolicitud.StatusCode);

            var creada = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", tokenA,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig }));
            idSolicitud = (await creada.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();

            // El estado de A muestra su solicitud pendiente.
            var estadoA = await cliente.SendAsync(PeticionConToken(HttpMethod.Get, "/api/matchmaking/status", tokenA));
            Assert.Equal(HttpStatusCode.OK, estadoA.StatusCode);
            Assert.Equal(idSolicitud, (await estadoA.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32());

            // B sigue sin ver nada: la información es estrictamente propia.
            var estadoB = await cliente.SendAsync(PeticionConToken(HttpMethod.Get, "/api/matchmaking/status", tokenB));
            Assert.Equal(HttpStatusCode.NotFound, estadoB.StatusCode);
        }
        finally
        {
            await LimpiarAsync(idsSolicitudes: idSolicitud is null ? null : [idSolicitud.Value],
                correos: [correoA, correoB], idsConfiguraciones: [idConfig]);
        }
    }

    [Fact]
    public async Task Dos_jugadores_se_emparejan_y_el_status_expone_las_partidas()
    {
        var correoA = CorreoUnico();
        var correoB = CorreoUnico();
        var idConfig = await CrearConfiguracionAsync();
        using var cliente = _fabrica.CreateClient();
        int? idSolicitudA = null;
        int? idSolicitudB = null;
        int? idPartida = null;
        try
        {
            var (idA, tokenA) = await RegistrarYAutenticarAsync(cliente, correoA);
            var (idB, tokenB) = await RegistrarYAutenticarAsync(cliente, correoB);

            // A solicita: queda pendiente.
            var requestA = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", tokenA,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig }));
            Assert.Equal(HttpStatusCode.Created, requestA.StatusCode);
            idSolicitudA = (await requestA.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();

            // B solicita: cruza de inmediato con la pendiente de A.
            var requestB = await cliente.SendAsync(PeticionConToken(
                HttpMethod.Post, "/api/matchmaking/request", tokenB,
                new { idTipoPartida = 1, idModalidadPartida = 1, idConfiguracionPartida = idConfig }));
            Assert.Equal(HttpStatusCode.Created, requestB.StatusCode);
            var cuerpoB = await requestB.Content.ReadFromJsonAsync<JsonElement>();
            idSolicitudB = cuerpoB.GetProperty("solicitud").GetProperty("idSolicitud").GetInt32();
            Assert.Equal("Emparejada", cuerpoB.GetProperty("solicitud").GetProperty("estado").GetString());
            var emparejamiento = cuerpoB.GetProperty("emparejamiento");
            Assert.Equal(JsonValueKind.Object, emparejamiento.ValueKind);
            idPartida = emparejamiento.GetProperty("idPartida").GetInt32();
            Assert.Equal(idA, emparejamiento.GetProperty("idOponente").GetInt32());
            Assert.Equal("Black", emparejamiento.GetProperty("color").GetString());

            // El estado de A ahora también muestra la partida.
            var estadoA = await cliente.SendAsync(PeticionConToken(HttpMethod.Get, "/api/matchmaking/status", tokenA));
            Assert.Equal(HttpStatusCode.OK, estadoA.StatusCode);
            var cuerpoA = await estadoA.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(idSolicitudA, cuerpoA.GetProperty("solicitud").GetProperty("idSolicitud").GetInt32());
            Assert.Equal("Emparejada", cuerpoA.GetProperty("solicitud").GetProperty("estado").GetString());
            Assert.Equal(idPartida, cuerpoA.GetProperty("solicitud").GetProperty("idPartida").GetInt32());

            // Persistida la partida en curso con los dos participantes.
            using var scope = _fabrica.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var participantes = await db.ParticipantesPartida.Where(p => p.IdPartida == idPartida).ToListAsync();
            Assert.Equal(2, participantes.Count);
            Assert.Single(participantes, p => p.IdUsuario == idA);
            Assert.Single(participantes, p => p.IdUsuario == idB);
        }
        finally
        {
            await LimpiarAsync(
                idPartida,
                idsSolicitudes: idSolicitudA is null || idSolicitudB is null ? null : [idSolicitudA.Value, idSolicitudB.Value],
                correos: [correoA, correoB],
                idsConfiguraciones: [idConfig]);
        }
    }

    private async Task<int> ObtenerDuenoSolicitudAsync(int idSolicitud)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var solicitud = await db.SolicitudesEmparejamiento.AsNoTracking().FirstAsync(s => s.Id == idSolicitud);
        return solicitud.IdUsuario;
    }
}