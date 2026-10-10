---
tipo: plan
diataxis: explicacion
estado: aprobado
confianza: alta
creado: 2026-10-10
actualizado: 2026-10-10
revisado: 2026-10-10
tags:
  - ajedrez
  - plan
  - fase-16
  - fase-17
  - fase-18
  - elo
  - estadisticas
  - logros
aliases:
  - "Plan Fases 16-18"
  - "ElO, estadísticas, rankings, logros y rachas"
---

# Plan de desarrollo — Fases 16, 17 y 18

> [!abstract] Resumen
> Las fases 1–15 están completas, documentadas y commiteadas (`57a8a9f`). Las fases
> **16 (Elo)**, **17 (estadísticas/rankings/historial)** y **18 (logros/rachas)**
> existen solo como **borrador sin commitear que no compila** (10 errores CS0246).
> Este plan corrige ese borrador, lo completa y lo integra al flujo real de
> finalización de partida, respetando la arquitectura en capas y el esquema
> database-first existente.

## 1. Contexto y estado actual

Evidencia verificada del repositorio (no inferida):

| Evidencia | Comando/Archivo | Estado |
|---|---|---|
| Última fase completa | `git log` → `57a8a9f Fase 15` | Fases 1–15 cerradas |
| Árbol de trabajo | `dotnet build Chess.sln` | **10 errores CS0246** |
| Baseline Fase 15 | build en worktree limpio sobre `HEAD` | 0 errores (2 warnings) |
| Fases 16–18 sin commitear | `git status` | `untracked` / `modified` |
| Sin documentación 16–18 | `ls docs/` (llega a `fase15-*.md`) | Ausente |
| Tablas y entidades ya mapeadas | `ChessDbContext`, `database/normalized/*.sql` | Existen |

> [!warning] Deuda crítica detectada
> El borrador no solo no compila: contiene un **endpoint de escritura inseguro**
> (`POST /api/clasificacion/actualizar`) que permitiría a cualquier usuario
> autenticado alterar el rating de cualquier partida. Debe eliminarse: el rating
> solo lo calcula el servidor durante la finalización.

### Problemas concretos por fase

**Fase 16 (Elo)**
- `IClasificacionRepository.cs` e `IEstadisticasRepository.cs`: generados en una sola línea, con doc-comments `###` malformados; `IEstadisticasRepository` no declara `interface`.
- Usings faltantes en los casos de uso (`...Abstractions.Persistence`) → CS0246.
- `ClasificacionRepository`: usa `.Value` sobre un `record` (referencia), duplica `IdSistemaClasificacion` en inicializadores, ignora empates, sin transacción ni bloqueo, sin límites de rating.
- `Program.cs` con sintaxis inválida (`AddScoped{...`) y líneas `#`.
- Sin integración: ninguna finalización de partida actualiza el rating.

**Fase 17 (Estadísticas/rankings/historial)**
- `EstadisticasRepository`: `userId = int.Parse("0")` (TODO auth), navegaciones inexistentes (`u.Partidas`, `u.Logros`, tipo `Partido`), LINQ inválido (`await query.Skip(predicate)` en un `Select`), oponente hardcodeado.
- DTO `HistorialPartidaDatos` duplica lo ya resuelto en Fase 15 (`ParticipacionConConfiguracion`).
- Endpoints no enganchados en `Program.cs`.

**Fase 18 (Logros/rachas)**
- `DesbloquearLogro.cs`: error de sintaxis y no persiste nada.
- `VerificarLogroAsync` devuelve siempre `false`; `CalcularRachaActual`/`CalcularMejorRachaHistorial` devuelven `0`.
- Catálogos `TipoLogro`/`TipoRacha`/`Logro` sin datos semilla con consumidores.

## 2. Objetivo y criterios de aceptación

Completar y corregir las fases 16–18 de modo que el sistema:

1. **Compile** con 0 errores y 0 warnings nuevos.
2. **Actualice el rating Elo exactamente una vez** por partida finalizada, en concurrencia, con empates y con límites de rating.
3. **Exponga estadísticas, rankings e historial** del usuario con paginación y autorización correctas.
4. **Desbloquee logros y mantenga rachas** de forma idempotente.
5. **Pase la suite completa de tests** (Fase 15 dejó 268/268 verdes) más los tests nuevos, de forma determinista y repetible.
6. **Cierre con documentación** (`docs/fase16-*.md`, `fase17-*.md`, `fase18-*.md`) y un commit por fase, igual que 1–15.

