# Fase 12 — Partida en tiempo real: movimientos, persistencia y sincronización

Alcance: mover piezas a través de SignalR con validación en
Chess.Domain/Chess.Application, persistencia y notificación por grupo.
**No** se implementa todavía: reloj, abandono, desconexión=abandono, tablas
por repetición/50 movimientos/material insuficiente, replay UI, ranking,
estadísticas, logros, frontend Vue, Nginx, Cloudflare, Redis, escalado
distribuido. `Chess.Domain` intacto.

## Decisiones

### 12.1 Flujo del movimiento
`ChessHub.RealizarMovimientoAsync` → `RealizarMovimiento` (Application)
→ `Chess.Domain` valida (posición reconstruida desde el FEN del último
movimiento, decisión Fase 6) → persiste `Movimiento` + opcional finalizar
`Partida` → notifica al grupo `partida:{id}` con el evento estable
`MovimientoAplicado`. El servidor determina el estado real: la petición solo
lleva `IdPartida/Origen/Destino/Promocion?`. IdUsuario, color, FEN o
resultado siempre vienen del token/BD/motor.

### 12.2 Reconstrucción de la posición
`EstadoTablero.CargarAsync` (interno a Application) trae el último
`Movimiento` (`OrdenDescendente por Numero`) y reconstruye el `Game` desde
su `FEN`; sin movimientos, `Game.Initial()`. Una sola fila de tablero vive en
memoria; la única representación persistente es el FEN por movimiento. No se
creó tabla de tablero.

### 12.3 Variante exacta del movimiento desde el dominio
Para que enroque/captura-al-paso/promoción se reconozcan con su variante
exacta en el motor (el cliente solo escribe `e1g1`, `e5d6`, `d7d8q`), el
caso de uso toma la posición actual y filtra los movimientos legales por
`From/To/Promotion` del cliente, quedándose con la `Move` que el dominio ya
marcó (`Castling`, `IsEnPassant`, `Promotion`). No se duplica la lógica del
motor. El `MovimientoDto.Notacion` sigue siendo el UCI (`e1g1`, `e5d6`,
`d7d8q`) con la clasificación correspondiente en `TipoMovimiento` (decisión
Fase 6). SAN sigue pendiente deliberadamente (no es necesario para el flujo
online).

### 12.4 Concurrencia: `FOR UPDATE` sobre `Partida`
Dos requests simultáneos sobre la misma partida no pueden corromper el
historial:

1. `RealizarMovimiento` abre UNA transacción vía `ITransaccionBaseDatos`.
2. Dentro del DbContext compartido, `ObtenerPorIdConBloqueoAsync` ejecuta
   `SELECT … FROM "Partida" WHERE "Id"=… FOR UPDATE`: la segunda
   transacción espera.
3. Ambos leen el estado (turno, último FEN) **después** de adquirir el
   bloqueo, por lo que el "perdedor" ve el tablero ya actualizado: si intentó
   mover sobre el mismo turno, recibe `TurnoIncorrecto`/`MovimientoIlegal`/
   `PartidaTerminada` sin producir un `Numero` duplicado.
4. La unicidad `(IdPartida, Numero)` (índice `Movimiento_IdPartida_Numero_idx`
   Preexistente) es la última línea: si se violara, `AgregarAsync` traduce el
   `PostgresException 23505` a `ConflictoConcurrenciaException`
   (Application-level, EF-free) y el caso de uso lo mapea a
   `ErrorCode.ConflictoConcurrencia`. Todo dentro de la misma transacción ⇒
   ante error, rollback total y el FEN del último movimiento persistido sigue
   coherente con `Partida.Estado`.

Verificado en test de integración (`Dos_movimientos_concurrentes_no_duplican_numero_ni_corrompen`)
y en test de hub (`Dos_invocaciones_simutaneas_del_mismo_jugador_no_duplican`).

