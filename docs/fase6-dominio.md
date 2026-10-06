# Fase 6 — Diseño e implementación inicial del dominio de ajedrez

> Commit anterior: `da5f5b9` (Fase 5). Esta fase implementa el motor de reglas
> en `Chess.Domain` con sus pruebas unitarias. No toca persistencia,
> Application, API ni frontend.

## 1. Estructura final de Chess.Domain

```
src/Chess.Domain/                  (net10.0, sin paquetes, sin referencias externas)
├── Board/
│   ├── Square.cs                  SquareFile (a..h) + Square (value object inmutable)
│   └── Board.cs                   8×8, arreglo de 64 casillas en orden FEN
├── Pieces/
│   ├── Color.cs                   White/Black + Opponent()
│   ├── PieceType.cs               King, Queen, Rook, Bishop, Knight, Pawn
│   └── Piece.cs                   record (Type, Color), igualdad por valor
├── Move/
│   ├── CastlingSide.cs            KingSide / QueenSide
│   └── Move.cs                    jugada inmutable + UCI
├── Game/
│   ├── CastlingRights.cs          flags KQkq + extensores
│   ├── Position.cs                tablero + turno + enroque + al paso + relojes
│   ├── Fen.cs                     generación completa + parser mínimo (FEN ↔ Position)
│   ├── Game.cs                    orquestador público (validación, jugadas, estado)
│   ├── GameStatus.cs              InProgress / Checkmate / Stalemate (+ GameOutcome)
│   └── MoveValidation.cs          resultado explícito de validación
└── Rules/
    ├── MoveGenerator.cs           motor: pseudo-legales → legales, ataques
    └── MoveValidator.cs           razones explícitas de rechazo
```

## 2. Objetos y value objects principales

| Objeto | Tipo | Notas |
|---|---|---|
| `Square` | `readonly struct` + `IEquatable` | archivo a..h + fila 1..8; **no puede representar una casilla fuera del tablero** (el constructor lo rechaza) |
| `Piece` | `record` | `(PieceType, Color)`; igualdad por valor (útil para comparar capturas) |
| `Move` | `record` | `(From, To, Piece, Promotion?, Captured?, IsEnPassant, Castling?)`; `ToUci()` |
| `Board` | clase inmutable de lectura | mutación `internal` (sólo motor/parser FEN); `Clone()`, `FindKing`, `Pieces()` |
| `Position` | clase inmutable | `Board`, `ToMove`, `CastlingRights`, `EnPassantTarget`, `HalfmoveClock`, `FullmoveNumber`; `Apply(move)` |
| `Game` | clase inmutable | envoltura pública: `Validate`, `TryMakeMove`, `MakeMove`, estado |

Elección: **piezas como `record` + motor basado en `switch`**, no jerarquía de
clases ni polimorfismo por subtipo. El motor es el único dueño de las reglas y
el resultado es determinista (ver §6). No se crearon repositorios, UnitOfWork,
CQRS, MediatR ni factories (punto N): no hay necesidad demostrada en esta fase.

## 3. Representación del tablero

- `Board` guarda `Piece?[64]` indexado en **orden FEN** (0 = a8 … 63 = h1).
  Facilita generar el FEN y recorrer el tablero en orden estable.
- `Square.All` expone las 64 casillas en ese mismo orden (determinista).
- No se usa `CasillaEntity` de Infrastructure; persistencia y dominio son
  independientes (responsabilidades distintas, punto A).

## 4. Representación de piezas y movimiento

- Piezas: `Piece(Type, Color)`; colores `White`/`Black`.
- `Move` contiene origen, destino, pieza, captura (pieza capturada y/o flag
  `IsEnPassant`), enroque (`CastlingSide?`) y promoción (`PieceType?`).
- `ToUci()` da una representación **corta y determinista** (`e2e4`, `e1g1`,
  `e7e8q`) pensada como base para persistir `Movimiento` en fases posteriores.
  La notación algebraica completa (SAN) se pospone (punto G): la tabla
  `Movimiento.Notacion` se llenará en la fase de persistencia de jugadas.

