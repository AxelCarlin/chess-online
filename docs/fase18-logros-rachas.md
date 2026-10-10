# Fase 18 - Logros y rachas

## 1. Objetivo

Mantener las rachas de victorias consecutivas y desbloquear logros a partir de
catálogos sembrados, tanto en la liquidación de partida como en la lectura.
La persistencia se hace con upsert idempotente en `RachaUsuario` y
`LogroUsuario`, sin inventar datos cuando aún no existe progreso.

## 2. Alcance

- **Catálogos**: `TipoRacha`, `TipoLogro` y definiciones `Logro` sembrados de
  forma aditiva (T18.1).
- **Rachas**: actualización de `RachaUsuario` (`ValorActual`, `ValorMaximo`,
  `FechaInicio`, `FechaFin`) por `(IdUsuario, IdTipoRacha)` en la liquidación
  (T18.2).
- **Logros**: evaluación de `Logro.Meta` contra el progreso con upsert
  idempotente en `LogroUsuario` (`Progreso`, `FechaObtencion`) (T18.3).
- **Casos de uso**: `DesbloquearLogro` reescrito como evaluador por usuario,
  `ActualizarRachasYLogrosPartida` orquesta rachas + logros (T18.4).
- **Orquestación**: `LiquidarPartidaFin` ejecuta rachas + logros tras las
  estadísticas y solo si la liquidación Elo se aplicó.
- **API**: `GET /api/logros` para el usuario autenticado (T18.5).
- **Índice único** `RachaUsuario (IdUsuario, IdTipoRacha)` para el upsert (D1).
- **Tests**: desbloqueo único, avance de progreso, corte y reinicio de racha,
  racha máxima (T18.6).

## 3. Decisiones aplicadas (del plan aprobado)

| Decisión | Aplicación |
|---|---|
| D1 · Seeds e índice (aditivos) | Seeds de `TipoRacha`/`TipoLogro`/`Logro` e índice único `"RachaUsuario" ("IdUsuario", "IdTipoRacha")` en el esquema normalizado y la base viva. Sin tablas/columnas nuevas. |
| D2 · Visibilidad | `GET /api/logros` deriva la identidad del token; no existe ruta con id de otro usuario. |
| D4 · Liquidación síncrona | Rachas y logros se escriben dentro de la misma transacción de la liquidación. |

## 4. Arquitectura

```
Aplicación (Application)
 ├─ Catalogos
 │   ├─ TipoRacha (VictoriasConsecutivas = 1)
 │   └─ TipoLogro (PartidasJugadas = 1, Victorias = 2, RachaVictorias = 3)
 ├─ CasosDeUso/Estadisticas/
 │   ├─ DesbloquearLogro               Evalúa y persiste logros de un usuario
 │   ├─ ActualizarRachasYLogrosPartida Deriva resultado → rachas → logros
 │   └─ ObtenerLogrosUsuario           Logros del usuario autenticado
 ├─ CasosDeUso/Clasificacion/LiquidarPartidaFin
 │   └─ Transacción única: Elo → (si aplicó) estadísticas → rachas + logros
 └─ Abstractions/Persistence/IEstadisticasRepository
     └─ ActualizarRachaVictoriasAsync · AplicarLogrosAsync · ObtenerLogrosAsync

Infraestructura (Infrastructure)
 └─ Persistence/Repositories/EstadisticasRepository
     ├─ Upsert ON CONFLICT de RachaUsuario y LogroUsuario
     └─ Cálculo de progreso (partidas, victorias, racha máxima)

API
 ├─ Endpoints/LogrosEndpoints   GET /api/logros
 └─ Program.cs                  Registro de casos de uso + mapeo

Base de datos
 └─ Índice único "RachaUsuario" ("IdUsuario", "IdTipoRacha")
```

## 5. Catálogos y seeds (T18.1)

`database/seed/seed.sql` siembra de forma idempotente:

