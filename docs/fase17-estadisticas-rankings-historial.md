# Fase 17 - Estadísticas, rankings e historial

## 1. Objetivo

Exponer las estadísticas de partidas del jugador a partir de una proyección
mantenida por la liquidación, el ranking paginado por sistema de clasificación y
el historial de partidas ya resuelto en la Fase 15, sin recomputar agregados ni
inventar datos.

## 2. Alcance

- **Proyección `EstadisticaJugador`** actualizada en la liquidación (T17.1), no
  recalculada al leer.
- **Repositorio real** `EstadisticasRepository` sobre navegaciones/`DbSet` de EF
  Core (`Usuarios`, `EstadisticasJugador`, `ClasificacionesUsuario`,
  `RachasUsuario`, `LogrosUsuario`) (T17.2).
- **Ranking** ordenado por `Puntuacion DESC, IdUsuario`, posición
  `(page-1)*pageSize + i + 1`, `page`/`pageSize` normalizados (1/20/≤100) (T17.3).
- **Historial** servido por `IPartidaRepository.ObtenerParticipacionesTerminadasPaginadasAsync`
  (Fase 15); se descarta el DTO/consulta duplicada `HistorialPartidaDatos` (T17.4).
- **Casos de uso y endpoints**: `ObtenerEstadisticasUsuario` con `ICurrentUser`
  (self-only, D2), `ObtenerRankingCategoria` paginado, y `MapEstadisticasEndpoints`
  enganchado en `Program.cs` (T17.5).
- **Índice único** `EstadisticaJugador(IdUsuario)` para el upsert atómico (D1).

## 3. Decisiones aplicadas (del plan aprobado)

| Decisión | Aplicación |
|---|---|
| D1 · Índice + seeds (aditivos) | Índice único `"EstadisticaJugador" ("IdUsuario")` añadido al esquema normalizado y aplicado a la base viva. Sin tablas/columnas nuevas. |
| D2 · Lectura: ranking/rating público, stats self-only | `GET /api/estadisticas/mias` deriva la identidad del token; no existe ruta con id de otro usuario. El ranking es de lectura autenticada. |
| D4 · Liquidación síncrona | La proyección de estadísticas se escribe dentro de la misma transacción de la liquidación. |

## 4. Arquitectura

```
Aplicación (Application)
 ├─ CasosDeUso/Estadisticas/
 │   ├─ ObtenerEstadisticasUsuario   Self-only vía ICurrentUser
 │   ├─ ObtenerRankingCategoria      Ranking paginado
 │   └─ ActualizarEstadisticasPartida Proyecta EstadisticaJugador tras el Elo
 ├─ CasosDeUso/Clasificacion/LiquidarPartidaFin
 │   └─ Transacción única: Elo → (si aplicó) proyección de estadísticas
 └─ Abstractions/Persistence/IEstadisticasRepository (lectura + proyección)

Infraestructura (Infrastructure)
 └─ Persistence/Repositories/EstadisticasRepository
     ├─ Lecturas con navegaciones reales (sin recomputar desde Partida)
     └─ Upsert ON CONFLICT (IdUsuario) de la proyección

API
 ├─ Endpoints/EstadisticasEndpoints  GET /api/estadisticas/mias, /ranking/{tipo}
 └─ Program.cs                        Registro de casos de uso + mapeo

Base de datos
 └─ Índice único "EstadisticaJugador" ("IdUsuario")
```

## 5. Proyección de estadísticas (T17.1)

`ActualizarDespuesDePartidaAsync(idPartida, blancas, negras, resultado)` suma una
partida jugada a cada jugador y los contadores según el resultado:

| Resultado | Blancas | Negras |
|---|---|---|
| `VictoriaBlancas` | +1 jugada, +1 ganada | +1 jugada, +1 perdida |
| `VictoriaNegras` | +1 jugada, +1 perdida | +1 jugada, +1 ganada |
| `Tablas` | +1 jugada, +1 tablas | +1 jugada, +1 tablas |

Se implementa con `INSERT … ON CONFLICT ("IdUsuario") DO UPDATE` (upsert atómico),
apoyado en el índice único de la decisión D1.

**Idempotencia sin doble conteo**: `LiquidarPartidaFin` ejecuta la proyección
**solo cuando** la liquidación Elo devolvió "aplicada". Para ello,
`IClasificacionRepository.ActualizarDespuesDePartidaAsync` ahora devuelve `bool`
(`true` = aplicó, `false` = no-op porque la partida ya estaba liquidada o no es
válida). Así, reintentos y liquidaciones concurrentes de la misma partida no
vuelven a contabilizar.

## 6. Casos de uso

### `ObtenerEstadisticasUsuario()`

1. Lee la identidad del token (`ICurrentUser`); sin usuario → `UsuarioNoAutenticado`.
2. `IEstadisticasRepository.ObtenerEstadisticasUsuarioAsync(idUsuario)`.
3. `null` = el usuario no existe → `EstadisticasNoEncontradas` (404).
   Un usuario existente sin partidas devuelve totales a cero (200).

### `ObtenerRankingCategoria(tipo, page, pageSize)`

1. `tipo` se traduce a `IdSistemaClasificacion` (`""`/`elo` → 1). Un tipo
   desconocido devuelve ranking vacío (no hay otro sistema sembrado).