## 3. Contrato socrático

**Dominios considerados:** Requirements (siempre), Backend, Data, API, Security, Testing (siempre) y Cost/Performance (paginación/ranking). Packs: `data-systems` (consistencia/idempotencia del rating) y `testing-design` (tests vacíos/no confiables). Sin grade activo (el usuario no lo pidió; se asume objetivo "funciona y es mantenible", no producción endurecida).

**Decisiones auto-respondidas (destacan el diseño):**

1. **El cálculo Elo es dominio puro, no persistencia.** Se extrae a una política testeable en Application/Domain; `ClasificacionRepository` solo lee, calcula con la política, escribe.
2. **Ids internos `int`.** `ICurrentUser.IdUsuario` es `int?` y el esquema usa `int`; el borrador usaba `string` en todo. Se alinea a `int` en repos y DTOs.
3. **Exactly-once mediante transacción + bloqueo pesimista.** `ITransaccionBaseDatos` + `SELECT ... FOR UPDATE` sobre `ClasificacionUsuario` (mismo patrón que Fase 10/12), bloqueos en orden determinista para evitar deadlocks.
4. **El empate es de primera clase.** `ResultadoPartida.Tablas` → ambos jugadores con puntuación 0.5 (el borrador lo ignoraba).
5. **Ganador/perdedor se derivan de la partida persistida**, nunca del cliente (colores en `ParticipantePartida` + `ResultadoPartida`).
6. **Se elimina la escritura de rating por API.** Solo el servidor liquida; el endpoint pasa a ser solo lectura.
7. **`EstadisticaJugador` es la proyección de estadísticas**, actualizada en la misma liquidación; el ranking deriva de `ClasificacionUsuario`.
8. **Posición de ranking calculada por offset**, no con un `COUNT` por fila (`(page-1)*pageSize + i + 1`).
9. **Se reutiliza el historial de Fase 15** en vez de reimplementarlo.
10. **Un solo punto de liquidación** (`LiquidarPartidaFin`) invocado por las 5 rutas de finalización, para no dispersar la regla de negocio.

**Supuestos (marcar si son incorrectos):** rating inicial 1200; K=32 fijo; suelo de rating 100; liquidación síncrona dentro del request de finalización; catálogos/seed aditivos permitidos.

**Decisiones de autoridad:** resueltas en §8 (aprobadas 2026-10-10).

**Riesgos principales:** doble aplicación del rating (no hay índice único en `HistorialClasificacion`); rutas de finalización que no abren transacción; ranking sin índice sobre `Puntuacion` a escala; abuso de manipulación de rating.

## 4. Arquitectura objetivo

```mermaid
flowchart TD
    A["Finalizacion de partida<br/>RealizarMovimiento · FinalizarPartida<br/>PorTiempo · PorDesconexion · Abandonar"] --> B["LiquidarPartidaFin"]
    B --> C{"Transaccion (ITransaccionBaseDatos)"}
    C --> D["Leer participantes por color<br/>Derivar ganador/perdedor/tablas"]
    D --> E["Elo: lock FOR UPDATE<br/>Calcular y persistir ClasificacionUsuario"]
    E --> F["HistorialClasificacion<br/>(idempotencia por IdPartida)"]
    E --> G["Actualizar EstadisticaJugador<br/>(proyeccion de stats)"]
    E --> H["Actualizar RachaUsuario"]
    E --> I["Evaluar Logro.Meta → LogroUsuario"]
    J["API /api/clasificacion<br/>/api/estadisticas · /api/ranking"] -->|lectura| K["ClasificacionUsuario · EstadisticaJugador<br/>RachaUsuario · LogroUsuario"]
```

## 5. Plan por fase

### Fase 0 — Estabilización (primero, siempre)