### 12.5 Notificación SignalR
El evento se envía **después** de confirmar la transacción PostgreSQL, nunca
antes. Contrato estable (sin EF): `{ idPartida, numero, notacion, idUsuario,
color, fen, estado, resultado, motivoFinalizacion, turno }`. El cliente
deserializa camelCase y deriva color con `.ToString()` (misma regla de
serialización de Fase 10: `"White"/"Black"`, estado como nombre de enum).

### 12.6 Grupos y autorización
`UnirseAPartidaAsync` valida partida existente + participante (vía el mismo
camino `ObtenerEstadoPartida`) antes de `Groups.AddToGroupAsync`
`partida:{idPartida}`. La pertenencia al grupo no sustituye la autorización:
cada `RealizarMovimientoAsync` vuelve a verificar participante y turno en la
BD. Un no participante recibe `{ exito:false, codigoError:"UsuarioNoParticipante" }`
y no se emiten eventos.

### 12.7 Contratos

| Miembro | Dirección | Tipo |
|---|---|---|
| `UnirseAPartidaAsync(idPartida)` | cliente→hub | `Task<RespuestaEntradaPartida>` |
| `RealizarMovimientoAsync(request)` | cliente→hub | `Task<RespuestaMovimiento>` |
| `MovimientoAplicado` | hub→grupo | evento `MovimientoAplicadoEvento` |

`MoverPiezaSolicitud { idPartida, origen, destino, promocion? }`.
Respuesta de movimiento: `{ exito, error?, codigoError?, evento? }` — cuando
`exito=false` no hay evento, y el código permite que el cliente reaccione sin
string-matching sobre mensajes.

### 12.8 Errores
Casilla mal formada → `CasillaInvalida`; mal movimiento →
`MovimientoIlegal`; mueve quién no toca → `TurnoIncorrecto`; partida
inexistente → `PartidaNoEncontrada`; no participante →
`UsuarioNoParticipante`; terminada → `PartidaTerminada`; promoción inválida →
`MovimientoMalFormado`; conflicto de persistencia →
`ConflictoConcurrencia`. Errores de negocio → `Result` devuelto por
Application (sin excepciones); el hub los reporta como `{ exito:false,
codigoError }`.

### 12.9 Finalización por dominio
Cuando el motor declara JaqueMate/Ahogado tras el movimiento, la transacción
marca `Partida.IdEstadoPartida=Finalizada`, `IdResultadoPartida` y
`IdMotivoFinalizacionPartida` (catálogos existentes, sin tablas nuevas).
Reglas de abandono/tiempo/tablas quedan fuera (catálogos ya preparados).

## Archivos creados
- `src/Chess.Application/Abstractions/Persistence/ConflictoConcurrenciaException.cs`
- `src/Chess.Application/Contracts/RealizarMovimientoResultado.cs`
- `tests/Chess.Tests/Api/PartidaRealTimeTests.cs` (6 tests)

## Archivos modificados
- `src/Chess.Api/Hubs/ChessHub.cs`: inyección de `RealizarMovimiento` y
  `ObtenerEstadoPartida`, `UnirseAPartidaAsync`, `RealizarMovimientoAsync`,
  contratos expuestos y evento `MovimientoAplicadoEvento`.
- `src/Chess.Api/Program.cs`: registro DI de `RealizarMovimiento` /
  `ObtenerEstadoPartida`.
- `src/Chess.Application/Abstractions/ApplicationError.cs`: +`ConflictoConcurrencia`,
  +`MovimientoMalFormado` (apéndice al final del enum).
- `src/Chess.Application/Abstractions/Persistence/IPartidaRepository.cs`:
  +`ObtenerPorIdConBloqueoAsync` (FOR UPDATE del lado Infrastructure).
- `src/Chess.Application/CasosDeUso/Partidas/RealizarMovimiento.cs`: todo
  reescritura transaccional con lock de fila y selección de la
  `Move` legal exacta del motor (enroque/en-passant/promoción)
  `MovimientoAplicado` ahora se devuelve junto al
  `PartidaEstadoDto`; manejo de `ConflictoConcurrenciaException`.
