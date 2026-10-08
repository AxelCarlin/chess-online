# Fase 15 - Historial y Replay de Partidas

## 1. Objetivo

Implementar la funcionalidad de historial de partidas y replay histórico para usuarios autenticados, siguiendo los principios de Clean Architecture y respetando estrictamente que el FEN persistido es la fuente histórica de verdad.

## 2. Alcance

- **Historial**: Consultar partidas terminadas en las que participa el usuario autenticado, con paginación.
- **Detalle**: Obtener información detallada de una partida terminada (restringido a participantes).
- **Replay**: Obtener secuencia completa de movimientos con FEN persistido para reproducción histórica.
- **Acceso restringido**: Solo participantes pueden consultar sus partidas. No se revela información a usuarios no participantes.
- **Sin modificaciones de BD**: No se agregaron migraciones, tablas o columnas nuevas.

## 3. Arquitectura

Se mantiene la arquitectura en capas existente (Domain, Application, Infrastructure, Api). Se agregaron:

### Application - Casos de Uso
- `HistorialPartidas`: Caso de uso para consultar historial paginado de partidas terminadas del usuario autenticado.
- `ObtenerDetallePartida`: Caso de uso para obtener detalle de una partida (restringido a participantes).
- `ObtenerReplayPartida`: Caso de uso para obtener secuencia de replay con FENs persistidos.

### Application - Contratos/DTOs
- `Paginado<T>`: Wrapper genérico para respuestas paginadas.
- `PartidaDetalleDto`: DTO para detalle completo de partida.
- `MovimientoReplayDto`: DTO para movimiento en secuencia de replay.
- `ReplayPartidaDto`: DTO para respuesta completa de replay.
- `ParticipacionConConfiguracion`: Registro para transportar Partida + Color + Configuración.

### API - Endpoints
- `PartidasEndpoints`: Nuevos endpoints REST bajo `/api/partidas` con autorización JWT.

## 4. Casos de Uso

### HistorialPartidas
- Identificación exclusiva vía `ICurrentUser` (no acepta IdUsuario por query/body).
- Filtra únicamente partidas con `EstadoPartida.Finalizada` en las que el usuario participa.
- Paginación en PostgreSQL con ordenamiento: `FechaFin DESC`, `IdPartida DESC` (desempate).
- Page = 1-based. PageSize default 20, máximo 100. Valores inválidos se normalizan.
- Retorna resumenes con información ya disponible en el modelo.

### ObtenerDetallePartida
1. Verifica autenticación vía `ICurrentUser`.
2. Obtiene partida por Id.
3. Verifica participación mediante `ObtenerParticipanteAsync`. Si no participa → error `UsuarioNoParticipante` (sin revelar existencia).
4. Construye DTO con datos de partida, configuración y conteo de movimientos.
5. No devuelve entidades EF.

### ObtenerReplayPartida
1. Verifica autenticación y participación (igual que detalle).
2. Obtiene movimientos ordenados por `Numero` ascendente (reutiliza `ObtenerPorIdPartidaAsync`).
3. **Utiliza exactamente el FEN persistido** en cada movimiento. No recalcula posiciones con Chess.Domain.
4. Secuencia: posición 0 = `Fen.Initial`, posición k = FEN del movimiento k (k >= 1).
5. Movimiento sin FEN persistido no se modifica.

## 5. Endpoints

