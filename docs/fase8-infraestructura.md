# Fase 8 — Chess.Infrastructure: repositorios reales, hashing y PostgreSQL

Capa de persistencia real sobre el esquema database-first de Fase 4/5
(PostgreSQL vía Npgsql + EF Core) y el hashing real de contraseñas. Implementa
los contratos de `Chess.Application` sin añadir abstracciones: los 4
repositorios orientados a tareas, una ayuda concreta de transaccionalidad y el
hasher KDF. Cierra el ciclo de la transición de estados de partida exigida:
**EN CURSO → EN CURSO (movimiento) / FINALIZADA + resultado** de forma atómica.

## Estructura

```
src/Chess.Infrastructure/
├── DependencyInjection.cs               AddChessInfrastructure (DbContext + repos + hasher + tx)
├── Seguridad/
│   └── ContrasenaHasher.cs              PBKDF2-HMAC-SHA256 (BCL, sin paquetes extra)
└── Persistence/
    ├── ChessDbContext.cs                (existente)
    ├── Mapeos.cs                        Traducciones deterministas dominio/catálogo ↔ ids de BD
    ├── Configurations/                  (existente)
    └── Repositories/
        ├── UsuarioRepository.cs
        ├── PartidaRepository.cs
        ├── MovimientoRepository.cs
        ├── EmparejamientoRepository.cs
        └── TransaccionBaseDatos.cs      BeginTransaction de EF Core (single DbContext scoped)
```

## Mapeos de frontera (Entity ↔ *Datos)

Cada repositorio traduce la forma de frontera de Application (`*Datos`) a las
entidades EF sin exponer la BD. Los catálogos se mapean con `Mapeos`, que
materializa los ids fijos de los seeds de Fase 5 (sin consultas extra):

| Traducción | Regla |
|---|---|
| `Color` ↔ `ColorPieza.Id` | `(int)Color + 1` → Blanco=1, Negro=2 |
| `PieceType` ↔ `TipoPieza.Id` | Pawn=1, Knight=2, Bishop=3, Rook=4, Queen=5, King=6 (el enum del dominio NO coincide con el orden del catálogo) |
| `TipoMovimiento` ↔ `TipoMovimiento.Id` | casting directo (1..5, alineados con seed) |
| `EstadoPartida`/`Resultado`/`Motivo` ↔ ídem | casting directo (1..3 / 1..3 / 1..4, alineados) |
| `EstadoSolicitudEmparejamiento` ↔ ídem | casting directo (1..3) |
| Casilla ↔ `Casilla.Id` | orden file-major del seed: «e2» → `(2-1)*8+5=13`, «e4» → 29, «h8» → 64. Usa `Square.TryParse` del dominio y se validó con consulta real a la BD (`e2=13`, `e4=29`) |

La casilla se persiste por id (FK real) y se devuelve por nombre algebráico,
como esperan los casos de uso. El FEN viaja con cada movimiento (decisión Fase
6): la última posición se reconstruye leyendo el último registro.

## Transaccionalidad (8.3)

Requisito del usuario: el flujo de transición debe ser atómico — la
persistencia del movimiento no puede quedar huérfana si falla la actualización
de la partida. Se resolvió **dentro de Infrastructure**, sin `IUnitOfWork` ni
capas artificiales (prohibición de Fase 7):

- `ITransaccionBaseDatos` (`Chess.Application/Abstractions/Persistence`): única
  operación `EjecutarEnTransaccionAsync<T>(Func<Task<T>>)`. NO es un
  unit-of-work: no administra repositorios, cambios pendientes ni SaveChanges;
  solo delimita la transacción.
- `TransaccionBaseDatos` (Infrastructure): materializa el límite con
  `DbContext.Database.BeginTransactionAsync` sobre el **mismo `ChessDbContext`
  scoped que comparten los repos** (registrados todos scoped en
  `AddChessInfrastructure`). Si la operación lanza, el `await using` revierte
  la transacción completa.

Casos de uso que ahora persisten en una transacción (cada uno compone varias
escrituras):

| Caso de uso | Escrituras atómicas |
|---|---|
| `RealizarMovimiento` | [leer último FEN] + insertar `Movimiento` + (si el tablero terminó) actualizar `Partida` a FINALIZADA con resultado/motivo |
| `CrearPartida` | insertar `Partida` + 2 `ParticipantePartida` (sin partida huérfana si falla un participante) |