## 5. Motor de reglas (MoveGenerator)

- `GeneratePseudoLegalMoves(position)`: patrones de cada pieza según el turno.
  Incluye enroque (corto/largo) con sus condiciones, captura al paso (sólo si
  el destino coincide con `EnPassantTarget`) y las **4 promociones** como
  jugadas separadas.
- `GenerateLegalMoves(position)`: filtra las pseudo-legales aplicando cada una
  y comprobando que el propio rey no quede atacado.
- `IsSquareAttacked(board, square, by)`: detección **inversa** (peones desde
  atrás, caballos, rey y rayos de deslizantes), mismo enfoque conceptual que
  el motor JS de la plantilla pero sin propagar sus limitaciones.
- Orden estable: las jugadas legales se ordenan por (origen, destino,
  promoción) → **determinista**; `GenerateLegalMoves` llamadas repetidas
  producen la misma secuencia.

### Reglas especiales

- **Enroque**: corto y largo. Requiere derechos `KQkq`, casillas entre rey y
  torre vacías, torre en la esquina, rey no en jaque y rey sin atravesar (ni
  terminar en) casilla atacada. **La casilla `b` en el enroque largo puede
  estar atacada** (no el rey no la recorre). Los derechos se actualizan al
  mover el rey, al mover una torre de su esquina o al capturar una torre
  contraria en su esquina.
- **Captura al paso**: sólo inmediatamente después del doble avance (se
  modela con `EnPassantTarget`); se valida también el caso en que el peón
  capturado "descubre" una línea hacia el rey (ep que expone jaque → ilegal).
- **Promoción**: Dama, Torre, Alfil o Caballo; **nunca Rey ni Peón**.

## 6. Estado de partida

- `GameStatus`: `InProgress`, `Checkmate`, `Stalemate` (lo que el tablero
  puede decidir por sí mismo).
- `GameOutcome`: `InProgress`, `WhiteWins`, `BlackWins`, `Draw` — resultado
  conceptual **sin ligarlo a los IDs** de `EstadoPartida`/`ResultadoPartida`
  de persistencia (punto I).
- `Winner` y `IsTerminated` como comodidades.
- **Abandono y tiempo agotado no son un hecho de ajedrez**: no entran al
  motor; se adjudicarán en la capa de aplicación cuando existan partidas
  reales, mapeando después a los catálogos de resultados persistidos.

## 7. Estrategia FEN

- **Generación completa**: `Fen.ToFen(position)` → los 6 campos (colocación,
  turno, enroque `KQkq`, `EnPassantTarget`, halfmove, fullmove). Suficiente
  para persistir `Movimiento.FEN` (varchar(100)) tras cada jugada y para
  reconstruir la posición en un replay.
- **Parser mínimo**: `Fen.Parse(fen)` reconstruye la posición (piezas, turno,
  enroque, al paso, relojes). Permite reconstruir tableros en replay y armar
  tests con posiciones arbitrarias (mate, ahogado, enroques, ep).
- El parser es tolerante en el campo "al paso" (acepta targets sin peón
  captor; el motor simplemente no generará la ep). Documentado aquí a
  propósito: un parser "estricto" se puede endurecer más adelante sin cambiar
  el contrato del motor.
- Round-trip verificado por tests (`Fen.ToFen(Fen.Parse(x)) == x`).

## 8. Comparación con el motor JS de la plantilla (punto M)

| Tema | JS (`ajedrez-nothing.html`) | Domain C# (autoridad) |
|---|---|---|
| Enroque | flag `moved` por pieza | derechos de enroque `KQkq` explícitos + relojes |
| Promoción | auto-dama (1 jugada) | 4 jugadas explícitas (Q/R/B/N) |
| Movimiento | SAN | UCI determinista + FEN |
| Halfmove/fullmove | ausente | presentes (requeridos por FEN) |
| Error handling | — | validación explícita sin excepciones |

El JS se usó como referencia conceptual (orden reverso de ataques, casos de
prueba), **no** se copió: el Domain corrige/amplía esos puntos.

## 9. Validación explícita (`Game.Validate`)

