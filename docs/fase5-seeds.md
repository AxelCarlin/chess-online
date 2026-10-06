# Fase 5 — Bootstrap y seeds de datos base

## 1. Objetivo y alcance

Llevar la base de `37 tablas / 0 filas` a un estado con los catálogos mínimos
necesarios para que el sistema pueda funcionar, más un **usuario sistema**
determinista, manteniendo:

- reproducibilidad (misma fuente, mismo resultado);
- idempotencia (ejecutar N veces no duplica);
- determinismo (IDs fijos y fecha de creación canónica);
- compatibilidad con el esquema existente (sin DDL);

Esta fase **no** implementa reglas de ajedrez, matchmaking, autenticación,
SignalR, casos de uso, controllers de negocio, frontend, ranking, logros ni
estadísticas. Solo datos de catálogo + usuario sistema.

## 2. Mecanismo elegido

**Script SQL transaccional e idempotente**: `database/seed/seed.sql`, ejecutado
con `psql -v ON_ERROR_STOP=1` vía `bash tools/phase5/run_seed.sh`.

Es el mecanismo más sencillo apropiado para la fase: los seeds son **datos**
(catálogos), la base PostgreSQL es la autoridad del modelo, y no se introduce
infraestructura nueva en la aplicación (sin "servicio de seed" en runtime, sin
migraciones, sin `EnsureCreated()` ni `Database.Migrate()`).

Cualidades del script:

- **Transaccional**: `BEGIN ... COMMIT`; cualquier error aborta la transacción
  completa (se observó en la práctica: un error en la sincronización de
  secuencias dejó la base en 0 filas).
- **Idempotente**: cada INSERT usa `ON CONFLICT ("Id") DO NOTHING`. La segunda
  ejecución insertó `0` filas en las 16 tablas (ver §7).
- **Determinista**: IDs explícitos fijos y `FechaCreacion` canónica
  `2026-10-06 00:00:00` en todas las filas.
- **Auditoría honesta**: `IdUsuarioCrea = 1` (usuario sistema) en todas las
  filas; `FechaModificacion = NULL` e `IdUsuarioModifica = NULL` (no se
  falsifica una modificación). `Estatus = 1` (activo) en todas.

## 3. Tablas seedadas (16) — valores insertados

| Tabla | Filas | Valores (Descripcion) |
|---|---|---|
| `Usuario` | 1 | Sistema (`sistema@nexsmart.com.mx`) — ver §5 |
| `EstadoUsuario` | 2 | Activo, Inactivo |
| `TipoPartida` | 1 | En línea |
| `ModalidadPartida` | 1 | Estándar |
| `ModalidadTiempo` | 4 | Bullet, Blitz, Rápida, Clásica |
| `EstadoPartida` | 3 | Pendiente, En curso, Finalizada |
| `ResultadoPartida` | 3 | Victoria Blancas, Victoria Negras, Tablas |
| `MotivoFinalizacionPartida` | 4 | Jaque mate, Abandono, Tiempo agotado, Tablas |
| `ColorPieza` | 2 | Blanco, Negro |
| `EstadoSolicitudEmparejamiento` | 3 | Pendiente, Emparejada, Cancelada |
| `Casilla` | 64 | `a1` … `h8` (ver §4) |
| `TipoPieza` | 6 | Peón, Caballo, Alfil, Torre, Dama, Rey |
| `TipoMovimiento` | 5 | Normal, Captura, Enroque, Captura al paso, Promoción |
| `TipoEventoPartida` | 4 | Partida iniciada, Movimiento realizado, Partida finalizada, Jugador desconectado |
| `TipoEventoReloj` | 3 | Reloj iniciado, Reloj pausado, Tiempo agotado |
| `SistemaClasificacion` | 1 | Elo |

**Total: 107 filas.**

### Decisión por tabla (clasificación del punto B de la spec)

- **Catálogo obligatorio** (necesario para que el modelo sea funcional desde
  hoy): `EstadoUsuario` (requerido por `Usuario.IdEstadoUsuario`), `Casilla`,
  `TipoPieza`, `ColorPieza`, `TipoMovimiento`, `EstadoPartida`,
  `MotivoFinalizacionPartida`, `ResultadoPartida`.
- **Necesario para fases posteriores ya decididas** (se seedea ahora para no
  romper el flujo cuando se implementen): `TipoPartida` (solo "En línea";
  local y contra CPU fuera de alcance), `ModalidadPartida` (solo "Estándar"),
  `ModalidadTiempo` (decisión del usuario: Bullet/Blitz/Rápida/Clásica),
  `EstadoSolicitudEmparejamiento` (fresh para el matchmaking),
  `TipoEventoPartida`, `TipoEventoReloj` (registro de eventos en tiempo real),
  `SistemaClasificacion` (Elo).