| Tabla | Id | Descripción |
|---|---|---|
| `TipoRacha` | 1 | Victorias consecutivas |
| `TipoLogro` | 1 | Partidas jugadas |
| `TipoLogro` | 2 | Victorias |
| `TipoLogro` | 3 | Racha de victorias |
| `Logro` | 1 | Jugar la primera partida (Meta 1, Tipo 1) |
| `Logro` | 2 | Jugar 10 partidas (Meta 10, Tipo 1) |
| `Logro` | 3 | Ganar la primera partida (Meta 1, Tipo 2) |
| `Logro` | 4 | Ganar 10 partidas (Meta 10, Tipo 2) |
| `Logro` | 5 | Ganar 3 partidas consecutivas (Meta 3, Tipo 3) |
| `Logro` | 6 | Ganar 5 partidas consecutivas (Meta 5, Tipo 3) |

## 6. Rachas (T18.2)

`ActualizarRachaVictoriasAsync(idUsuario, gano)` actualiza la racha de
victorias consecutivas (`TipoRacha.VictoriasConsecutivas = 1`):

| Situación | `ValorActual` | `ValorMaximo` | Fechas |
|---|---|---|---|
| Ganó | `+1` | `GREATEST(max, actual+1)` | `FechaInicio = COALESCE(inicio, now)`, `FechaFin = NULL` |
| Perdió o empató | `0` | sin cambio | `FechaFin = now` |

La fila se crea en la primera victoria (`ValorActual = ValorMaximo = 1`);
perder o empatar sin racha previa no crea fila (no hay nada que reiniciar).

El upsert usa `INSERT … ON CONFLICT ("IdUsuario", "IdTipoRacha") DO UPDATE`; el
índice único de la decisión D1 (sección 10) es lo que permite resolver ese
`ON CONFLICT`.

## 7. Logros (T18.3)

`AplicarLogrosAsync(idUsuario)` calcula el progreso del usuario y lo compara con
la `Meta` de cada logro activo:

| `IdTipoLogro` | Progreso | Origen |
|---|---|---|
| `PartidasJugadas` (1) | partidas jugadas | `EstadisticaJugador.PartidasJugadas` |
| `Victorias` (2) | partidas ganadas | `EstadisticaJugador.PartidasGanadas` |
| `RachaVictorias` (3) | mejor racha histórica | `RachaUsuario.ValorMaximo` |

Reglas:
- Se crea una fila `LogroUsuario` por `(usuario, logro)` aunque el progreso sea
  menor que la meta (progreso en curso, `FechaObtencion = NULL`).
- `Progreso` solo avanza (nunca retrocede).
- El desbloqueo (`Progreso ≥ Meta`) fija `FechaObtencion` **una sola vez**;
  repetir la evaluación no la reescribe.
- Unicidad garantizada por el índice `LogroUsuario (IdUsuario, IdLogro)`.
- La escritura es un `INSERT … ON CONFLICT ("IdUsuario", "IdLogro") DO UPDATE`
  con `GREATEST`/`COALESCE`: además de idempotente, es segura ante invocaciones
  concurrentes fuera del lock de la liquidación Elo (mejora M1).

## 8. Casos de uso y orquestación

### `DesbloquearLogro(idUsuario)`

Delega en `IEstadisticasRepository.AplicarLogrosAsync`. Idempotente: reejecutarlo
no vuelve a fechar desbloqueos ya existentes.

### `ActualizarRachasYLogrosPartida(idPartida)`

1. Lee la partida; sin resultado → `OperacionInvalida` (no proyectable).
2. Deriva ganador desde `ResultadoPartida` (el servidor, no el cliente).
3. Actualiza la racha de victorias de blancas y negras.
4. Ejecuta `DesbloquearLogro` para ambos jugadores.

Lo invoca `LiquidarPartidaFin` **después** de la proyección de estadísticas y
**solo cuando el Elo se aplicó** (evita doble conteo en reintentos).

### `LiquidarPartidaFin(idPartida)`

