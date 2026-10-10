using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Persistence.Entities;
using Chess.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Tests.Api;

/// <summary>
/// Contrato HTTP de los endpoints de lectura de clasificación/estadísticas
/// (mejora M2): autenticación obligatoria, código de estado y forma del payload
/// contra la API real compuesta en Program.cs.
/// </summary>
[Collection("Postgres")]
public sealed class LogrosEstadisticasEndpointsTests : IClassFixture<ApiPruebaFactory>
{
    private const string PrefijoCorreos = "it-api-mej-";

    private readonly ApiPruebaFactory _fabrica;

    public LogrosEstadisticasEndpointsTests(ApiPruebaFactory fabrica) => _fabrica = fabrica;

    private static string CorreoUnico() => $"{PrefijoCorreos}{Guid.NewGuid():N}@correo.dev";

    private static object DatosRegistro(string correo) =>
        new { nombre = "Ana", correo, contrasena = "clave-#Segura1" };

    // ---------------------------------------------------------------------
    // GET /api/logros
    // ---------------------------------------------------------------------

    [Fact]
    public async Task Logros_sin_token_devuelve_401()
    {
        using var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.GetAsync("/api/logros");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Logros_sin_progreso_devuelve_lista_vacia()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, _) = await RegistrarYAutenticarAsync(cliente, correo);