`MoveValidation(Valid, Reason)` — sin excepciones como flujo normal. Razones
de rechazo: destino=origen; casilla sin pieza; pieza indicada ≠ pieza en
origen; turno incorrecto; promoción a Rey/Peón; promoción fuera de la última
fila; movimiento no conforme a la pieza; **enroque** (sin derechos / sin torre
/ piezas entre / rey en jaque / atravesaría casilla atacada); **captura al
paso no disponible**; jugada que **deja el propio rey en jaque**.
`TryMakeMove` no lanza; `MakeMove` lanza sólo ante uso incorrecto del API.

## 10. Tests — `tests/Chess.Tests/Domain` (xunit, sin PostgreSQL/API/SignalR)

| Archivo | Casos |
|---|---|
| `SquareTests` (16) | parse/name/index, rechazos, `At`, `All` determinista |
| `BoardTests` (4) | posición inicial (32 piezas, casillas, reyes), clone |
| `MoveTests` (24) | peón (1 paso, doble, captura, bloqueado), caballo (L, salta), alfil (bloqueado, desliza, se detiene), torre, dama, rey (1 paso, casillas atacadas, protegidos), clavada, turno, pieza incorrecta, casilla vacía, destino=origen, promoción inválida/fuera de fila, UCI |
| `GameTests` (31) | FEN inicial/round-trip/rechazos, secuencia con relojes, jaque, **jaque mate** (fool's mate), **ahogado**, **enroque** corto/largo/por jaque/atravesando/`b1` atacada/sin torre, **captura al paso** legal/sólo inmediata/que expone jaque, **promoción** (4 piezas, con captura), derechos de enroque, determinismo, `TryMakeMove` |

Cobertura de los 20 casos obligatorios del punto L: ✔ 1–20 (enumerados en el
reporte de cierre). **Total: 75 tests, todos pasando.**

## 11. Verificación

- `dotnet build Chess.sln` → **0 errores, 0 warnings**.
- `dotnet test Chess.sln` → **Passed! Failed: 0, Passed: 75, Total: 75**.
- `dotnet build src/Chess.Domain` en solitario → 0 errores (el Domain no
  depende de Infrastructure).
- `Chess.Domain.csproj`: sin `PackageReference`; sin referencias a
  EF Core/Npgsql/ASP.NET Core/SignalR/HTTP/DbContext (la única coincidencia
  en el grep es un `GlobalUsings.g.cs` auto-generado del SDK con
  `System.Net.Http` del BCL, no una dependencia del proyecto).

## 12. Decisiones arquitectónicas

1. Persistencia y dominio separados: no se vierte `*Entity` de Infrastructure
   al Domain (punto A).
2. Una jerarquía plana de enums/records + motor switch; se priorizó claridad y
   cohesión sobre abstracción (E, F).
3. Inmutabilidad funcional: cada jugada crea una nueva `Position`/`Game`
   (permite replay y paralelismo sin estado compartido).
4. FEN completo como contrato de persistencia de posiciones; UCI como
   identificador determinista de jugada; SAN queda para la fase de
   persistencia de movimientos.
5. Validación mediante resultado explícito; excepciones sólo para uso
   incorrecto del API.
6. Estado de tablero (`GameStatus`) separado del estado de partida del
   producto (`GameOutcome`), y ambos desacoplados de IDs de catálogos.

## 13. Problemas pendientes (deliberados, fases futuras)

- SAN (notación algebraica) para `Movimiento.Notacion`.
- Parser FEN "estricto" (validar reyes/existencias) si se requiere.
- Tablas por triple repetición / regla de 50 movimientos / material
  insuficiente (el flujo aprobado no las exige; el motor expone `GameOutcome.Draw`
  para que la aplicación las adjudique cuando se necesiten).
- Mapeo de `GameOutcome`/tipos de movimiento a catálogos de PostgreSQL
  (`EstadoPartida`, `ResultadoPartida`, `TipoMovimiento`) en la fase de
  persistencia de jugadas.
- Adjudicación de abandono/tiempo agotado en la capa de aplicación (fuera
  del motor de reglas).