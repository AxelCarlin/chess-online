# Fase 7 — Chess.Application: contratos y casos de uso base

Capa de orquestación sobre el motor de `Chess.Domain` (Fase 6). Define los
casos de uso y contratos que después consumirán `Chess.Api` (HTTP/BFF),
SignalR e `Chess.Infrastructure` (persistencia). No hay aquí EF Core,
PostgreSQL, ASP.NET, SignalR ni autenticación real.

## Estructura

```
src/Chess.Application/
├── Abstractions/               Result, ApplicationError + ErrorCode, IContrasenaHasher
│   └── Persistence/            Contratos de repositorios (datos de frontera)
├── Catalogos/                  Enums conceptuales alineados con los seeds (1:1)
├── Contracts/                  DTOs para API/cliente
└── CasosDeUso/
    ├── Usuarios/               RegistrarUsuario, IniciarSesion
    ├── Emparejamiento/         Solicitar, Cancelar, Consultar estado
    ├── Partidas/               Crear, ObtenerEstado, RealizarMovimiento,
    │                           Abandonar, Finalizar + EstadoTablero (helper)
    ├── Replay/                 ObtenerMovimientos, ObtenerEstadoPorMovimiento
    └── Historial/              ConsultarPartidasUsuario
```

## Resultados explícitos

Todos los casos de uso devuelven `Result` / `Result<T>` (`Chess.Application.
Abstractions`). Los errores normales de negocio NO lanzan excepciones: quedan
codificados en `ErrorCode`, listos para que la capa API los convierta a
HTTP/SignalR. Situaciones cubiertas: usuario inexistente, correo ocupado,
credenciales inválidas, emparejamiento no encontrado, solicitud duplicada o ya
atendida, partida no encontrada/terminada/no en curso, usuario no participante,
movimiento ilegal, turno incorrecto, casilla inválida, movimiento de replay no
encontrado.

## Contratos de persistencia (por qué existen)

No hay `IRepository<T>` ni genéricos. Los tres repositorios representan
necesidades reales de los casos de uso, con métodos orientados a tareas y no
CRUD:

| Contrato | Necesidad |
|---|---|
| `IUsuarioRepository` | crear usuario, validar correo único e identidad para login |
| `IPartidaRepository` | crear/actualizar partidas, participantes e historial |
| `IMovimientoRepository` | último FEN (para reconstruir posición), lista, por número, guardar |
| `IEmparejamientoRepository` | solicitudes pendientes, cancelar, consultar y recuperar la partida resultante |
| `IContrasenaHasher` | hashing de contraseñas (implementación KDF real vendrá con infraestructura) |

Los tipos `UsuarioDatos`, `PartidaDatos`, `ParticipantePartidaDatos`,
`ParticipacionPartidaDatos`, `MovimientoDatos`, `SolicitudEmparejamientoDatos`
y `EmparejamientoDatos` son la forma de frontera de la persistencia: NO son
entidades EF ni DTOs de API. La casilla se expresa por nombre algebráico y la
pieza/tipo por tipos del dominio; Infrastructure mapeará a `Casilla`,
`ColorPieza`, `TipoPieza`, etc.

## DTOs

| DTO | Para qué |
|---|---|
| `UsuarioDto` | registro / inicio de sesión (identidad) |
| `SolicitudEmparejamientoEstadoDto` | estado de la solicitud + partida si ya emparejó |
| `PartidaEstadoDto` | estado vivo (id, código, estado, resultado, color del usuario, turno, FEN, halfmove, fullmove, jaque, terminada) |
| `PartidaResumenDto` | historial del usuario |
| `MovimientoDto` | replay: número, notación, FEN, jugador y color |

Nota sobre `PartidaEstadoDto`: no hay una segunda representación de tablero;
`DesdeTablero` proyecta el `Game` del dominio (una sola fuente de verdad).

## Movimiento (flujo orquestado)

`RealizarMovimiento` NO duplica reglas de ajedrez:

