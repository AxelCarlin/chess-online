# Fase 13 — Reloj de partida y finalización por tiempo

Alcance: control de tiempo en el servidor, cálculo de reloj con ancla temporal UTC,
incremento por jugada, detección de timeout (bajo demanda y con watchdog en segundo plano),
persistencia en `RelojPartida` y `EventoReloj`, y notificación en tiempo real vía SignalR.

**No** se implementa todavía: frontend Vue, replay UI, ranking, estadísticas, logros,
tablas por repetición/50 movimientos/ofertas, abandono manual, desconexión como abandono,
Nginx, Cloudflare, Redis. `Chess.Domain` intacto e independiente de tiempo.

---

## 1. Interpretación de ModalidadTiempo y Modelo de Datos
Se utilizaron exclusivamente los catálogos y tablas existentes sembrados en `seed.sql`:
- **`ModalidadTiempo`**:
  - `1`: Bullet (ej. 1m o 3m)
  - `2`: Blitz (ej. 3m o 5m)
  - `3`: Rápida (ej. 10m o 15m)
  - `4`: Clásica (ej. 30m o más)
- **`ConfiguracionPartida`**: define `TiempoInicial` (segundos), `Incremento` (segundos) e `IdModalidadTiempo`.
- **`RelojPartida`**: fila única por partida con `TiempoInicial`, `Incremento`, `TiempoBlanco`, `TiempoNegro`.
- **`TipoEventoReloj`**:
  - `1`: Iniciado (arranque del reloj del bando activo)
  - `2`: Pausado (detención tras completar jugada)
  - `3`: Tiempo agotado (caída de bandera)
- **`EventoReloj`**: historial cronológico de cambios de reloj (`IdUsuario`, `IdTipoEventoReloj`, `TiempoRestante`, `FechaEvento`).

---

## 2. Fuente de Verdad y Estrategia de Cálculo Temporal
El servidor es la única autoridad sobre el tiempo; nunca se confía en contadores enviados por el cliente.
- **Ancla temporal**: El último `EventoReloj.FechaEvento` registrado (o `Partida.FechaInicio` al comenzar).
- **Cálculo de tiempo consumido**:
  $$\text{transcurrido} = \max(0, \lfloor (\text{ahora} - \text{ancla}).\text{TotalSeconds} \rfloor)$$
  $$\text{restanteActivo} = \max(0, \text{tiempoBase} - \text{transcurrido})$$
- **Zona horaria**: Todos los cálculos y marcas temporales se realizan en UTC (`DateTime.UtcNow`).
- **Interpolación en cliente**: El DTO `EstadoRelojDto` provee los tiempos calculados y `FechaServidor` para que el frontend interpole de forma visual sin desincronizarse.

---

## 3. Integración con Movimientos y Transaccionalidad
El flujo dentro de `RealizarMovimiento` es completamente atómico:
1. `BEGIN` transacción en PostgreSQL con `SELECT ... FOR UPDATE` sobre la fila de la `Partida`.
2. Reconstrucción del tablero y evaluación previa de timeout:
   - Si el bando activo agotó su tiempo, no se ejecuta la jugada; se finaliza la partida por `TiempoAgotado`, se persiste el evento y se notifica al grupo.
3. Validación de la jugada contra el motor (`Chess.Domain`).
4. Inserción del `Movimiento`.
5. Actualización del reloj:
   - Se descuenta el tiempo consumido al bando que movió.
   - Se le suma el `Incremento`.
   - Se registra evento `Pausado` para quien movió.
   - Se registra evento `Iniciado` para el rival con su tiempo restante actual.
6. Si la jugada fue mate o ahogado, se finaliza la partida.
7. `COMMIT` de la transacción.
8. Notificación SignalR a los clientes del grupo `partida:{id}` solo después del commit.

---

## 4. Detección de Timeout y Watchdog
El backend no depende exclusivamente de un temporizador en memoria ni de que un cliente envíe una petición:
- **Detección perezosa**: Cualquier jugada o consulta verifica si el reloj expiró.
- **`TimeoutPartidaWatchdog`**: `BackgroundService` mínimo de ASP.NET Core que periódicamente (~1s) consulta partidas `EnCurso` e invoca de forma segura `FinalizarPartidaPorTiempo`.
- **Idempotencia y concurrencia**: `FinalizarPartidaPorTiempo` utiliza el mismo bloqueo transaccional (`FOR UPDATE`), previniendo doble finalización o colisiones con jugadas en tránsito.
- **Resultado coherente**:
  - Tiempo agotado de Blancas $\to$ `VictoriaNegras`.
  - Tiempo agotado de Negras $\to$ `VictoriaBlancas`.

---

## 5. Contratos SignalR
Eventos emitidos en el grupo `partida:{id}`:
- **`EstadoRelojActualizado`**:
  `{ idPartida, tiempoBlancoRestante, tiempoNegroRestante, colorActivo, estado, resultado, fechaServidor }`
- **`RelojAgotado`**:
  `{ idPartida, estado, resultado, motivoFinalizacion, colorPerdedorPorTiempo, fen, fechaServidor }`
- **`UnirseAPartidaAsync`**: Devuelve `PartidaEstadoRespuesta` incluyendo el objeto anidado `Reloj` con el estado y tiempos iniciales/actuales.

---

## 6. Verificación de Arquitectura
- **`Chess.Domain`**: 0 referencias a SignalR, HTTP o infraestructura. Sin dependencias temporales acopladas.
- **`Chess.Application`**: 0 referencias a ASP.NET Core, EF Core o SignalR. Casos de uso `CrearPartida`, `RealizarMovimiento`, `ObtenerEstadoPartida`, `FinalizarPartidaPorTiempo`.
- **`PostgreSQL`**: Fuente de verdad persistente (`RelojPartida`, `EventoReloj`, `Partida`, `Movimiento`).

---

## 7. Resultados de Pruebas
- **`dotnet build Chess.sln`**: 0 Warnings, 0 Errores.
- **`dotnet test Chess.sln`**: **232/232 pruebas superadas** (100% pasando).
  - Tests unitarios de dominio y aplicación (reloj, decremento, incremento, timeouts, finalizaciones).
  - Tests de persistencia e integración con PostgreSQL real (`IntegracionPartidasTests`).
  - Tests en tiempo real con SignalR (`PartidaRealTimeTests`, incluyendo flujo end-to-end de partidas con reloj y timeout).
