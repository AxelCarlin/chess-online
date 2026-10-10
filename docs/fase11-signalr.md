# Fase 11 — SignalR: conexión autenticada e infraestructura base

Alcance: infraestructura mínima de SignalR (`ChessHub`) con JWT en el
handshake, registro de conexiones activas **en memoria**, soporte para grupos
de partida y CORS preparado para el frontend Vue. **No** se implementa todavía:
movimientos, reloj, finalización de partida, matchmaking en tiempo real,
lógica de tablero, frontend, websocket propio, Redis ni escalado distribuido.
`Chess.Domain` intacto.

## Decisiones

### 11.1 JWT en el handshake (mecanismo estándar)
El método estándar de ASP.NET Core para pasar el access token durante el
handshake WebSocket de SignalR: el cliente envía el JWT en el query string
`access_token` **solo en la ruta del hub** (`/hubs/chess`). El código del
`JwtBearer` en `Program.cs` aplica el mismo validador (emisor, audiencia,
vida, firma HS256): la autenticación es idéntica a HTTP, solo cambia el lugar
donde el token viaja (un navegador no puede poner cabeceras durante el
handshake WS). El cliente oficial lo hace automáticamente con
`WithUrl(url, o => o.AccessTokenProvider = …)`; el negotiate y las
peticiones HTTP normales siguen usando la cabecera `Authorization: Bearer`.
Documentado el tradeoff de que el token aparezca en la query (no se debe
registrar el query completo en producción; en logs se evita por política).

### 11.2 Identidad del hub
`Config.User` del hub es el `ClaimsPrincipal` producido por el JWT. El hub lo
traduce a `IdUsuario` con `ClaimsIdentityExtensions.ObtenerIdUsuario()` —
fuente única de extracción de `sub`, compartida con
`HttpContextCurrentUser`. No se inyecta `ICurrentUser` en el hub (el hub no
tiene `HttpContext` tras el handshake), pero la semántica es la misma: el
cliente nunca puede alterar la identidad (verificado: `?idUsuario=` en la URL
se ignora, Ping devuelve siempre el `sub` del token).

### 11.3 Hub pequeño, sin negocio
`ChessHub` (`[Authorize]`): `OnConnectedAsync` registra `ConnectionId` →
usuario; `OnDisconnectedAsync` lo retira y abandona los grupos; `PingAsync`
devuelve `{ idUsuario, connectionId, grupos }`; `UnirseAGrupoDePartidaAsync`
asocia la conexión a `partida:{id}` tras una validación mínima
(`IParticipacionEnPartida` confirma que el usuario es participante real de la
partida en la BD). No hay `MakeMove`, `JoinGame`, `Resign`, `Clock`, etc., ni
reglas de negocio dentro del hub: Application conserva la lógica.

Nota técnica: el método del hub no declara parámetro `CancellationToken` — con
el dispatcher de SignalR de esta configuración un `ct` junto a los argumentos
del cliente rechaza la invocación sin ejecutar el método; internamente se usa
`CancellationToken.None` (limitación acotada y documentada; la fase real la
replanteará con `IHubContext` fuera del hub).

### 11.4 Conexiones activas: memoria del proceso, nunca PostgreSQL
`IRegistroConexionesActivas` (singleton seguro para hilos, `lock` compacto)
mantiene `IdUsuario → ConnectionIds` (una cuenta puede tener varias
conexiones; varias pestañas / varias apps) y `ConnectionId → grupos`.
`Quitar` elimina la conexión concreta y queda la(s) restante(s) del mismo
usuario. El estado no se persiste (sin tablas ConexionActiva/GrupoConexion;
proxy al verificar que `information_schema` no las tiene). Consultores y la
aplicación lo consultan como "quién está conectado" en este proceso.

### 11.5 Grupos preparados, sin autorización completa
Queda la convención `partida:{idPartida}` y el camino para asociar una
conexión autentica a un grupo (hub `Groups.AddToGroupAsync` + registro en
memoria). La validación ejecutada ahora solo comprueba **participación** real
de la partida (tablas `ParticipantePartida`); el control de pertenencia
completa a la partida se resolverá cuando llegue el juego en tiempo real
(cualquier conexión autenticada no puede entrar a grupos ajenos — un usuario
no participante recibe `{ exito: false }`).

### 11.6 CORS preparado, no abierto
Política `AjedrezOnline` con orígenes **explícitos** desde la sección `Cors`
(por defecto `http://localhost:5173`, el servidor de desarrollo de Vite),
métodos solo `GET, POST`, cabeceras `Authorization, Content-Type`,
`AllowCredentials()` (necesario para el handshake WS con cookies/Authorization
usados por SignalR). Sin `AllowAnyOrigin/AllowAnyHeader/AllowAnyMethod`.
URL definitiva del frontend pendiente de fijar: se documentará al cerrar
fase de deslineación; no se configuró ningún proxy Nginx/Cloudflare.

