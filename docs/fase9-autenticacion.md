# Fase 9 — Autenticación real e identidad del usuario

Alcance: identidad/autenticación base en `Chess.Api`. **No** se implementa
todavía SignalR, matchmaking, tablero, refresh tokens, ni sesiones persistentes.

## Decisiones

### 9.1 Login con respuesta genérica
`IniciarSesion` ya no distingue entre correo inexistente y contraseña
incorrecta: ambos devuelven `ErrorCode.CredencialesInvalidas`
("Correo o contraseña incorrectos."). Evita enumeración de usuarios y revelar
cuál parte de las credenciales falló. Se eliminó el antiguo
`UsuarioInexistente` del flujo de login (el error queda en el enum por si otro
flujo lo necesita).

### 9.2 Validación de entrada en registro
`RegistrarUsuario` ahora valida antes de persistir:
- Nombre entre 2 y 100 caracteres.
- Correo con formato válido (`MailAddress.TryCreate`) y ≤ 150 caracteres.
- Contraseña entre 8 y 128 caracteres (mínimo razonable para PBKDF2; sin límite
  de bytes como bcrypt).

### 9.3 JWT stateless (HS256)
- Claims: `sub` (IdUsuario), `email`, `name`, `jti` (único). Nada sensible;
  el hash de la contraseña jamás viaja en el token.
- Emitido por `JwtService` y validado por `Microsoft.AspNetCore.Authentication.
  JwtBearer` con `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`
  (clock skew 30 s) y `ValidateIssuerSigningKey`.
- `MapInboundClaims = false`: la identidad conserva los nombres cortos de
  claims (`sub`/`email`/`name`) para lectura directa.

### 9.4 Secreto fuera del código
El secreto se lee de configuración de ASP.NET Core, nunca del código fuente:
- Desarrollo: `appsettings.Development.json` con un valor explícitamente de
  desarrollo (`dev-only-...`). Solo se carga en entorno Development.
- Producción: debe proveerse `Jwt:Secret` (32+ caracteres), `Jwt:Issuer` y
  `Jwt:Audience` por variable de entorno (`Jwt__Secret`), Secret Manager o
  integración de secretos; **nunca** en el repositorio.
- `Program.cs` aborta el arranque con un mensaje claro si falta el secreto.

### 9.5 Identidad desde el contexto autenticado
- `ICurrentUser` (Application) expone `int? IdUsuario`.
- `HttpContextCurrentUser` (Api) lo implementa leyendo el claim `sub` del
  `HttpContext.User`; la implementación vive en la capa API.
- Los endpoints no aceptan `{ "idUsuario": … }` del body para identificar al
  usuario: la identidad deriva del token. Comprobado explícitamente
  (query `?idUsuario=999` se ignora).

### 9.6 `SesionUsuario` queda fuera de esta fase (documentado)
La tabla existe (esquema database-first) pero vacía, sin repositorio ni uso en
Application. Para el alcance actual un **JWT stateless es suficiente**: no hay
revocación de tokens ni necesidad de auditoría de sesiones funcional todavía.
La tabla queda disponible para una futura capa de sesiones persistentes
(revocación, `Token` único, `FechaUltimaActividad`, IP/agente) sin que esta
fase modifique el esquema PostgreSQL para favorecer JWT.

> **Actualización (Ronda U, §10 de `plan-mejoras-16-18.md`)**: esa capa de
> sesiones ya existe, sin cambios de esquema. `Token` guarda el **jti** del JWT
> (no el token completo); el login registra la sesión, `OnTokenValidated` exige
> que siga activa y vigente, y se añaden `POST /logout`, `POST /logout-todo` y
> `POST /cambiar-contrasena`. Las conexiones SignalR vivas de la sesión revocada
> se cierran (véase `fase11-signalr.md`).

## Cambios

### Application
- `Abstractions/ICurrentUser.cs` (nuevo): contrato de identidad autenticada.
- `CasosDeUso/Usuarios/IniciarSesion.cs`: login genérico (9.1).
- `CasosDeUso/Usuarios/RegistrarUsuario.cs`: validación de entrada (9.2).

### Api
- `Chess.Api.csproj`: paquete `Microsoft.AspNetCore.Authentication.JwtBearer`.
- `Auth/JwtOptions.cs` (nuevo): sección `Jwt` (Secret/Issuer/Audience/Expiration).
- `Auth/JwtService.cs` (nuevo): emisión de tokens HS256.
- `Auth/HttpContextCurrentUser.cs` (nuevo): `ICurrentUser` desde claims.
- `Endpoints/AuthEndpoints.cs` (nuevo): `POST /api/auth/register`,
  `POST /api/auth/login`, `GET /api/auth/me` (protegido).
- `Program.cs`: composición JWT, `UseAuthentication`/`UseAuthorization`,
  DI de casos de uso + `JwtService` + `ICurrentUser`; `public partial class
  Program` para los tests (WebApplicationFactory).
