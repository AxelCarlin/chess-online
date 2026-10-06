# Fase 10 — Matchmaking persistente

Alcance: solicitud de emparejamiento persistente y cruce automático en
`SolicitudEmparejamiento` → `Emparejamiento` → `Partida` → `ParticipantePartida`,
con concurrencia garantizada. **No** se implementa todavía SignalR, tablero,
frontend ni tiempo real.

## Decisiones

### 10.1 Flujo transaccional único (solicitud + cruce)
`SolicitarEmparejamiento` ejecuta en **una sola transacción**:
1. Inserta la `SolicitudEmparejamiento` del usuario autenticado en estado
   `Pendiente`.
2. Llama al motor de cruce `EmparejarSolicitudes` con el id de esa solicitud.
3. Si hay candidata compatible, se crean atómicamente `Emparejamiento` →
   `Partida` (EnCurso) → dos `ParticipantePartida` y ambas solicitudes pasan a
   `Emparejada` con `FechaAtencion`.
4. Si el cruce no encuentra oponente, la solicitud queda `Pendiente` en espera.

Si cualquier escritura falla, **todo se revierte** (el caso de uso reutiliza la
transacción abierta del llamador; ver 10.5). El cliente recibe la solicitud
creada y, cuando hay cruce, el emparejamiento resultante en la misma respuesta
`201`.

### 10.2 Concurrencia: bloqueo de filas (FOR UPDATE / SKIP LOCKED)
Dos intentos simultáneos sobre la misma solicitud **no** generan dos partidas.
La estrategia es bloqueo de filas dentro de la transacción del cruce:

- `SELECT … FOR UPDATE` sobre la solicitud procesada (`ObtenerSolicitudParaEmparejar`):
  un segundo cruce concurrente espera aquí y, al despertar, observa el estado ya
  actualizado (`Pendiente` → `Emparejada`) y devuelve
  `SolicitudYaAtendida` sin tocar la partida.
- `SELECT … FOR UPDATE SKIP LOCKED` para la candidata
  (`BuscarSolicitudCompatiblePendiente`): si otra transacción está consumiendo
  la candidata más antigua, se omite en lugar de esperar o duplicar; el cruce
  declara "sin oponente disponible" y la solicitud queda pendiente.

No se añadió ningún índice único adicional (el DDL no lo contempla): la garantía
nace de la transacción + los bloqueos de fila, no de restricciones.

**Verificación empírica documentada:** el subquery que EF genera al envolver
`FOR UPDATE` en una consulta de proyección (`SELECT * FROM (SELECT … FOR UPDATE
[SKIP LOCKED]) s`) es sintáctica y semánticamente válido en PostgreSQL; se
comprobó contra el PostgreSQL de desarrollo antes de adoptarlo.

### 10.3 Matching determinista y color
Candidata = solicitud **pendiente, compatible y más antigua**
(`ORDER BY "FechaSolicitud" ASC, "Id" ASC LIMIT 1`) de **otro usuario** que no
sea la propia. Sin autopareo, sin rating ni preferencias inventadas: la
compatibilidad son exactamente `IdTipoPartida`, `IdModalidadPartida` e
`IdConfiguracionPartida` iguales. **Quien solicitó primero juega con Blancas;**
la solicitud que disparó el cruce (más reciente que cualquier candidata) queda
con Negras. En `Emparejamiento`, `IdSolicitudEmparejamiento1` es la solicitud
que se cruza (la más reciente) y `IdSolicitudEmparejamiento2` la candidata.

### 10.4 Identidad exclusiva vía `ICurrentUser`
El cliente **no** puede indicar `IdUsuario`: los comandos de Application no lo
aceptan (`SolicitarEmparejamientoCommand` solo lleva
`IdTipoPartida/IdModalidadPartida/IdConfiguracionPartida`) y la identidad se
lee del token vía `ICurrentUser` (`sub` del JWT). Cualquier
`idUsuario` que llegue en el body se ignora a propósito
(comprobado en test y en verificación manual contra la BD). La cancelación y la
consulta de estado operan estrictamente sobre la solicitud **del autenticado**:
una solicitud ajena (o inexistente) se reporta `404`.

### 10.5 Application independiente y transacción ambient-aware
El cruce reutiliza la transacción abierta por `SolicitarEmparejamiento` sin
cambiar el contrato de `ITransaccionBaseDatos`: `EmparejarSolicitudes` se invoca
**dentro** del bloque transaccional del llamador y comparte su
`DbContext`/transacción (`TransaccionBaseDatos` es ambient-aware). También se
puede invocar sola (toma su propia transacción) — así queda lista para SignalR.
Application sigue sin depender de ASP.NET Core / EF / Npgsql; contratos
orientados a tareas y errores como `Result`.