Todos requieren autenticación JWT.

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/partidas/historial?page={n}&pageSize={m}` | Historial paginado de partidas terminadas del usuario autenticado |
| GET | `/api/partidas/{id}` | Detalle de partida (solo participantes) |
| GET | `/api/partidas/{id}/replay` | Replay histórico con secuencia de movimientos FEN (solo participantes) |

### Respuestas de error
- 401 Unauthorized: Usuario no autenticado (`ErrorCode.UsuarioNoAutenticado`)
- 403 Forbidden: Usuario no participante (`ErrorCode.UsuarioNoParticipante`) — no revela información de la partida
- 404 Not Found: Partida inexistente (`ErrorCode.PartidaNoEncontrada`)

## 6. DTOs

- **PartidaDetalleDto**: IdPartida, Codigo, Estado, Resultado, MotivoFinalizacion, FechaInicio, FechaFin, ColorDelUsuario, CantidadMovimientos, TiempoInicial, Incremento, IdModalidadTiempo, FenInicial, FenFinal
- **MovimientoReplayDto**: Numero, Notacion, Fen, FechaMovimiento, IdUsuario, Color, TipoMovimiento, CasillaOrigen, CasillaDestino, Promocion
- **ReplayPartidaDto**: IdPartida, Codigo, Estado, Resultado, MotivoFinalizacion, FechaInicio, FechaFin, ColorDelUsuario, CantidadMovimientos, FenInicial, Movimientos (IReadOnlyList), FenFinal
- **Paginado<T>**: Items, Total, Page, PageSize, TotalPaginas (calculado)

## 7. Autorización

- Identidad siempre proviene de `ICurrentUser` (JWT). No se acepta IdUsuario desde parámetros.
- Para detalle y replay: se verifica participación con `ObtenerParticipanteAsync(partidaId, userId)`. Si retorna null → `UsuarioNoParticipante` (403).
- No se revela existencia de partidas a no participantes.
- Acceso estrictamente restringido a participantes.

## 8. Persistencia

### Repositorio
- `IPartidaRepository`: Agregado método `ObtenerParticipacionesTerminadasPaginadasAsync(int idUsuario, int page, int pageSize, CancellationToken)`. Retorna `(Items, Total)` con orden `FechaFin DESC, Id DESC`, filtrando `EstadoPartida.Finalizada`.
- `PartidaRepository` (Infrastructure): Implementación con LINQ + EF Core, CountAsync para total, Skip/Take para paginación PostgreSQL. Carga configuración por fila (consulta específica por IdConfiguracionPartida).
- `MovimientoDatos`: Añadido campo opcional `FechaMovimiento` (DateTime?) para preservar información histórica tal como existe en BD.
- `MovimientoRepository`: Mapeo actualizado para incluir `FechaMovimiento` al leer entidades.

### Características
- Paginación realizada en PostgreSQL (no en memoria).
- Evita N+1 queries en medida razonable: para historial consulta configuración por partida individualmente (escala adecuada para paginación pequeña). Para replay/detalle reutiliza consultas existentes.
- No se usan bloqueos para consultas históricas.

## 9. Flujo del Replay

1. Obtener partida y validar participación.
2. Obtener todos los movimientos con `ObtenerPorIdPartidaAsync(idPartida)` → ya ordenados por Numero ascendente.
3. Mapear cada movimiento a `MovimientoReplayDto` conservando **exactamente** los valores persistidos: `Fen`, `Notacion`, `FechaMovimiento`, etc. No se recalcula, no se modifica.
4. Construir secuencia:
   - `FenInicial` = `Fen.Initial` (posición 0)
   - `Movimientos[k]` corresponde al movimiento Número k+1 o k según orden (movimientos[0] es Número 1) con su FEN persistido
   - `FenFinal` = último FEN persistido, o `Fen.Initial` si no hay movimientos

**Definición explícita:**
- Posición 0 = `rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1` (Fen.Initial)
- Posición 1 = FEN persistido del Movimiento Número 1
- ...
- Posición N = FEN persistido del Movimiento Número N

## 10. Posición Inicial

Se utiliza `Chess.Domain.Fen.Initial` como posición de referencia histórica. No se genera, no se deriva de movimientos.

## 11. FEN

- **Fuente de verdad**: FEN tal cual está persistido en base de datos (columna `FEN` en `Movimiento`).
- **Inmutable**: No se recalcula, no se normaliza, no se corrige.
- **Sin motor de ajedrez**: No se invoca Chess.Domain para reconstruir posiciones durante replay histórico.

## 12. Paginación

- Parámetros: `page` (int), `pageSize` (int), vía query string.
- Validación: `page <= 0` → 1; `pageSize <= 0` → 20; `pageSize > 100` → 100.
- Orden determinista: `FechaFin DESC, IdPartida DESC`.
- Respuesta incluye: `items`, `total`, `page`, `pageSize`, `totalPaginas`.

## 13. Pruebas

Se agregaron pruebas unitarias con fakes (Application layer) cubriendo todos los casos solicitados:

### HistorialFase15Tests (7 casos)
1. Usuario sin partidas → lista vacía
2. Usuario con partidas → devuelve partidas finalizadas únicamente
3. Solo devuelve partidas del usuario
4. Orden descendente (por FechaFin, desempate Id)
5. Paginación
6. page inválido → convertido a 1
7. pageSize inválido → 20; pageSize > 100 → 100

### DetalleReplayFase15Tests (9 casos)
8. Detalle: participante puede consultar
9. Detalle: no participante no puede consultar (UsuarioNoParticipante)
10. Detalle: partida inexistente (PartidaNoEncontrada)
11. Detalle: usuario no autenticado (UsuarioNoAutenticado)
12. Replay: partida sin movimientos → posición inicial (FenInicial == FenFinal == Fen.Initial)
13. Replay: un movimiento
14. Replay: múltiples movimientos con orden correcto
15. Replay: usuario A no puede acceder a partida de B
16. Replay: usuario no autenticado

**Total**: 16 pruebas nuevas. Suite completa: **268/268 tests verdes** (0 fallos).

## 14. Decisiones Técnicas

- **No modificar DTO existente**: `PartidaResumenDto` (Fase 7) se respeta tal cual para no romper casos de uso existentes (`ConsultarPartidasUsuario`). Los endpoints de historial usan proyección anónima con los campos necesarios (más concisos).
- **DTOs nuevos específicos**: Se crearon DTOs dedicados para Fase 15 (`PartidaDetalleDto`, `MovimientoReplayDto`, `ReplayPartidaDto`) manteniendo nomenclatura coherente.
- **Reutilización**: Se reutilizan `ObtenerPorIdAsync`, `ObtenerParticipanteAsync`, `ObtenerPorIdPartidaAsync`, `BuscarConfiguracionPartidaAsync`. No se duplica lógica.
- **Paginación en BD**: Implementada con `CountAsync` + `Skip`/`Take` para eficiencia y consistencia.
- **FEN persistido inmutable**: Decisión explícita de no recalcular con motor para preservar fidelidad histórica.
- **Sin cambios de esquema**: No se requieren migraciones. Se aprovechan campos existentes (`FechaMovimiento` en entidad ya existe; se expone opcionalmente en DTO de aplicación).
- **Ordenamiento**: Usa `FechaFin DESC, Id DESC` como desempate determinista (no depende solo de FechaFin).

## 15. Limitaciones

- No se implementa PGN, Stockfish, análisis ni variantes.
- No hay frontend, ranking, estadísticas ni logros.
- No se agregaron migraciones ni SQL nuevo.
- Acceso exclusivamente para participantes autenticados.
- El historial se limita a partidas con estado `Finalizada` (según requisito).
- No se expone información de rivales en el DTO de resumen (se deja para capas de presentación si fuera necesario).

## Verificación

- Build: **0 warnings, 0 errors**
- Tests: **268/268 Passed** (100%)
- 3 ejecuciones consecutivas: Verificadas exitosamente (suite estable)
- git status: Solo archivos nuevos/modificados dentro del alcance (sin binarios, sin migraciones, sin SQL)