            var respuesta = await PeticionConToken(cliente, "/api/logros", token);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(JsonValueKind.Array, cuerpo.ValueKind);
            Assert.Equal(0, cuerpo.GetArrayLength());
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Logros_expone_id_meta_progreso_y_desbloqueo()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, idUsuario) = await RegistrarYAutenticarAsync(cliente, correo);
            await SembrarLogrosAsync(idUsuario);

            var respuesta = await PeticionConToken(cliente, "/api/logros", token);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var items = (await respuesta.Content.ReadFromJsonAsync<JsonElement>())
                .EnumerateArray()
                .ToList();
            Assert.Equal(2, items.Count);

            // Desbloqueado (Id 3 = «Ganar la primera partida", Meta 1).
            var desbloqueado = items.Single(i => i.GetProperty("id").GetInt32() == 3);
            Assert.Equal(1, desbloqueado.GetProperty("meta").GetInt32());
            Assert.Equal(1, desbloqueado.GetProperty("progreso").GetInt32());
            Assert.True(desbloqueado.GetProperty("desbloqueado").GetBoolean());
            Assert.NotEqual(JsonValueKind.Null, desbloqueado.GetProperty("fechaDesbloqueo").ValueKind);
            Assert.False(string.IsNullOrWhiteSpace(desbloqueado.GetProperty("descripcion").GetString()));

            // En progreso (Id 4, Meta 10).
            var enProgreso = items.Single(i => i.GetProperty("id").GetInt32() == 4);
            Assert.Equal(10, enProgreso.GetProperty("meta").GetInt32());
            Assert.Equal(2, enProgreso.GetProperty("progreso").GetInt32());
            Assert.False(enProgreso.GetProperty("desbloqueado").GetBoolean());
            Assert.Equal(JsonValueKind.Null, enProgreso.GetProperty("fechaDesbloqueo").ValueKind);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    // ---------------------------------------------------------------------
    // GET /api/estadisticas/mias
    // ---------------------------------------------------------------------

    [Fact]
    public async Task Estadisticas_mias_sin_token_devuelve_401()
    {
        using var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.GetAsync("/api/estadisticas/mias");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Estadisticas_mias_devuelve_ceros_para_usuario_nuevo()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, idUsuario) = await RegistrarYAutenticarAsync(cliente, correo);

            var respuesta = await PeticionConToken(cliente, "/api/estadisticas/mias", token);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(idUsuario, cuerpo.GetProperty("idUsuario").GetInt32());
            Assert.Equal(0, cuerpo.GetProperty("totalPartidas").GetInt32());
            Assert.Equal(0, cuerpo.GetProperty("partidasGanadas").GetInt32());
            Assert.Equal(0, cuerpo.GetProperty("puntuacionTotal").GetInt32());
            Assert.Equal(JsonValueKind.Array, cuerpo.GetProperty("logros").ValueKind);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Estadisticas_mias_anida_logros_con_meta_progreso_y_desbloqueo()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, idUsuario) = await RegistrarYAutenticarAsync(cliente, correo);
            await SembrarLogrosAsync(idUsuario);

            var respuesta = await PeticionConToken(cliente, "/api/estadisticas/mias", token);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var logros = (await respuesta.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("logros")
                .EnumerateArray()
                .ToList();
            Assert.Equal(2, logros.Count);

            // Desbloqueado (Id 3 = «Ganar la primera partida», Meta 1).
            var desbloqueado = logros.Single(l => l.GetProperty("id").GetInt32() == 3);
            Assert.Equal(1, desbloqueado.GetProperty("meta").GetInt32());
            Assert.Equal(1, desbloqueado.GetProperty("progreso").GetInt32());
            Assert.True(desbloqueado.GetProperty("desbloqueado").GetBoolean());
            Assert.NotEqual(JsonValueKind.Null, desbloqueado.GetProperty("fechaDesbloqueo").ValueKind);

            // En progreso (Id 4, Meta 10).
            var enProgreso = logros.Single(l => l.GetProperty("id").GetInt32() == 4);
            Assert.Equal(10, enProgreso.GetProperty("meta").GetInt32());
            Assert.Equal(2, enProgreso.GetProperty("progreso").GetInt32());
            Assert.False(enProgreso.GetProperty("desbloqueado").GetBoolean());
            Assert.Equal(JsonValueKind.Null, enProgreso.GetProperty("fechaDesbloqueo").ValueKind);
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Estadisticas_mias_de_usuario_eliminado_devuelve_404()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, _) = await RegistrarYAutenticarAsync(cliente, correo);

            // El token sigue vigente (los claims ya se emitieron), pero el usuario
            // ya no existe en la base: no hay proyección que devolver.
            await LimpiarUsuariosAsync(correo);

            var respuesta = await PeticionConToken(cliente, "/api/estadisticas/mias", token);

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(string.IsNullOrWhiteSpace(cuerpo.GetProperty("error").GetString()));
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    // ---------------------------------------------------------------------
    // GET /api/estadisticas/ranking/{tipo}
    // ---------------------------------------------------------------------

    [Fact]
    public async Task Ranking_sin_token_devuelve_401()
    {
        using var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.GetAsync("/api/estadisticas/ranking/elo");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Ranking_devuelve_pagina_y_tipo_desconocido_no_inventa_datos()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, idUsuario) = await RegistrarYAutenticarAsync(cliente, correo);
            await SembrarClasificacionAsync(idUsuario, puntuacion: 2_000_000_000);

            var elo = await PeticionConToken(cliente, "/api/estadisticas/ranking/elo?page=1&pageSize=5", token);
            Assert.Equal(HttpStatusCode.OK, elo.StatusCode);
            var cuerpoElo = await elo.Content.ReadFromJsonAsync<JsonElement>();
            var items = cuerpoElo.GetProperty("items");
            Assert.Equal(JsonValueKind.Array, items.ValueKind);
            Assert.True(cuerpoElo.GetProperty("total").GetInt32() >= 1);
            Assert.True(items.GetArrayLength() <= 5);
            if (items.GetArrayLength() > 0)
            {
                Assert.Equal(1, items[0].GetProperty("posicion").GetInt32());
            }

            var desconocido = await PeticionConToken(cliente, "/api/estadisticas/ranking/blitz", token);
            Assert.Equal(HttpStatusCode.OK, desconocido.StatusCode);
            var cuerpoDesconocido = await desconocido.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(0, cuerpoDesconocido.GetProperty("items").GetArrayLength());
            Assert.Equal(0, cuerpoDesconocido.GetProperty("total").GetInt32());
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    // ---------------------------------------------------------------------
    // Contrato de propiedades (snapshot)
    // ---------------------------------------------------------------------

    // Claves públicas esperadas, en orden ordinal. Un alta/baja de campo rompe
    // el test: es el contrato observable de los DTOs de logros/estadísticas.
    private static readonly string[] ClavesLogro =
    [
        "desbloqueado", "descripcion", "fechaDesbloqueo", "id", "meta", "progreso", "tipo",
    ];

    private static readonly string[] ClavesEstadisticasMias =
    [
        "idUsuario", "logros", "mejorRachaActual", "mejorRachaHistorial",
        "partidasEmpatadas", "partidasGanadas", "partidasPerdidas",
        "puntuacionTotal", "totalPartidas", "ultimaPartida",
    ];

    [Fact]
    public async Task Logros_contrato_de_propiedades_es_estable()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, idUsuario) = await RegistrarYAutenticarAsync(cliente, correo);
            await SembrarLogrosAsync(idUsuario);

            var respuesta = await PeticionConToken(cliente, "/api/logros", token);
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

            var item = (await respuesta.Content.ReadFromJsonAsync<JsonElement>())
                .EnumerateArray()
                .First();
            Assert.Equal(ClavesLogro, NombresDePropiedades(item));
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    [Fact]
    public async Task Estadisticas_mias_contrato_de_propiedades_es_estable()
    {
        var correo = CorreoUnico();
        using var cliente = _fabrica.CreateClient();
        try
        {
            var (token, idUsuario) = await RegistrarYAutenticarAsync(cliente, correo);
            await SembrarLogrosAsync(idUsuario);

            var respuesta = await PeticionConToken(cliente, "/api/estadisticas/mias", token);
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

            var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(ClavesEstadisticasMias, NombresDePropiedades(cuerpo));

            var logro = cuerpo.GetProperty("logros").EnumerateArray().First();
            Assert.Equal(ClavesLogro, NombresDePropiedades(logro));
        }
        finally
        {
            await LimpiarUsuariosAsync(correo);
        }
    }

    private static string[] NombresDePropiedades(JsonElement elemento) =>
        elemento.EnumerateObject()
            .Select(p => p.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

    private static async Task<(string Token, int IdUsuario)> RegistrarYAutenticarAsync(
        HttpClient cliente,
        string correo)
    {
        var registro = await cliente.PostAsJsonAsync("/api/auth/register", DatosRegistro(correo));
        Assert.Equal(HttpStatusCode.Created, registro.StatusCode);
        var idUsuario = (await registro.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("usuario").GetProperty("id").GetInt32();

        var login = await cliente.PostAsJsonAsync("/api/auth/login",
            new { correo, contrasena = "clave-#Segura1" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("token").GetString()!;

        return (token, idUsuario);
    }

    private static Task<HttpResponseMessage> PeticionConToken(HttpClient cliente, string ruta, string token)
    {
        var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente.SendAsync(peticion);
    }

    /// <summary>Inserta dos logros del usuario: uno desbloqueado (Id 3) y otro en progreso (Id 4).</summary>
    private async Task SembrarLogrosAsync(int idUsuario)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var ahora = DateTime.UtcNow;
        db.LogrosUsuario.AddRange(
            new LogroUsuarioEntity
            {
                Progreso = 1, FechaObtencion = ahora, FechaCreacion = ahora,
                Estatus = 1, IdUsuarioCrea = 1, IdUsuario = idUsuario, IdLogro = 3,
            },
            new LogroUsuarioEntity
            {
                Progreso = 2, FechaObtencion = null, FechaCreacion = ahora,
                Estatus = 1, IdUsuarioCrea = 1, IdUsuario = idUsuario, IdLogro = 4,
            });
        await db.SaveChangesAsync();
    }

    private async Task SembrarClasificacionAsync(int idUsuario, int puntuacion)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.ClasificacionesUsuario.Add(new ClasificacionUsuarioEntity
        {
            IdUsuario = idUsuario,
            IdSistemaClasificacion = 1,
            Puntuacion = puntuacion,
            FechaCreacion = DateTime.UtcNow,
            Estatus = 1,
            IdUsuarioCrea = 1,
        });
        await db.SaveChangesAsync();
    }

    private async Task LimpiarUsuariosAsync(params string[] correos)
    {
        using var scope = _fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var ids = await db.Usuarios
            .Where(u => correos.Contains(u.Correo))
            .Select(u => u.Id)
            .ToListAsync();
        await PruebasDatos.LimpiarAsync(db, idsUsuarios: ids);
    }
}