### 11.7 Application y Domain sin SignalR
`Chess.Application` y `Chess.Domain` no referencian SignalR ni ASP.NET Core
(comprobado con grep: ningún using ni PackageReference). La persistencia de
conexiones futuras, si se necesita, nacerá por la infraestructura (`API`),
nunca por un `using` hacia SignalR en la capa de casos de uso.

### 11.8 Revocación de sesión sobre conexiones vivas (Ronda U)
La autenticación JWT del hub solo se evalúa en el handshake: una conexión ya
establecida de un token revocado seguiría invocando métodos hasta cerrarse. La
Ronda U (`§10 de plan-mejoras-16-18.md`) lo cierra:

- El registro guarda, además de `ConnectionId → usuario`, el **jti** de la
  sesión que abrió la conexión, y expone `ObtenerConnectionIdsPorJti`.
- El hub publica su `Context.Abort` en `IAbortadorConexiones` al conectar y lo
  retira al desconectar (no se sustituye `HubLifetimeManager`).
- `IServicioRevocacionSesion` notifica `SesionRevocada` (motivo) y aborta las
  conexiones de una sesión (`logout`) o de todo el usuario (`logout-todo`,
  `cambiar-contrasena`). Si la notificación falla, se aborta igualmente.

Límite conocido: registro y abortador son estado del proceso; el escalado
horizontal requiere un backplane (fuera de alcance).

## API de esta fase

| Método | Ruta | Protección |
|---|---|---|
| negotiate (SignalR) | `POST /hubs/chess/negotiate` | JWT hub |

- `POST /api/auth/...`, `POST /api/matchmaking/*` heredan de Fase 9-10,
  funcionando igual con el JWT por cabecera.

## Tests agregados (`tests/Chess.Tests/Api/SignalRConexionTests.cs` — 13)

1. `Negotiate_sin_token_devuelve_401_sin_detalles_sensibles`
2. `Negotiate_con_token_invalido_devuelve_401`
3. `Negotiate_con_token_expirado_devuelve_401`
4. `Negotiate_con_token_valido_devuelve_200_con_token_de_conexion`
5. `Negotiate_acepta_el_access_token_en_el_query_string_del_hub`
6. `Conexion_sin_token_no_se_establece`
7. `Conexion_con_token_invalido_no_se_establece`
8. `Conexion_con_token_expirado_no_se_establece`
9. `Conexion_autenticada_recibe_la_identidad_del_jwt`
10. `El_cliente_no_puede_cambiar_su_identidad_con_un_IdUsuario_ajeno`
11. `Un_usuario_puede_tener_varias_conexiones_y_desconectar_una_no_elimina_las_demas`
12. `Unirse_al_grupo_de_partida_requiere_ser_participante`
13. `El_estado_de_conexiones_y_grupos_no_se_persiste_en_postgres`

Cliente oficial `Microsoft.AspNetCore.SignalR.Client` 10.0.12 con transporte
LongPolling sobre `WebApplicationFactory` (compatible con el TestServer);
la integración e2e real se verificó aparte con WebSockets contra la API viva.

## Verificación manual (API viva + WebSocket real, 127.0.0.1:5199)

```
Usuarios A=416, B=417
[A] conectado. Ping => idUsuario=416 (esperado 416) ... grupos=[]
[B] conectado. Ping => idUsuario=417 (esperado 417) ...
[SIN TOKEN] rechazada correctamente (401)
[TOKEN INVALIDO] rechazada correctamente (401)
[SPOOF] cliente intento idUsuario=417 en URL => Ping idUsuario=416 (OK)
[2 CONEXIONES A] c1/c2 distintas, ambas idUsuario=416 (multi-conexion OK)
```
`curl` complementario: negotiate sin token → 401, token inválido → 401,
`access_token` en query → 200, `Authorization` header → 200. Usuarios de
prueba eliminados después; la BD quedó como antes de la verificación.

La Ronda U añade 5 tests de revocación al mismo archivo (cierre real sobre
LongPolling): `Logout` cierra la conexión de su sesión, no las de otra sesión del
mismo usuario, `logout-todo` cierra todas las del usuario sin tocar las de otro,
y `cambiar-contrasena` cierra todas las del usuario.

## Problemas pendientes (transición a la fase real)

- Definir URL definitiva del frontend y fijar `Cors:OriginsPermitidos`.
- `CancellationToken` en métodos de hub con el dispatcher actual: replantear
  con `IHubContext`/contexto offline en la fase de juego en tiempo real.
- Proxy (Nginx/Cloudflare) para producción: ajustes de
  `WebSockets`/`X-Forwarded-*` se configurarán en esa fase.