### 10.6 Validaciones
- Autenticado (`UsuarioNoAutenticado`), usuario activo (`UsuarioInactivo`).
- **Una sola solicitud pendiente por usuario**: cualquier pendiente existente
  (mismas **u otras** configuraciones) devuelve `SolicitudDuplicada`
  (409). Es la forma más fuerte de "sin pendiente incompatible": un usuario no
  puede tener dos solicitudes vivas con configuraciones distintas. Limitación
  documentada: dos `Solicitar` simultáneos del mismo usuario (duplicate-insert
  race) no están cubiertos por índice único — el DDL no lo tiene; la garantía
  de fila hace a lo sumo una cruceable.
- Parámetros que existen y están activos en los catálogos
  (`ParametrosPartidaInvalidos`): `TipoPartida`, `ModalidadPartida` y
  `ConfiguracionPartida` (`Estatus = 1`).

### 10.7 Cancelación
`CancelarSolicitudEmparejamiento` cancela **solo** la solicitud pendiente del
autenticado: `Cancelada` con `FechaAtencion`. Cancelar una ya atendida →
`SolicitudYaAtendida` (409); solicitud ajena o inexistente → `EmparejamientoNoEncontrado`
(404). La cancelación libera al usuario para volver a solicitar.

## Estrategia de concurrencia (cómo se garantiza "una sola partida")

| Paso | Operación | Garantía |
|---|---|---|
| 1 | `SELECT … FOR UPDATE` solicitud propia | serializa dos cruces sobre la misma fila |
| 2 | revalidación de estado tras el lock | el perdedor observa `Emparejada` → `SolicitudYaAtendida` |
| 3 | `SELECT … FOR UPDATE SKIP LOCKED` candidata más antigua | dos cruces simultáneos disputan la misma candidata: uno la gana, el otro la omite |
| 4 | `Emparejamiento` → `Partida` → 2 `ParticipantePartida` → solicitudes `Emparejada` | todo en la misma transacción; fallo → rollback total |

Resultado probado en tests de integración y verificación manual: dos
`EmparejarSolicitudes` concurrentes sobre la misma solicitud producen **una**
partida; dos jugadores simultáneos disputando una única candidata producen
**una** partida y el perdedor queda `Pendiente`.

## Cambios

### Application
- `Abstractions/ApplicationError.cs`: 3 códigos nuevos al final del enum
  (`UsuarioNoAutenticado`, `UsuarioInactivo`, `ParametrosPartidaInvalidos`).
- `Abstractions/Persistence/IEmparejamientoRepository.cs`: contrato ampliado
  (+`BuscarSolicitudPendiente`, `ObtenerSolicitudParaEmparejar`,
  `BuscarSolicitudCompatiblePendiente`, `ParametrosPartidaValidos`,
  `AgregarEmparejamiento`, `BuscarUltimaSolicitud`).
- `Abstractions/Persistence/SolicitudEmparejamientoDatos.cs`:
  +`EmparejamientoNuevoDatos`.
- `Contracts/EmparejamientoDto.cs` (nuevo): `EmparejamientoEncontradoDto` y
  `SolicitudEmparejamientoSolicitadaDto` (solicitud + emparejamiento opcional).
- `CasosDeUso/Emparejamiento/EmparejarSolicitudes.cs` (nuevo): motor de cruce
  (10.2/10.3); invoca el caso de uso existente `CrearPartida`.
- `CasosDeUso/Emparejamiento/SolicitarEmparejamiento.cs`: reescrito — comando sin
  `IdUsuario`, validaciones (10.6), transacción única insert + cruce (10.1).
- `CasosDeUso/Emparejamiento/CancelarSolicitudEmparejamiento.cs`: reescrito —
  comando `(int IdSolicitud)`; solo pendiente del autenticado.
- `CasosDeUso/Emparejamiento/ConsultarEstadoEmparejamiento.cs`: reescrito —
  comando `(int IdSolicitud)`.
- `CasosDeUso/Emparejamiento/ConsultarMiEmparejamiento.cs` (nuevo): última
  solicitud del autenticado con su partida.

### Infrastructure
- `Persistence/Repositories/TransaccionBaseDatos.cs`: ambient-aware — reutiliza
  una transacción abierta en el mismo `DbContext` (contrato sin cambios). Todo el
  cruce corre en una única transacción.