- **No seedeadas (quedan vacías, 21 tablas)**:

  - *Catálogo para fases posteriores aún sin consumidor*: `Pais` (se poblará
    cuando exista `PerfilUsuario`), `TipoRacha` y `TipoLogro` (unidades de
    negocio futuras; la spec K las deja fuera hasta que el modelo las necesite).
  - *Dato transaccional* (nunca seedear): `Partida`, `Movimiento`,
    `ParticipantePartida`, `RelojPartida`, `EventoPartida`, `EventoReloj`,
    `SolicitudEmparejamiento`, `Emparejamiento`, `ClasificacionUsuario`,
    `HistorialClasificacion`, `RegistroAuditoria`, `SesionUsuario`,
    `PerfilUsuario`, `Logro`, `LogroUsuario`, `RachaUsuario`,
    `EstadisticaJugador`.
  - *Generada por el sistema*: `ConfiguracionPartida` (los valores concretos
    de tiempo/incremento se crean por partida en el futuro; `ModalidadTiempo`
    es el catálogo que la referencia).

## 4. Casilla — las 64 casillas

La tabla `Casilla` existente tiene: `Id`, `Descripcion varchar(2)` (UNIQUE),
`CoordenadaX smallint`, `CoordenadaY smallint` + auditoría. Se respeta tal cual
(sin columnas nuevas).

| Casilla | CoordenadaX | CoordenadaY |
|---|---|---|
| `a1` (Id 1) | 1 | 1 |
| `h1` (Id 8) | 8 | 1 |
| `a8` (Id 57) | 1 | 8 |
| `h8` (Id 64) | 8 | 8 |

Convención: `Descripcion = letra(CoordenadaX) || CoordenadaY`, con X = 1..8
(a..h) e Y = 1..8. Generadas en el seed con `generate_series(1,64)`:

```sql
chr(96 + ((i - 1) % 8) + 1) || ((i + 7) / 8)   -- Descripcion a1..h8
((i - 1) % 8) + 1                               -- CoordenadaX 1..8
((i - 1) / 8) + 1                               -- CoordenadaY 1..8
```

Verificado: 64 filas, 64 descripciones únicas `[a-h][1-8]`, 8 valores
distintos por eje (1..8 ambos), sin pares (X,Y) duplicados.

## 5. Usuario sistema y resolución del primer registro

El modelo exige `Usuario.IdUsuarioCrea NOT NULL` y `Usuario` auto-referenciada
(`IdUsuarioCrea` → `Usuario.Id`). Para insertar la primera fila (que firma
todas las demás) la solución **no introduce ninguna excepción permanente** en
las reglas de auditoría:

- Se inserta un **usuario sistema determinista**: `Id = 1`,
  `Nombre = 'Sistema'`, `Correo = 'sistema@nexsmart.com.mx'` (UNIQUE),
  `IdEstadoUsuario = EstadoUsuario 'Activo'`, `Estatus = 1`,
  `IdUsuarioCrea = 1` (auto-referencia), `IdUsuarioModifica = NULL`.
- `ContrasenaHash = 'marcador-no-login-sistema'`: el usuario sistema **no
  tiene credencial de acceso** — es un marcador no validable, fuera del flujo
  de autenticación. No se crean usuarios reales de prueba.
- **Cómo se resuelve el bootstrap circular** (`Usuario` ↔ `EstadoUsuario`):
  las 122 FK del modelo se crearon `DEFERRABLE INITIALLY IMMEDIATE`. El script
  ejecuta `SET CONSTRAINTS ALL DEFERRED` al inicio de la transacción, lo que
  pospone la validación de las FK hasta el `COMMIT`. Así se puede insertar
  `Usuario` (referencia a `EstadoUsuario` inexistente aún) y `EstadoUsuario`
  (firma `IdUsuarioCrea = 1` inexistente aún) en el mismo bloque, y el `COMMIT`
  valida que ambas existan. **No se toca esquema ni se requieren privilegios
  especiales** (a diferencia de `SET session_replication_role`).

Consecuencia operativa: cualquier fila nueva en el futuro se firma con
`IdUsuarioCrea = 1`; las filas reales de jugadores usarán sus propios IDs.

## 6. Estrategia de IDs

- Las PK de todas las tablas son `integer GENERATED BY DEFAULT AS IDENTITY`,
  que **acepta valores explícitos**. El seed usa **IDs explícitos, fijos y
  secuenciales desde 1** por tabla (mapeo documentado en §3/§4). No hay código
  natural alternativo en las tablas de catálogo (todas tienen
  `Descripcion` UNIQUE, pero se priorizó el ID numérico estable para las
  referencias de las fases siguientes).