| # | Tarea | Archivos |
|---|---|---|
| T0.1 | Reescribir ambas interfaces con formato válido y XML docs correctos | `Abstractions/Persistence/IClasificacionRepository.cs`, `IEstadisticasRepository.cs` |
| T0.2 | Corregir usings de los 5 casos de uso (`...Abstractions.Persistence`) | `CasosDeUso/{Clasificacion,Estadisticas}/*.cs` |
| T0.3 | Arreglar `Program.cs` (DI con `<>` correcto) o mover registros de repos a `Infrastructure/DependencyInjection.cs` | `src/Chess.Api/Program.cs` |
| T0.4 | Alinear DTOs/fakes a `int` y a las columnas reales | `Contracts/*`, `Fakes/FakeClasificacionRepository.cs` |
| T0.5 | Verificar `dotnet build` verde antes de continuar | — |

> [!tip] Regla de oro
> No se avanza a Fase 16 funcional hasta que `dotnet build Chess.sln` esté en 0 errores. Todo lo demás es incremental sobre un baseline verde.

### Fase 16 — Sistema de clasificación Elo

| # | Tarea | Detalle |
|---|---|---|
| T16.1 | Política `CalculoElo` (pura) | `E = 1/(1+10^((Rr-R)/400))`, K=32, delta por resultado (1/0.5/0), clamp a `RatingMinimo=100` y techo configurable. Testeable sin BD. |
| T16.2 | Contrato de repositorio | `ObtenerPorIdAsync(int)`, `ObtenerConBloqueoAsync(int, int sistema)`, `ActualizarDespuesDePartidaAsync(...)`, `ExisteHistorialParaPartidaAsync(int)`. |
| T16.3 | Implementación transaccional | Lock de ambas filas `ClasificacionUsuario` (`FOR UPDATE`), orden por `IdUsuario`; alta con rating inicial 1200 si no existe; escribir 2 filas `HistorialClasificacion` (`PuntuacionAnterior/Nueva`, `IdPartida`, `IdSistemaClasificacion`). |
| T16.4 | Caso de uso | `ActualizarClasificacionPartida(idPartida)`: lee participantes por color, deriva resultado, delega al repo. Devuelve `Result` con `ApplicationError`/`ErrorCode` (no `Error` string). |
| T16.5 | Integración | `LiquidarPartidaFin` llamado desde las 5 rutas de finalización, dentro de su transacción; no-op idempotente si ya existe historial. |
| T16.6 | API | `GET /api/clasificacion/mia` (ICurrentUser) y `GET /api/clasificacion/{idUsuario}`. **Eliminar** `POST /api/clasificacion/actualizar`. |
| T16.7 | Tests | Unit de `CalculoElo` (victoria/derrota/tabla, favorito vs underdog, clamp). Integración PostgreSQL: idempotencia, concurrencia real (dos transacciones), empate, alta de rating. |

### Fase 17 — Estadísticas, rankings e historial

| # | Tarea | Detalle |
|---|---|---|
| T17.1 | Fuente de stats | `EstadisticaJugador` como proyección mantenida en la liquidación (T16.5); lectura directa, sin recomputar desde `Partida`. |
| T17.2 | Repositorio | Reimplementar `EstadisticasRepository` con navegaciones/`DbSet` reales (`Usuarios`, `Logros`, `ClasificacionesUsuario`, `EstadisticasJugador`). |
| T17.3 | Ranking | `ORDER BY Puntuacion DESC, IdUsuario`; posición = `(page-1)*pageSize + i + 1`; page/pageSize normalizados (1/20/≤100); `tipo` filtra por `IdSistemaClasificacion`/modalidad cuando aplique. |
| T17.4 | Historial | Reutilizar `IPartidaRepository.ObtenerParticipacionesTerminadasPaginadasAsync` (Fase 15); descartar el DTO/consulta duplicada. |
| T17.5 | Casos de uso y endpoints | `ObtenerEstadisticasUsuario` usando `ICurrentUser` (no el id de la ruta), `ObtenerRankingCategoria` paginado; enganchar `app.MapEstadisticasEndpoints()`. |
| T17.6 | Tests | Paginación y posición de ranking, usuario sin partidas, autorización (no ver stats ajenas), historial filtrado. |

### Fase 18 — Logros y rachas