2. `page`/`pageSize` normalizados; orden `Puntuacion DESC, IdUsuario`;
   posición calculada tras el `Skip/Take`.

### `ActualizarEstadisticasPartida(idPartida)`

Reutiliza la derivación de resultado/participantes de la Fase 16 y delega en
`IEstadisticasRepository.ActualizarDespuesDePartidaAsync`. Solo lo invoca
`LiquidarPartidaFin` cuando el Elo se aplicó.

## 7. Estadísticas devueltas

| Campo | Origen |
|---|---|
| `TotalPartidas` / `PartidasGanadas` / `PartidasEmpatadas` / `PartidasPerdidas` | `EstadisticaJugador` (`PartidasJugadas`, `PartidasGanadas`, `PartidasTablas`, `PartidasPerdidas`) |
| `PuntuacionTotal` | `ClasificacionUsuario.Puntuacion` (Elo); 0 si aún no tiene rating |
| `UltimaPartida` | máxima `Partida.FechaFin` de sus partidas finalizadas |
| `MejorRachaActual` / `MejorRachaHistorial` | `RachaUsuario` (máx. `ValorActual`/`ValorMaximo`); 0 sin filas (Fase 18) |
| `Logros` | `LogroUsuario` + `Logro` + `TipoLogro`; vacío sin desbloqueos (Fase 18); cada item incluye `Id`, `Meta`, `Progreso` y `Desbloqueado` (mejora M2) |

## 8. Endpoints

Todos requieren autenticación JWT.

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/estadisticas/mias` | Estadísticas del usuario autenticado (self-only) |
| GET | `/api/estadisticas/ranking/{tipo}` | Ranking paginado (`?page=1&pageSize=20`) |

- 401 `UsuarioNoAutenticado` si la solicitud no identifica al usuario.
- 404 `EstadisticasNoEncontradas` si el usuario no existe.
- Se eliminó la ruta previa `/usuario/{idUsuario}` (exponía estadísticas ajenas).

## 9. Base de datos

```sql
CREATE UNIQUE INDEX ON "EstadisticaJugador" ("IdUsuario");
```

Añadido a `database/normalized/AjedrezNothing.postgresql.sql` y aplicado a la
base de desarrollo. No hay tablas ni columnas nuevas. El índice existente
`(IdUsuario, IdSistemaClasificacion)` de `ClasificacionUsuario` sigue siendo el
que soporta el ranking.

## 10. Pruebas

Se agregaron **7 pruebas** (Fase 16 tenía 289 → ahora **296**).

### Unitarias — `ObtenerEstadisticasUsuarioTests` (3)
1. Sin usuario autenticado → `UsuarioNoAutenticado` (no se exponen stats ajenas).
2. Devuelve las estadísticas del usuario del token.
3. Usuario sin estadísticas → `EstadisticasNoEncontradas`.

### Integración contra PostgreSQL real (4)
4. La liquidación proyecta estadísticas (ganador 1/1/0, perdedor 1/0/1, Elo
   1216/1184, `UltimaPartida` no nula) y **no recontabiliza** al repetir.
5. Usuario sin partidas → totales a cero, `UltimaPartida` nula, `Logros` vacío.
6. Usuario inexistente → `null`.
7. Ranking: orden por puntuación, posiciones 1-based consecutivas, `pageSize`
   normalizado y tipo desconocido → vacío.

Además se actualizaron los tests de la Fase 16 para el nuevo retorno `bool` de
la liquidación Elo (`ActualizarClasificacionPartidaTests`, `IntegracionClasificacionTests`)
y la limpieza de integración ahora borra `EstadisticaJugador`.

## 11. Decisiones técnicas

- **Lectura de la proyección, no recomputar**: `EstadisticaJugador` es la fuente
  de los agregados; solo `UltimaPartida`, la puntuación Elo, rachas y logros se
  consultan de sus tablas.
- **`bool` como señal de aplicación**: permite ejecutar la proyección una sola
  vez sin duplicar el chequeo de idempotencia de la liquidación Elo.
- **Upsert con `ON CONFLICT`**: atómico y compatible con el bloqueo existente;
  el índice único evita filas duplicadas por jugador.
- **Sin datos falsos**: rachas y logros devuelven 0/vacío mientras la Fase 18 no
  los pueble; los tipos de ranking no sembrados devuelven vacío en lugar de
  inventar categorías.
- **Se descarta `HistorialPartidaDatos`**: el historial ya lo sirve la Fase 15
  (`HistorialPartidas` en `/api/partidas/historial`).

## 12. Limitaciones

- Solo existe el sistema Elo (`IdSistemaClasificacion = 1`); el ranking por
  modalidad queda para un sistema adicional.
- Rachas y logros se muestran a cero/vacíos hasta la Fase 18.
- El ranking no tiene índice dedicado sobre `Puntuacion`; aceptable a la escala
  actual (documentado como migración futura).

## Verificación

- Build: **0 errores** (2 warnings preexistentes en `PartidaRepository`, ajenos).
- Tests: **296/296 Passed** (100%), incluida la integración contra PostgreSQL.
- Índice único aplicado a la base real y presente en el SQL normalizado.