- **Sincronización de secuencias**: insertar IDs explícitos no avanza la
  secuencia identity. El seed re-sincroniza cada secuencia al `MAX(Id)` actual
  con `pg_catalog.setval(pg_get_serial_sequence('"<tabla>"', 'Id'), MAX, true)`
  (o `(1, false)` si la tabla quedara vacía). Así, el siguiente INSERT
  automático de EF Core no colisiona (`Usuario` siguiente → 2, `Casilla`
  siguiente → 65, etc.). La re-ejecución es no-op (MAX no cambia).
- Los seeds NO modifican las PK ni sus estructuras.

## 7. Ejecución y verificación de idempotencia

### Cómo ejecutar el bootstrap

```bash
bash tools/phase5/run_seed.sh
```

(requiere el contenedor `ajedrez-online-db` arriba; carga credenciales desde
`.env`, usa `psql -v ON_ERROR_STOP=1`).

### Cómo ejecutar la verificación

```bash
python3 tools/phase5/verify_seed.py
```

Comprueba: conteos esperados de las 16 tablas, 0 filas en las 21 restantes,
invariantes del usuario sistema, invariantes de `Casilla`, integridad UNIQUE
(sin duplicados en las restricciones únicas de tablas sembradas) e integridad
**FK (0 huérfanos en las 122 FK del modelo)**, y produce un snapshot de conteos
de las 37 tablas.

### Resultados observados

1. **Base vacía → seed**: aplicó 107 filas (`INSERT` 1/2/1/1/4/3/3/4/2/3/64/
   6/5/4/3/1) y sincronizó las 16 secuencias. Verificador: `RESULTADO: OK`.
2. **Seed → seed de nuevo**: segunda pasada `0` inserciones en las 16 tablas;
   verificador vuelve a dar `OK`; los snapshots de conteos de las 37 tablas son
   **idénticos** entre la primera y la segunda ejecución.
3. **FK/UNIQUE** (verificador): 27 restricciones UNIQUE sin duplicados y 0
   huérfanos en las 122 FK.
4. Un intento con error (pos-commit de sincronización) demostró la atomicidad:
   el fallo abortó y la base quedó intacta en 0 filas.

## 8. Compatibilidad con EF Core (punto Q)

- `GET /health` — `status: healthy`, `publicTables: 37`, lecturas EF reales:
  `efRead: { usuarios: 1, partidas: 0, movimientos: 0, casillas: 64,
  tipoPiezas: 6, coloresPieza: 2 }`. El endpoint se extendió en esta fase para
  incluir cuentas de catálogos sembrados (lectura mediante EF Core).
- `GET /health/model` — `status: ok`, `discrepancies: []`,
  `deleteBehaviors: NoAction`, conteos 37/345/37/27/122 idénticos EF↔PostgreSQL.
- No se modificó el esquema; no hay migraciones.

## 9. Cambios realizados

| Archivo | Cambio |
|---|---|
| `database/seed/seed.sql` | **Nuevo**: bootstrap transaccional idempotente (16 catálogos + usuario sistema + sincronización de secuencias). |
| `tools/phase5/run_seed.sh` | **Nuevo**: ejecuta el seed vía `docker compose exec … psql`. |
| `tools/phase5/verify_seed.py` | **Nuevo**: verificación de conteos, usuario sistema, Casilla, UNIQUE y FK (122). |
| `src/Chess.Api/Program.cs` | `/health` ampliado con lecturas EF de catálogos (`casillas`, `tipoPiezas`, `coloresPieza`). |
| `docs/fase5-seeds.md` | Documento actual (este). |

**No** se tocó: esquema PostgreSQL, `Chess.Domain`, configuración EF de
Infrastructure, ni se crearon migraciones / `EnsureCreated` / `Migrate`.

## 10. Problemas encontrados

1. **Sincronización de secuencias (2 intentos)**: `pg_get_serial_sequence`
   exige la columna **sin** comillas (`pg_get_serial_sequence('"Usuario"',
   'Id')`); con `'"Id"'` da `column ""Id"" does not exist`. Además el nombre de
   tabla debe pasarse ya entrecomillado (`'"Usuario"'`) — `%L` con el nombre
   plano resuelve a minúsculas y no encuentra la relación de mayúsculas. El
   error abortó la transacción completa (atomicidad comprobada).
2. **Verificador FK**: `ORDER BY dep, con, …` usaba un alias inexistente.
   Corregido a `c.conname`.

## 11. Pendientes pospuestos (fases futuras)

Bootstrap de `Pais`, `TipoRacha`, `TipoLogro` cuando existan consumidores;
estado `Expirada` en `EstadoSolicitudEmparejamiento` si el matchmaking añade
TTL; motivo `Desconexión` si el flujo de desconexión lo requiere; valores
concretos de `ConfiguracionPartida` (minutos/incremento) por partida; lógica de
rankings/logros con `ClasificacionUsuario`/`HistorialClasificacion`.