```
transacción
  └─ ActualizarClasificacionPartida (Elo)
       ├─ si falla → propagar fallo
       ├─ si no aplicó (idempotente) → fin (no re-proyecta)
       ├─ ActualizarEstadisticasPartida
       └─ ActualizarRachasYLogrosPartida
```

### `ObtenerLogrosUsuario()`

Resuelve la identidad con `ICurrentUser` (self-only); sin usuario autenticado →
`UsuarioNoAutenticado`. Devuelve `List<LogroDatos>` (logros en progreso y
desbloqueados).

## 9. Endpoints

Todos requieren autenticación JWT.

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/logros` | Logros del usuario autenticado |

- `UsuarioNoAutenticado` → `401 Unauthorized`.

## 10. Base de datos

```sql
CREATE UNIQUE INDEX ON "RachaUsuario" ("IdUsuario", "IdTipoRacha");
```

Añadido a `database/normalized/AjedrezNothing.postgresql.sql` y aplicado a la
base viva. Seeds aditivos en `database/seed/seed.sql`: `TipoRacha` (1),
`TipoLogro` (3) y `Logro` (6). No hay tablas ni columnas nuevas.

## 11. Pruebas

Se agregaron **3 pruebas de integración** (Fase 17 tenía 296 → ahora **299**),
en `IntegracionClasificacionTests`, que ejecutan el flujo real de finalización
y liquidación contra PostgreSQL:

1. `Los_logros_avanzan_su_progreso_y_solo_se_desbloquean_una_vez` — primera
   victoria desbloquea «Jugar la primera partida» y «Ganar la primera partida»;
   la segunda victoria avanza el `Progreso` a 2, mantiene intacta la
   `FechaObtencion` (una sola fila por `(usuario, logro)`) y deja «Jugar 10
   partidas» en progreso (`FechaObtencion = NULL`).
2. `La_racha_de_victorias_se_corta_con_tablas_y_se_reinicia` — dos victorias
   (`ValorActual = ValorMaximo = 2`); unas tablas la cortan (`ValorActual = 0`,
   `ValorMaximo = 2`); ganar reinicia el contador actual (`ValorActual = 1`).
3. `La_racha_maxima_se_conserva_y_desbloquea_su_logro` — tres victorias
   consecutivas desbloquean «Ganar 3 partidas consecutivas» (Meta 3) pero no
   «Ganar 5» (Meta 5); una derrota reinicia la racha actual a 0 sin perder el
   `ValorMaximo` (3) ni el logro desbloqueado.

Se actualizó `PruebasDatos.LimpiarAsync` para borrar `RachaUsuario` y
`LogroUsuario` de los usuarios de prueba (orden de FKs).

## 12. Decisiones técnicas

- **Racha de victorias consecutivas, no «sin perder»**: una derrota o unas
  tablas reinician el contador; el máximo histórico se conserva.
- **Progreso por tipo de logro**: el repositorio mapea `IdTipoLogro` a una
  columna de progreso concreta; los logros de racha evalúan `ValorMaximo` para
  que el desbloqueo sea permanente.
- **Upsert con `ON CONFLICT`**: atómico y apoyado en el índice único de D1.
- **Desbloqueo de una sola escritura**: `FechaObtencion` se fija una única vez;
  reevaluar no la sobrescribe.
- **Orquestación en un solo punto**: `LiquidarPartidaFin` mantiene la regla de
  liquidación unificada para Elo, estadísticas, rachas y logros.
- **Sin datos falsos**: un usuario sin partidas no tiene filas de racha y sus
  logros aparecen en progreso a cero, no inventados.

## 13. Limitaciones

- Solo existe la racha `VictoriasConsecutivas` y tres tipos de logro; añadir
  logros nuevos requiere sembrar `TipoLogro`/`Logro` (cambio aditivo).
- `ObtenerLogrosAsync` (y `GET /api/logros`) expone `Id`, `Meta`, `Progreso` y
  `Desbloqueado` desde la mejora post-cierre M2.
- `VerificarLogroAsync` se eliminó en la Ronda R (no tenía llamadores): el
  estado de desbloqueo se consulta con `ObtenerLogrosAsync`/`LogroDatos`.
- `LogroDatos` ya no expone `EstaActivo` (siempre `true`): el desbloqueo se lee
  con `Desbloqueado` y `FechaDesbloqueo`.
- `VerificarLogroAsync` se reintroduce **solo** con un consumidor real (endpoint
  y test incluidos); mientras no exista, se mantiene retirado (YAGNI).

## 14. Mejoras post-cierre (plan-mejoras-16-18)

Tras el cierre se ejecutó un plan de mejora
(`docs/plan-mejoras-16-18.md`) sin cambios de esquema:

| Mejora | Alcance | Commit |
|---|---|---|
| M1 · Robustez de escritura | `AplicarLogrosAsync` con `ON CONFLICT` + `GREATEST`/`COALESCE`; `VerificarLogroAsync` por `IdLogro`; 3 tests de integración (idempotencia, concurrencia, verificación por id). | `608577c` |
| M2 · Contrato y cobertura | `LogroDatos` con `Id`/`Meta`/`Progreso`/`Desbloqueado`; 7 tests de API (`/api/logros`, `/api/estadisticas/mias`, `/ranking/{tipo}`: 401 + forma) y 7 tests de casos de uso/repositorio. | `7992477` |
| M3 · Herramienta de seeds | `verify_seed.py` con `--permitir-datos-ejecucion`. | `8dd955d` |

Después se ejecutó la **Ronda R** (§7 de `plan-mejoras-16-18.md`): control
negativo del test de concurrencia (20/20 fallos con la implementación antigua),
2 tests HTTP de `/api/estadisticas/mias` (estado y logros anidados; el de usuario
eliminado pasará luego a **401** en la Ronda T) y limpieza de contrato (se retiran
`VerificarLogroAsync` y `EstaActivo`). Commits `126b825` (R2) y `6a7b213` (R3);
suite final **318/318**.

Después, la **Ronda S** (§8 de `plan-mejoras-16-18.md`) endureció el test de
concurrencia (semántica + 8 tareas), hizo reproducible el control negativo
(`tools/quality/control_negativo_concurrencia.py`) e incorporó un snapshot del
contrato de propiedades de `LogroDatos`/`/mias` (commits `f1f64d5`, `0f9c580`,
`fc21f96`); suite final **321/321**.

Finalmente, la **Ronda T** (§9 de `plan-mejoras-16-18.md`) añadió la revalidación
del estado de la cuenta en cada petición autenticada (`OnTokenValidated`): el test
de usuario eliminado de R2 pasa de 404 a **401** y el login rechaza cuentas
inactivas o borradas (commits `1b357e2`, `c79ea18`, `c75678b`); suite final
**326/326**.

La **Ronda U** (§10 de `plan-mejoras-16-18.md`) añadió la revocación dirigida de
sesiones sobre `SesionUsuario` (sin cambios de esquema): `logout`,
`logout-todo` y `cambiar-contrasena` invalidan el jti de inmediato y cierran las
conexiones SignalR vivas (commits `92c9e73`, `810a996`, `b13c54f`, `18735bf`);
suite final **358/358**.

## Verificación

- Build: **0 errores** (2 warnings preexistentes en `PartidaRepository`, ajenos).
- Tests: **299/299 Passed** (100%), incluida la integración contra PostgreSQL.
- Seeds aplicados a la base viva; SQL normalizado actualizado; índice único
  aplicado. `tools/phase5/verify_seed.py` refleja los nuevos conteos
  (`TipoRacha = 1`, `TipoLogro = 3`, `Logro = 6`).
- Tras las mejoras post-cierre (§14): build 0 errores y **358/358** tests verdes;
  `verify_seed.py --permitir-datos-ejecucion` pasa sobre la base de desarrollo.