- `src/Chess.Infrastructure/Persistence/Repositories/PartidaRepository.cs`:
  implementación de `ObtenerPorIdConBloqueoAsync` con
  `FromSqlInterpolated … FOR UPDATE`.
- `src/Chess.Infrastructure/Persistence/Repositories/MovimientoRepository.cs`:
  traduce el 23505 del índice único a `ConflictoConcurrenciaException`.
- `tests/Chess.Tests/Application/Fakes/Fakes.cs`: `FakePartidaRepository`
  implementa `ObtenerPorIdConBloqueoAsync`.
- `tests/Chess.Tests/Application/Partidas/RealizarMovimientoTests.cs`:
  adaptación a `PartidaEstado` anidado; +Enroque_se_persiste,
  +Captura_al_paso_se_persiste, +Ahogado_finaliza_la_partida,
  +Conflicto_de_concurrencia_se_mapea.
- `tests/Chess.Tests/Infrastructure/IntegracionPartidasTests.cs`:
  adaptación a `PartidaEstado` anidado; +`Dos_movimientos_concurrentes_no_duplican_numero_ni_corrompen`.

## Tests agregados
1. Application: enroque, captura al paso, ahogado, conflicto de concurrencia
   (4) + los existentes conservados (10).
2. Integration (PostgreSQL real): concurrencia serializa y no duplica Numero,
   estado coherente, sin corrupción. Todo lo previo (6) sigue pasando.
3. Hub (API real, `ApiPruebaFactory`): estado inicial al entrar, no
   participante entra y mueve, movimiento válido notifica al oponente,
   ilegal y fuera de turno no emiten evento, identidad del token prevalece
   aunque el body traiga `idUsuario` ajeno, dos invocaciones simultáneas
   del mismo jugador serializan.

## Verificación manual (API viva + WebSocket real)
Cliente .NET oficial contra `http://127.0.0.1:5199`, matchmaking HTTP +
`ChessHub` real:
```
Usuarios A=600 (blancas), B=601, C=602
Partida creada: id=188
  ✔ [1] A se une y ve estado inicial (color=White)
  ✔ [2] B se une (color=Black)
  ✔ [3] C rechazado (El usuario no participa en esta partida.)
  ✔ [4] C sin permiso para mover (UsuarioNoParticipante)
  ✔ [5] mover fuera de turno rechazado (TurnoIncorrecto)
  ✔ [6] movimiento ilegal rechazado (MovimientoIlegal)
  ✔ [7] 1.f3
  ✔ [8] B recibe el evento de 1.f3
  ✔ [9] 1...e5
  ✔ [10] 2.g4
  ✔ [11] 2...Dh4# aplicada: estado=Finalizada, resultado=VictoriaNegras,
        motivo=JaqueMate
  ✔ [12] A recibió todos los eventos (4 movimientos)
  ✔ [13] post-mate rechazado (partida ya finalizada)
```

El motor conserva sus decisiones en PostgreSQL:
- `Movimiento` 4 filas con `Numero` 1..4, `Notacion` UCI, `FEN` progresivo
  que termina en `...6Pq/5P2/PPPPP2P/RNBQKBNR`.
- `Partida` `IdEstadoPartida=3 (Finalizada)`, resultado 2 (VictoriaNegras),
  motivo 1 (JaqueMate).

Datos manuales borrados; la BD quedó como antes de la verificación.

## Build / Tests
`dotnet build Chess.sln` → 0 warnings, 0 errores.
`dotnet test Chess.sln` → 215/215.

## Problemas pendientes (transición a la siguiente fase)
- `CancellationToken` en métodos de hub: replantear en la fase real
  (replay/reloj) con `IHubContext` fuera del dispatcher.
- SAN: pendiente regulatorio de Fase 6; Notacion sigue UCI.
- Reglas de tablas por repetición/50 movimientos/material insuficiente,
  abandono real, reloj y replay UI: fases posteriores.
- URL definitiva del frontend Vue no fijada: CORS queda con
  `http://localhost:5173` por defecto (ajuste en despliegue).
