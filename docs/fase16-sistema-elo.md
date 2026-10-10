# Fase 16 - Sistema de Clasificación Elo

## 1. Objetivo

Implementar el sistema de clasificación Elo de jugadores: cálculo puro, aplicación
transaccional e idempotente al finalizar cada partida, e integración en las cinco
rutas reales de finalización para que ninguna partida termine sin líquida su rating.

## 2. Alcance

- **Política pura Elo** (`CalculoElo`): rating inicial 1200, K = 32, suelo 100,
  techo configurable, tablas como resultado.
- **Liquidación transaccional e idempotente**: bloqueo pesimista de ambas filas
  de `ClasificacionUsuario` (`SELECT … FOR UPDATE`, orden por `IdUsuario`), alta
  automática con rating inicial, y escritura de dos filas de
  `HistorialClasificacion` por partida.
- **Punto único de liquidación** (`LiquidarPartidaFin`): las 5 rutas de
  finalización lo invocan en lugar de dispersar la regla.
- **Endpoints de lectura**: rating del usuario autenticado (`/mia`) y de
  cualquier usuario (`/usuario/{id}`), protegidos por JWT.
- **Índice único de idempotencia** en `HistorialClasificacion` (partida, jugador).
- El rating **solo** se escribe del lado servidor: se eliminó en Fase 0 el
  potente `POST /api/clasificacion/actualizar`.

## 3. Decisiones aplicadas (del plan aprobado)

| Decisión | Aplicación |
|---|---|
| D1 · Índice único + seeds | Índice único parcial `(IdPartida, IdUsuario)` en `HistorialClasificacion`, añadido al esquema normalizado y aplicado a la base viva. |
| D2 · Lectura pública del rating | El rating se consulta con JWT (cualquier usuario autenticado puede leer el de otro). Stats detalladas quedan self-only en Fase 17. |
| D3 · Elo 1200 / K=32 / suelo 100 | Constantes en `CalculoElo` (`RatingInicial = 1200`, `K = 32`, `RatingMinimo = 100`, `RatingMaximo = 3000` configurable). |
| D4 · Liquidación síncrona | La liquidación corre dentro de la transacción de finalización (o abre una propia vía `LiquidarPartidaFin`). |

## 4. Arquitectura

```
Aplicación (Application)
 ├─ Clasificacion/CalculoElo.cs        Política pura (sin persistencia)
 ├─ CasosDeUso/Clasificacion/
 │   ├─ ActualizarClasificacionPartida Deriva resultado/participantes → repositorio
 │   ├─ LiquidarPartidaFin             Punto único: transacción + Elo (+ Fases 17/18)
 │   └─ ObtenerClasificacionUsuario    Lectura del rating
 └─ Abstractions/Persistence/IClasificacionRepository  (método de liquidación)

Infraestructura (Infrastructure)
 └─ Persistence/Repositories/ClasificacionRepository  Bloqueo + upsert + historial

API
 ├─ Endpoints/ClasificacionEndpoints  GET /api/clasificacion/mia y /usuario/{id}
 └─ Program.cs                        Registro de LiquidarPartidaFin + mapeo de endpoints

Base de datos
 └─ Índice único parcial Índice_D1 en HistorialClasificacion (IdPartida, IdUsuario)
```

### `CalculoElo` (política pura)

- `ProbabilidadEsperada(r, rr) = 1 / (1 + 10^((rr - r)/400))`.
- `CalcularDelta`: `round(K * (puntuación - esperado))`,
  puntuación = 1 (victoria) / 0.5 (tablas) / 0 (derrota).
- `CalcularNuevoRating`: aplica el delta y acota a `[minimo, maximo]`
  (por defecto `[100, 3000]`).
- `Invertir(resultado)`: el resultado del rival.

## 5. Liquidación transaccional (`ActualizarDespuesDePartidaAsync`)

Secuencia dentro de una transacción abierta (la garantiza `LiquidarPartidaFin`,
que reutiliza la transacción del llamador si ya existe):