- `Persistence/Repositories/EmparejamientoRepository.cs`: inserciones/consultas
  del flujo, catálogos y las dos operaciones con `FOR UPDATE` (10.2).

### Api
- `Endpoints/MatchmakingEndpoints.cs` (nuevo): endpoints delgados (tabla abajo),
  estado serializado como string, colores `"White"/"Black"`,
  `MapGroup(...).RequireAuthorization()`.
- `Program.cs`: DI de los 6 casos de uso de emparejamiento + mapeo de endpoints.

### Tests (40 nuevos/actualizados; total 160 → 191)
- `Application/Fakes/Fakes.cs`: +`FakeCurrentUser`, `FakeEmparejamientoRepository`
  ampliado.
- `Application/Emparejamiento/`: `SolicitarEmparejamientoTests`,
  `EmparejarSolicitudesTests` (nuevo), `CancelarSolicitudEmparejamientoTests`,
  `ConsultarEstadoEmparejamientoTests`, `ConsultarMiEmparejamientoTests` (nuevo).
- `Infrastructure/IntegracionEmparejamientoTests.cs`: reescrito — cruce real
  (candidata más antigua, colores, emparejamiento 1/2), **transaccionalidad**
  (decorador `EmparejamientoQueFallaEnInsercion` → rollback total) y
  **concurrencia** con dos scopes (`FOR UPDATE` / `SKIP LOCKED`). Aserciones
  acotadas por configuración/solicitudes para no depender de conteos globales.
- `Api/MatchmakingEndpointsTests.cs` (nuevo): 401 sin token; request autenticado
  201; identidad no manipulable (`idUsuario` ajeno en el body → pertenece al
  autenticado; status del ajeno → 404); duplicado → 409; parámetros inválidos →
  400; cancel propio 200 / repetido 409 / ajeno-inexistente 404 / reconectar
  tras cancelar; flujo completo U1→U2 (emparejamiento con `idPartida`, oponente
  y color); status solo del autenticado; 2 participantes persistidos.

## Endpoints

| Método | Ruta | Protegido | Respuesta |
|---|---|---|---|
| POST | `/api/matchmaking/request` | sí | 201 `{ solicitud, emparejamiento? }` / 400 / 401 / 409 |
| POST | `/api/matchmaking/cancel` | sí | 200 `{ cancelada, idSolicitud }` / 401 / 404 / 409 |
| GET | `/api/matchmaking/status` | sí | 200 `{ solicitud }` / 401 / 404 |

## Verificaciones manuales (sección 11)
Ejecutadas contra la API real (`http://127.0.0.1:5199`) + PostgreSQL, script
`/tmp/opencode/verificar_fase10.sh` → **17/17**:
1. request/cancel/status sin token → 401.
2. Registro A y B; configuración válida creada (no seedeada).
3. A solicita con `idUsuario` de B en el body → 201 `Pendiente`; en BD la
   solicitud es de A (el id del body se ignoró).
4. Duplicado pendiente de A → 409.
5. B solicita → `Emparejada` + `emparejamiento` (`idOponente`=A, `color`="Black",
   `idPartida`>0).
6. BD: 1 partida EnCurso, 2 participantes (blanco 1 / negro 2), 1 emparejamiento
   (`Id1`=solicitud de B, `Id2`=solicitud de A), 2 solicitudes `Emparejada` con
   `FechaAtencion`; A (primera solicitante) con Blancas.
7. Status de A expone su solicitud con la partida; status de B la suya.
8. Cancelar la ya emparejada → 409.
9. Concurrencia: D y C solicitan a la vez disputando una única candidata →
   **una sola partida**, un emparejado y el otro `Pendiente`.
10. Limpieza completa de la verificación (sin filas sobrantes).

## Build / Tests
- `dotnet build Chess.sln`: 0 errores / 0 warnings.
- `dotnet test Chess.sln`: **191/191**, 0 fallos (160 previos + 31 nuevos).

## Pendientes / próximos pasos
- SignalR: notificar el cruce en tiempo real usando el mismo motor
  (`EmparejarSolicitudes` ya se invoca con o sin transacción externa) e
  `ICurrentUser` como identidad del socket.
- Frontend/tablero siguen pendientes.
- Duplicate-insert race documentado (10.6) si más adelante se exigiera cobertura
  con índice único — hoy la garantía de no-duplicación de partidas la da el
  bloqueo de filas, no el esquema.