| # | Tarea | Detalle |
|---|---|---|
| T18.1 | Catálogos | Seed aditivo de `TipoLogro`, `TipoRacha` y definiciones `Logro` (`Descripcion`, `Meta`, `IdTipoLogro`), al estilo del bootstrap de Fase 5. |
| T18.2 | Rachas | Actualizar `RachaUsuario` (`ValorActual`, `ValorMaximo`, fechas) por `(IdUsuario, IdTipoRacha)` en la liquidación. |
| T18.3 | Logros | Evaluar `Logro.Meta` contra el progreso; upsert idempotente en `LogroUsuario` (`Progreso`, `FechaObtencion`); unicidad ya garantizada por índice `(IdUsuario, IdLogro)`. |
| T18.4 | Caso de uso | Reescribir `DesbloquearLogro` (sintaxis + persistencia + reglas) y `VerificarLogroAsync` coherentes. |
| T18.5 | API | `GET /api/logros` (historial de logros del usuario autenticado). |
| T18.6 | Tests | Desbloqueo único, avance de progreso, corte y reinicio de racha, racha máxima. |

## 6. Plan de pruebas

- **Unitarias (sin BD):** `CalculoElo` como función pura; reglas de racha y de umbrales de logros.
- **Integración (PostgreSQL real, `FixturePostgres`):** liquidación transaccional, idempotencia (segunda llamada no altera), concurrencia (dos finalizaciones simultáneas de la misma partida), proyección de `EstadisticaJugador`, posición de ranking.
- **Contrato/API:** esquemas de respuesta paginada, errores `ApplicationError → HTTP`, autorización (401/403).
- **Criterio de aceptación de tests** (pack `testing-design`): cada test debe poder fallar por la razón correcta; nada de mocks del propio repositorio en pruebas de integración; tests deterministas y repetibles.

## 7. Riesgos y mitigaciones

| Riesgo | Impacto | Mitigación |
|---|---|---|
| Doble aplicación del rating (sin índice único en `HistorialClasificacion`) | Crítico | Bloqueo + chequeo de existencia dentro de la transacción; **proponer índice único** `(IdPartida, IdUsuario)` (§8, D1). |
| Rutas de finalización sin transacción | Alto | Verificar cada una; `LiquidarPartidaFin` debe unirse a la transacción existente o abrir una propia. |
| Ranking sin índice sobre `Puntuacion` | Medio | Aceptable a escala actual; documentar y dejar índice para una migración futura. |
| Manipulación de rating por API | Crítico | Eliminar endpoint de escritura; rating solo server-side. |
| Catálogos sin semilla | Alto | Seed aditivo idempotente (D1). |
| Dispersión de la regla de liquidación | Medio | Un único `LiquidarPartidaFin` reutilizado por las 5 rutas. |

## 8. Decisiones aprobadas (2026-10-10)

> [!success] Autoridad resuelta
> **D1. Cambios aditivos de BD/seed: SÍ.** Se añade índice único `HistorialClasificacion(IdPartida, IdUsuario)` (parcial donde `IdPartida IS NOT NULL`) y seeds de `TipoLogro`/`TipoRacha`/`Logro`. No se modifican tablas existentes.
> **D2. Visibilidad:** ranking y rating de **lectura pública**; estadísticas detalladas **solo del propio usuario autenticado**.
> **D3. Parámetros Elo:** rating inicial **1200**, **K=32 fijo**, suelo **100**.
> **D4. Momento:** liquidación **síncrona** dentro del request de finalización.

> [!note] Efecto sobre §7
> El riesgo "doble aplicación del rating" baja de **crítico** a **mitigado en origen** gracias al índice único (D1). El riesgo de "catálogos sin semilla" queda resuelto por el seed aprobado.

## 9. Orden de ejecución e hitos

1. **Hito A — Verde:** Fase 0 → `dotnet build` 0 errores.
2. **Hito B — Elo:** Fase 16 completa + tests de integración de concurrencia.
3. **Hito C — Estadísticas:** Fase 17 completa + endpoints enganchados.
4. **Hito D — Logros:** Fase 18 completa con catálogos sembrados.
5. **Cierre:** `docs/fase16-*.md`, `fase17-*.md`, `fase18-*.md`; suite completa verde; commit por fase.

## 10. Trazabilidad