```
cargar partida y participante
→ reconstruir Game/tablero desde el último FEN (EstadoTablero)
→ verificar partida en curso, participante y turno del jugador
→ validar jugada en el dominio (Game.Validate) → error mov_ilegal si no
→ aplicar (Game.MakeMove) → persistir MovimientoDatos (Numero siguiente, FEN resultante)
→ si el tablero quedó en jaque mate o ahogado: finalizar la partida
  (Estado=Finalizada, Resultado y Motivo según el motor)
```

El abandono y la adjudicación (tiempo, tablas por acuerdo) son casos de uso
propios que NO pasan por el motor: son decisiones de aplicación.

## Replay

Se respeta la decisión de Fase 6: el FEN viaja con cada movimiento. La
aplicación solo pide lista/movimiento por número y expone el FEN asociado; no
existe una segunda representación de tablero.

## Pruebas (50 casos nuevos, total 125)

Fakes en memoria simples (`tests/Chess.Tests/Application/Fakes`), sin librería
de mocking:

- RegistrarUsuario: válido (hash + usuario sistema), correo duplicado, vacíos.
- IniciarSesion: correcto, usuario inexistente, credenciales inválidas.
- Emparejamiento: solicitar (válido, duplicado, usuario inexistente), cancelar
  (válido, ajeno, no existe, ya atendida), consultar (pendiente, emparejada con
  partida, ajeno, no existe).
- CrearPartida: válido (código, 2 participantes, FEN inicial), mismos jugadores,
  jugador inexistente.
- ObtenerEstadoPartida: inicial, con movimientos, inexistente, no participante.
- RealizarMovimiento: válido y persistido, ilegal, turno incorrecto, casilla
  inválida, partida inexistente/finalizada, no participante, tablero ya
  terminado, jaque mate que finaliza la partida, promoción persistida.
- AbandonarPartida: victoria al rival, inexistente, finalizada, no participante.
- FinalizarPartida: sistema (tiempo), participante, no participante, inexistente,
  ya finalizada.
- Replay: lista ordenada, estado por número, número inexistente, partida inexistente.
- Historial: resúmenes con color, usuario sin partidas.

FENs clave validados con el motor (ver `/tmp/opencode/fentest`):
- Tras 1.f3 e5 2.g4 → `rnbqkbnr/pppp1ppp/8/4p3/6P1/5P2/PPPPP2P/RNBQKBNR b KQkq g3 0 2`
- Dd8-h4# → `rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3`
- Promoción d7-d8=D → `3Qk3/8/8/8/8/8/8/4K3 b - - 0 1`

Nota: el FEN de mate usado en Fase 6 (`...ppp1pppp/.../6Pq/...`) era una
plantilla no consistente como juego real; para Fase 7 se usó el FEN real de la
secuencia 1.f3 e5 2.g4 Dd8-h4# producido y verificado por el motor. No hubo
defecto en `Chess.Domain`.

## Verificaciones

- `dotnet build Chess.sln`: 0 errores, 0 warnings.
- `dotnet test Chess.sln`: Failed: 0, Passed: 125 (75 Domain + 50 Application).
- `Chess.Domain` sin dependencias; compila en solitario (csproj sin
  `PackageReference`).
- `Chess.Application` referencia únicamente `Chess.Domain`; sin Infrastructure,
  ASP.NET Core, EF Core, Npgsql ni SignalR (las únicas menciones están en
  comentarios de documentación).

## Pendientes / decisiones

- `Notacion` de `Movimiento` es provisional (UCI del motor); SAN definitiva se
  difiere (misma decisión de Fase 6).
- `Codigo` de partida: 8 hex del Guid; unicidad garantizada por la BD. Si en la
  fase de persistencia llega a chocar, se reintenta (aún no implementado).
- Login devuelve identidad, NO token/sesión (JWT y SesionUsuario son fase de API).
- El motor que cruza solicitudes de emparejamiento y dispara `CrearPartida` es
  un componente posterior.
- Reloj/control de tiempo: el DTO de estado expone counters del motor; los
  `RelojPartida`/`EventoReloj` se resolverán en la fase de control de tiempo.
- `FinalizarPartida` admite adjudicación de sistema (`IdUsuario = null`).
- `ConsultarPartidasUsuario` aún no trae el nombre del rival (requiere join con
  `Usuario`; es un dato de presentación que puede pedir la API más adelante).