1. **Alta idempotente** de ambas filas de `ClasificacionUsuario` con
   `INSERT … ON CONFLICT DO NOTHING` (rating inicial 1200) usando el índice
   único existente `(IdUsuario, IdSistemaClasificacion)`.
2. **Bloqueo pesimista** de ambas filas: `SELECT * … WHERE IdUsuario = ANY(…)`
   `ORDER BY IdUsuario FOR UPDATE` (orden determinista → sin deadlocks entre
   liquidaciones concurrentes).
3. **Idempotencia bajo bloqueo**: si `HistorialClasificacion` ya tiene una fila
   para `(IdPartida, IdSistemaClasificacion)`, no hace nada (no-op).
4. **Cálculo** con `CalculoElo` (resultado de blancas y su inverso para negras).
5. **Escritura**: actualiza `Puntuacion` de ambas filas y añade **dos filas** de
   `HistorialClasificacion` (una por jugador: `PuntuacionAnterior`,
   `PuntuacionNueva`, `IdPartida`).

El índice único parcial de la decisión D1 actúa como red de seguridad: si por
alguna anomalía dos transacciones intentaran escribir a la vez, la segunda
violaría el índice; el bloqueo + chequeo evitan que eso ocurra.

## 6. Casos de uso

### `ActualizarClasificacionPartida(idPartida)`

1. Lee la partida persistida; si no existe → `PartidaNoEncontrada`.
2. Si `Resultado` es null → `OperacionInvalida` (no liquidable).
3. Deriva el resultado **del lado servidor** desde `ResultadoPartida`
   (`VictoriaBlancas`→Victoria, `VictoriaNegras`→Derrota, `Tablas`→Empate).
4. Localiza a ambos participantes por color.
5. Delega en `IClasificacionRepository.ActualizarDespuesDePartidaAsync`.

### `LiquidarPartidaFin(idPartida)`

Punto único (decisión de diseño 10) que ejecuta la liquidación dentro de una
transacción (`ITransaccionBaseDatos.EjecutarEnTransaccionAsync`, que reutiliza la
transacción ambiente). Será el punto de extensión para Estadísticas (Fase 17) y
Rachas/Logros (Fase 18). Si la liquidación falla, lanza para forzar el rollback:
nunca queda una partida finalizada sin su liquidación.

## 7. Integración en las cinco rutas de finalización

| Ruta | Dónde se liquida |
|---|---|
| `RealizarMovimiento` (mate/ahogado y tiempo agotado en-turno) | En las dos ramas de finalización, dentro de la transacción ya abierta |
| `FinalizarPartida` (adjudicación fuera del tablero) | Envuelta en transacción si hay `LiquidarPartidaFin` |
| `FinalizarPartidaPorTiempo` | Dentro de su transacción |
| `FinalizarPartidaPorDesconexion` | Dentro de su transacción |
| `AbandonarPartida` | Dentro de su transacción |

Todas con `LiquidarPartidaFin?` opcional en el constructor (backward-compatible
con los tests existentes; en producción DI lo inyecta siempre).

## 8. Endpoints

Todos requieren autenticación JWT.

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/clasificacion/mia` | Rating del usuario autenticado (`ICurrentUser`) |
| GET | `/api/clasificacion/usuario/{id}` | Rating de cualquier usuario |

- 404 `ClasificacionNoEncontrada` cuando el usuario no tiene clasificación.
- El rating es **gestionado por el servidor**: no hay endpoint de escritura.

## 9. Base de datos

```sql
CREATE UNIQUE INDEX ON "HistorialClasificacion" ("IdPartida", "IdUsuario")
  WHERE "IdPartida" IS NOT NULL;