- Base documental: `docs/fase15-replay-historial.md` (formato y decisiones heredadas).
- Esquema real: `database/normalized/AjedrezNothing.postgresql.sql`, `database/seed/seed.sql`.
- Reutilización obligatoria: `ITransaccionBaseDatos`, patrón `ObtenerPorIdConBloqueoAsync` (Fase 10/12), `IPartidaRepository.ObtenerParticipacionesTerminadasPaginadasAsync` (Fase 15), `ICurrentUser` (Fase 9/10).

## 11. Estado de ejecución (cierre)

> [!success] Plan ejecutado
> Los cinco hitos están completos, la suite está verde y cada fase quedó
> documentada y commiteada por separado.

| Hito | Fase | Commit | Documento |
|---|---|---|---|
| A — Verde | Fase 0 | `aa1ba15` | — |
| B — Elo | Fase 16 | `28cd2ae` | `docs/fase16-sistema-elo.md` |
| C — Estadísticas | Fase 17 | `419af48` | `docs/fase17-estadisticas-rankings-historial.md` |
| D — Logros | Fase 18 | `41546e9` | `docs/fase18-logros-rachas.md` |

- **Criterios de aceptación (§2):** build 0 errores y 0 warnings nuevos; Elo
  exactamente-una-vez por partida (bloqueo + idempotencia); estadísticas,
  rankings e historial con autorización correcta; logros y rachas idempotentes;
  suite **299/299** verde; un commit y un documento por fase.
- **Decisiones D1–D4 aplicadas** y trazadas en cada documento de fase.
- **Corte de alcance del borrador:** se eliminó la escritura de rating por API
  (Fase 0) y el DTO/consulta duplicada de historial `HistorialPartidaDatos`
  (Fase 17, el historial lo sirve la Fase 15).

> [!note] Desviación consciente del contrato
> `IClasificacionRepository.ActualizarDespuesDePartidaAsync` pasó de `Task` a
> `Task<bool>` durante la Fase 17, para que las proyecciones derivadas
> (estadísticas, rachas y logros) se ejecuten exactamente una vez. Está
> documentado en `docs/fase17-estadisticas-rankings-historial.md`.

## 12. Mejora post-cierre

Tras el cierre se ejecutó un plan de mejora independiente
(`docs/plan-mejoras-16-18.md`) para las brechas detectadas en la evaluación:
upsert idempotente/concurrente de logros, contrato de logros con
`Meta`/`Progreso`/`Desbloqueado`, cobertura HTTP y de casos de uso, y
`verify_seed.py` con modo para bases con datos de ejecución.

| Mejora | Commit |
|---|---|
| M1 · Robustez de escritura de logros | `608577c` |
| M2 · Contrato de logros y cobertura | `7992477` |
| M3 · `verify_seed.py` con datos de ejecución | `8dd955d` |

Una **Ronda R** de cierre retiró el código muerto (`VerificarLogroAsync`, sin
llamadores) y el campo siempre-verdadero `EstaActivo`, y cubrió con tests el 404
y los logros anidados de `/api/estadisticas/mias` (commits `126b825`, `6a7b213`;
detalle en §7 de `plan-mejoras-16-18.md`).

Una **Ronda S** posterior endureció la semántica del test de concurrencia, hizo
reproducible el control negativo (`tools/quality/control_negativo_concurrencia.py`)
y fijó el contrato de propiedades de logros/estadísticas con un snapshot
(commits `f1f64d5`, `0f9c580`, `fc21f96`; §8 de `plan-mejoras-16-18.md`).

Una **Ronda T** cerró la brecha transversal de autenticación: revalida el estado
de la cuenta en cada petición (`OnTokenValidated`, también en el handshake de
SignalR) y el login rechaza cuentas inactivas o borradas (commits `1b357e2`,
`c79ea18`, `c75678b`; §9 de `plan-mejoras-16-18.md`).

Una **Ronda U** añadió la revocación dirigida de sesiones reutilizando
`SesionUsuario` (sin cambios de esquema): `logout`, `logout-todo` y
`cambiar-contrasena`, la revalidación del jti en cada petición y el cierre
forzado de conexiones SignalR vivas (commits `92c9e73`, `810a996`, `b13c54f`,
`18735bf`; §10 de `plan-mejoras-16-18.md`).

Sin cambios de esquema. Suite final: **358/358** verde.