- `appsettings.json` / `appsettings.Development.json`: sección `Jwt`
  (el secreto solo en Development).

### Tests
- `tests/Chess.Tests/Chess.Tests.csproj`: `Microsoft.AspNetCore.Mvc.Testing` +
  referencia a `Chess.Api`.
- `Application/Usuarios/IniciarSesionTests.cs`: login genérico actualizado +
  test de indistinguibilidad.
- `Application/Usuarios/RegistrarUsuarioTests.cs`: contraseñas válidas y
  validación de entrada (Theory).
- `Infrastructure/IntegracionUsuariosTests.cs`: login de correo inexistente
  espera `CredencialesInvalidas`.
- `Api/JwtServiceTests.cs` (nuevo): token firmado/válido con claims correctos,
  expirado rechazado, otra clave rechazada, sin datos sensibles.
- `Api/HttpContextCurrentUserTests.cs` (nuevo): id desde `sub`, anónimo → null.
- `Api/AuthEndpointsTests.cs` (nuevo): flujo HTTP real contra `Program.cs`
  (WebApplicationFactory + PostgreSQL): registro, duplicado 409, entrada
  inválida 400, login + token, 401 genérico idéntico en ambos fallos, `/me`
  anónimo 401, `/me` con token devuelve la identidad del token ignorando
  `?idUsuario=999`.

## Endpoints

| Método | Ruta | Protegido | Respuesta |
|---|---|---|---|
| POST | `/api/auth/register` | no | 201 `{ usuario }` / 400 / 409 |
| POST | `/api/auth/login` | no | 200 `{ token, expiraEn, usuario }` / 401 genérico |
| GET | `/api/auth/me` | sí (`[Authorize]`) | 200 identidad del token / 401 |
| POST | `/api/auth/logout` | sí | 204 (revoca la sesión del token) / 401 |
| POST | `/api/auth/logout-todo` | sí | 204 (revoca todas las sesiones) / 401 |
| POST | `/api/auth/cambiar-contrasena` | sí | 200 `{ token, expiraEn }` / 400 / 401 |

## Medidas de seguridad
- Contraseña siempre hasheada (PBKDF2) por `IContrasenaHasher`; nunca en texto
  plano (verificado manualmente contra la BD: prefijo `pbkdf2-sha256$210000$`).
- El hash nunca se devuelve al cliente (respuestas de register/login/me no lo
  incluyen; test explícito).
- JWT firmado (HS256) con expiración (60 min por defecto) y validación completa
  (issuer, audience, lifetime, signing key).
- Secreto fuera del código fuente (config de ASP.NET Core; dev explícito).
- Login inválido → 401 genérico idéntico en ambos casos.
- Revalidación del estado de la cuenta en cada petición autenticada
  (`JwtBearerEvents.OnTokenValidated`, Ronda T): un usuario borrado o inactivo
  deja de valer aunque su token siga vigente; el login también rechaza cuentas
  no activas (`Estatus == 0` o `IdEstadoUsuario == 2`).
- Revocación dirigida de sesión (Ronda U): además del estado de la cuenta,
  `OnTokenValidated` exige que la sesión (claim jti) siga registrada y vigente;
  `logout`, `logout-todo` y `cambiar-contrasena` la invalidan con el mismo 401.
  La columna `Token` guarda el jti, nunca el JWT.
- `/me` protegido; identidad del token, no del body/query.
- Sin refresh tokens: el diseño actual no lo requiere (véase 9.6).

## Verificaciones manuales (sección 11)
Ejecutadas contra la API real (`http://127.0.0.1:5199`):
1. Registro → 201, usuario creado, sin hash.
2. Login → 200 con JWT y `expiraEn`.
3. Token usado en `GET /api/auth/me` → 200 con `idUsuario`/`nombre`/`correo`.
4. `GET /api/auth/me?idUsuario=999` → 200 con la identidad del token (125),
   no la del query.
5. `/me` sin token → 401.
6. Login con contraseña incorrecta y correo inexistente → ambos 401 con el
   mismo cuerpo genérico.
7. Registro duplicado → 409; entrada inválida → 400.
BD limpia tras la verificación (solo usuario sistema).

## Build / Tests
- `dotnet build Chess.sln`: 0 errores / 0 warnings.
- `dotnet test Chess.sln`: **160/160** (141 previos + 19 nuevos).

## Pendientes / próximos pasos
- SignalR: identificación del usuario conectado a partir del JWT
  (`ICurrentUser` será la fuente de identidad también en tiempo real).
- Matchmaking en tiempo real (sin solicitudes previas) fuera de esta fase.
- Revocación de sesiones: cubierta en la Ronda U (§10 de
  `plan-mejoras-16-18.md`) reutilizando `SesionUsuario` (jti) sin cambios de
  esquema. Quedan fuera de alcance los refresh tokens y el backplane multi-nodo.
- Frontend/tablero siguen pendientes.