```

Añadido a `database/normalized/AjedrezNothing.postgresql.sql` y aplicado a la
base de desarrollo (`CREATE INDEX`, índice
`HistorialClasificacion_IdPartida_IdUsuario_idx`). No hay tablas ni columnas
nuevas.

## 10. Pruebas

Se agregaron **21 pruebas** (Fase 15 tenía 268 → ahora **289**).

### Unitarias — `CalculoEloTests` (9)
1. Ratings iguales, victoria → +16 (1216).
2. Ratings iguales, derrota → −16 (1184).
3. Ratings iguales, tablas → 0 (sin cambio).
4. El favorito gana poco (3) y pierde mucho (−29).
5. El underdog gana mucho (29) y pierde poco (−3).
6. Los deltas de una partida decisiva son opuestos (suma 0).
7. El nuevo rating respeta suelo y techo (con límites explícitos).
8. `Invertir` es involutivo.
9. Probabilidad esperada de ratings iguales = 0.5.

### Unitarias — `ActualizarClasificacionPartidaTests` (6)
10. Victoria de blancas actualiza el Elo de ambos (1216 / 1184).
11. Tablas transfiere Elo del favorito al underdog (1400 vs 1000 → 1387 / 1013).
12. La liquidación es idempotente (segunda llamada no recalcula).
13. Partida sin resultado no es liquidable (`OperacionInvalida`).
14. Partida inexistente → `PartidaNoEncontrada`.
15. Sin ambos participantes no liquida (`OperacionInvalida`).

### Integración contra PostgreSQL real (6)
16. `FinalizarPartida` adjudicada liquida Elo y escribe 2 filas de historial.
17. Abandono de blancas liquida con victoria de negras.
18. Mate por tablero (RealizarMovimiento) liquida Elo.
19. Tiempo agotado (FinalizarPartidaPorTiempo) liquida Elo.
20. Idempotencia ante segunda invocación (no duplica historial).
21. **Concurrencia**: dos transacciones liquidadas en paralelo aplican el rating
    una sola vez (bloqueo FOR UPDATE + idempotencia).

## 11. Decisiones técnicas

- **Política pura en Application**: `CalculoElo` no depende de EF ni de
  repositorios; el repositorio la invoca tras adquirir los bloqueos. Testeable
  sin base de datos.
- **Bloqueo en orden de `IdUsuario`**: ambas filas se bloquean en el mismo orden
  en todas las rutas → sin deadlocks entre liquidaciones concurrentes.
- **Upsert con `ON CONFLICT DO NOTHING`**: el alta de clasificación no revienta
  la transacción si otro proceso creó la fila a la vez (la segunda espera el
  commit y luego no hace nada).
- **Idempotencia bajo bloqueo**: el chequeo de `HistorialClasificacion` ocurre
  con las filas ya bloqueadas, no antes, para que sea seguro bajo concurrencia.
- **Nunca se confía en el cliente**: el resultado se lee de la partida
  persistida; no hay endpoint de escritura de rating.
- **`LiquidarPartidaFin?` opcional**: los casos de uso previos (tests) se
  construyen igual; DI inyecta la liquidación en producción.
- **Npgsql legacy timestamp**: se reutiliza el switch global de Infrastructure
  (`Npgsql.EnableLegacyTimestampBehavior`) para `FechaCreacion`/`FechaCambio`.

## 12. Limitaciones

- Solo Elo básico: no hay clasificación por modalidad distinta a `IdSistemaClasificacion = 1`.
- `GET /api/clasificacion/usuario/{id}` no valida que el usuario exista (404 si no tiene clasificación).
- Estadísticas, rankings por categoría, historial de clasificación, rachas y
  logros son las Fases 17 y 18 (los repositorios/use cases quedan como contrato,
  sin escritura todavía).
- La ruta `FinalizarPartidaPorDesconexion` se liquida con el mismo helper que
  Abandono pero no tiene test de integración dedicado (cubierto por el código
  compartido y por el test de concurrencia).

## Verificación

- Build: **0 warnings, 0 errors**.
- Tests: **289/289 Passed** (100%).
- Índice único aplicado a la base real y presente en el SQL normalizado.