El test `Transaccion_revierte_el_movimiento_si_falla_la_actualizacion_de_partida`
lo prueba contra PostgreSQL real: inserta el movimiento y fuerza una violación
de FK en la segunda escritura; tras la excepción, el movimiento NO quedó
persistido y la partida sigue EN CURSO.

## Contraseñas (8.2)

`ContrasenaHasher` implementa `IContrasenaHasher` con **PBKDF2-HMAC-SHA256**
(`Rfc2898DeriveBytes.Pbkdf2`, BCL — sin paquetes de terceros), NO un hash
simple ni casero:

- Sal aleatoria de 16 bytes (`RandomNumberGenerator`), clave derivada de 32
  bytes, **210.000 iteraciones** (rango OWASP).
- Formato autocontenido `pbkdf2-sha256$iteraciones$sal$derivada` (Base64): subir
  iteraciones en el futuro no invalida hashes existentes.
- Verificación con comparación en tiempo constante
  (`CryptographicOperations.FixedTimeEquals`) y rechazo seguro (sin excepciones)
  de hashes corruptos o ajenos — incluido el marcador `marcador-no-login-sistema`
  del usuario sistema, que nunca permite iniciar sesión.

## Decisión de timestamps (Npgsql 6+)

El esquema database-first usa `timestamp without time zone`; los casos de uso
escriben `DateTime.UtcNow` (Kind=Utc), que Npgsql moderno rechaza en ese tipo.
`AddChessInfrastructure` activa
`Npgsql.EnableLegacyTimestampBehavior = true` (comportamiento previo: ignora
Kind) de forma centralizada para que API y tests compongan el mismo
comportamiento. Alternativa (timestamptz / DateTimeOffset) implicaría migrar el
esquema, fuera de alcance.

## Cambios en Application (los mínimos)

`RealizarMovimiento` y `CrearPartida` reciben ahora `ITransaccionBaseDatos`
(inyectada con un fake trivial en los tests de Fase 7). Nada más cambió: los
contratos `*Datos` son idénticos y el resto de los casos de uso no se tocó.

## Tests de integración (nuevos, `tests/Chess.Tests/Infrastructure/`)

Colección `Postgres` con fixture que compone la DI real de Infrastructure y
verifica la conectividad con un mensaje claro si la BD no está arriba. Cada
test crea datos únicos (sufijo GUID en correos/códigos) y los limpia en orden
de FKs. Requiere el contenedor local (`docker compose up -d`).

| Archivo | Cubre |
|---|---|
| `ContrasenaHasherTests` | round-trip, sal aleatoria, rechazo de clave incorrecta, hashes corruptos/marcador (sin BD) |
| `IntegracionUsuariosTests` | registro+login reales, correo duplicado (app-level y por índice único), sistema sin login |
| `IntegracionPartidasTests` | crear partida + historial, movimiento persiste UCI/casillas/FEN, **mate del pastor → EN CURSO→FINALIZADA + VictoriaNegras/JaqueMate** y bloqueo de nuevas jugadas, abandono/finalización de sistema, **rollback transaccional** |
| `IntegracionEmparejamientoTests` | solicitud pendiente (sin duplicados) → cancelación; solicitud emparejada que expone la partida resultante |

Totales: **141 pruebas en verde** (125 previas + 16 nuevas), build **0 errores /
0 warnings**.

## Verificaciones

- `dotnet build Chess.sln` → Build succeeded, 0 warnings / 0 errors.
- `dotnet test Chess.sln` → 141 passed, 0 failed.
- `Chess.Application` sigue dependiendo solo de `Chess.Domain` (sin EF,
  Npgsql ni web frameworks).
- Tras la corrida, la BD queda como empezó (solo seeds: 64 casillas, usuario
  sistema) — los tests limpian sus filas.

## Pendientes (se documentan, no se deciden aquí)

- **Autenticación real en `Chess.Api`**: Identidad persistente (JWT/sesión) e
  identificación en SignalR; el backend NO debe confiar en `{ "idUsuario": … }`
  que llegue del cliente. Verificado hoy: el usuario sistema no puede loguearse.
- **Motor de emparejamiento**: el cruce de solicitudes compatibles que crea
  `Emparejamiento` + partida (solicitud A pendiente → solicitud B → cruce) es un
  componente posterior. El contrato ya deja el vínculo solicitud→partida listo
  (`BuscarEmparejamientoPorSolicitudAsync`).
- `IdUsuarioModifica` en actualizaciones usa al creador de la partida mientras
  no exista identidad real de sesión (mismo motivo que lo anterior).
- Apagado de la autenticación del login es explícito en Fase 3 (sin JWT);
  se reanudará con la API.