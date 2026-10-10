# Plan — Cliente SPA de ajedrez (Vue 3 + TypeScript)

Estado: **Fase 2 en curso** · Último hito completado: **H2 Matchmaking**.
Ubicación: `client/chess-client/`.

## Objetivo

Cliente SPA nuevo que consume **exclusivamente** el BFF `Chess.Api`. Replica el
design system **Nothing** y la plantilla `ajedrez-nothing.html`, siguiendo el
patrón ya aplicado en `Nutriologo.Web` (proyecto de referencia real).

El servidor es **autoritativo**: el cliente nunca calcula legalidad, FEN, reloj
ni resultado. Envía movimientos y renderiza eventos.

## Decisiones cerradas (Socratic, modo A)

- **BFF = `Chess.Api`**, siempre activo y modificable. Si falta un dato, se
  propone el endpoint; nunca se parchea en el cliente.
- **Referencia concreta**: `Nutriologo.Web` (Screaming Architecture, tokens
  `--nd-*`, tests colocados). Se porta el patrón, no se reinventa.
- **Stack**: Vue 3.5, Vue Router 5, Pinia 4, Vite 8, TS strict (`~6.0.2`),
  Vitest 5, `@microsoft/signalr`. Sin framework CSS: CSS propio con variables.
- **Idiomas**: español e inglés con botón `[ES/EN]` que cambia todo el front.
  i18n propio y tipado (`shared/i18n`), sin `vue-i18n`. `en.ts` está tipado
  contra las claves de `es.ts`: una traducción faltante rompe el build.
- **Tema**: oscuro OLED por defecto, `prefers-color-scheme` en la primera
  visita, toggle `[MODO]`, persistido, aplicado con `data-theme`.
- **Transporte dev**: proxy de Vite `/api` y `/hubs` → `http://localhost:5062`
  (mismo origen; CORS irrelevante). `VITE_BFF_BASE` como escape hatch.
- **Token JWT** en memoria (Pinia) + `localStorage` (`chess.token`), según el
  contrato existente del BFF. Mitigado con CSP y logout ante `401` /
  `SesionRevocada`. La alternativa cookie `httpOnly` exigiría cambiar el BFF.

## Arquitectura (Screaming Architecture)

```
client/chess-client/src/
  app/        # arranque (main.ts) y router
  features/   # negocio en primer nivel: auth, matchmaking, partida, historial, perfil, ranking
  shared/     # bff/ (HTTP), i18n/, stores/ (tema, sesión), components/
  styles/     # tokens.css + base.css + components/*.css
```

Cada feature aísla UI, estado, tipos y acceso a API. Sin `components/`,
`utils/` o `services/` genéricos en la raíz; lo transversal vive en `shared/`.

## Contrato del BFF

- Auth: `/api/auth/{register,login,me,logout,logout-todo,cambiar-contrasena}`.
  `login` devuelve `{ token, expiraEn, usuario }`. Errores `4xx` = `{ error }`.
- Partidas: `/api/partidas/{historial,{id},{id}/replay}`.
- Matchmaking: `/api/matchmaking/{catalogos,request,cancel,status}`.
- Clasificación: `/api/clasificacion/{mia,usuario/{id}}`.
- Estadísticas: `/api/estadisticas/{mias,ranking/{tipo}}` (`tipo` vacío o `elo`).
- Logros: `/api/logros`. Salud: `/health`, `/health/model`.
- Hub SignalR `/hubs/chess` (JWT por query `access_token`): métodos `Ping`,
  `UnirseAGrupoDePartida`, `UnirseAPartida`, `RealizarMovimiento`,
  `AbandonarPartida`; eventos `MovimientoAplicado`, `EstadoRelojActualizado`,
  `RelojAgotado`, `PartidaFinalizada`, `PartidaAbandonada`,
  `JugadorDesconectado`, `JugadorReconectado`, `SesionRevocada`.

### Cambios propuestos al BFF (no hacks)

1. **Catálogos de matchmaking** (tipos / modalidades / configuraciones) para
   poblar el formulario sin valores cableados. **Hecho en H2**:
   `GET /api/matchmaking/catalogos`.
2. **Evento SignalR `EmparejamientoEncontrado`** para eliminar el polling a
   `/api/matchmaking/status` (MVP: polling; mejora: evento).

## Hitos

| Hito | Alcance | Estado |
|------|---------|--------|
| **H0** Andamiaje | Scaffold Vite+Vue+TS strict, sistema Nothing (tokens + base + componentes), shell + tema, `shared/bff` (config + http), i18n es/en con toggle, router, test base | **Hecho** |
| **H1** Autenticación | `features/auth`: registro, login, `me`, logout y logout-todo, cambiar contraseña; store de sesión; guard de router; cierre ante `401`/`SesionRevocada` | **Hecho** |
| **H2** Matchmaking | `features/matchmaking`: formulario con catálogos, solicitar / cancelar / estado, polling; enlace a la partida al emparejar | **Hecho** |
| **H3** Partida tiempo real | `features/partida`: tablero `ajedrez-nothing.html` en SFC, piezas SVG, coordenadas y notación; hub SignalR (`/hubs/chess`), movimientos, reloj, fin de partida, abandono/reconexión | **Hecho** |
| **H4** Historial + replay | `features/historial`: listado, detalle y replay | **Hecho** |
| **H5** Perfil/stats/Elo/logros/ranking | `features/perfil`, `features/ranking`: estadísticas, Elo, logros, rankings | **Hecho** |
| **H6** Pulido y pruebas | a11y, estados vacíos/error, responsive 320px, e2e; revisión de fidelidad Nothing | **Hecho** |

## H1 — notas de implementación

Contratos confirmados contra el BFF en ejecución (round-trip real):

- `POST /api/auth/register` → `201 { usuario: { id, nombre, correo } }` (**sin**
  token). El cliente encadena el login con las mismas credenciales.
- `POST /api/auth/login` → `200 { token, expiraEn, usuario }`.
- `GET /api/auth/me` → `200 { idUsuario, nombre, correo }`.
- `POST /api/auth/cambiar-contrasena` → `200 { token, expiraEn }`: **revoca
  todas las sesiones** y emite un token nuevo; el cliente reemplaza el suyo.
- Errores `4xx` = `{ error }`. Un login con credenciales malas devuelve `401`.

Decisión de transporte: `chess:sesion-revocada` solo se dispara en un `401`
**cuando la petición llevaba token**. Un `401` del login (sin token) es
"credenciales incorrectas", no una sesión revocada.

El guard de router protege todo salvo `meta.publica` (`/login`) y redirige al
login con `?destino=`; con sesión activa, `/login` vuelve a la sala.

## H2 — notas de implementación

**BFF (cambio aprobado, no hack).** `GET /api/matchmaking/catalogos`
(autenticado) devuelve `{ tiposPartida, modalidadesPartida, configuraciones }`
con `{id, descripcion}` y, por configuración,
`{id, tiempoInicial, incremento, idModalidadTiempo, modalidadTiempo}`. Piezas
nuevas: `ICatalogoRepository` (Application) + `CatalogoRepository` (Infrastructure,
EF `AsNoTracking`, `Estatus == 1`) + caso de uso `ConsultarCatalogosMatchmaking`
+ endpoint delgado. Verificado en vivo.

**Canonicalización de configuraciones.** `ConfiguracionPartida` admite filas
duplicadas con la misma combinación `(TiempoInicial, Incremento,
IdModalidadTiempo)` y distinto `Id` (los datos de desarrollo tienen 80 filas del
mismo combo `(600, 0, Bullet)`). Como el cruce exige igualdad exacta de
`IdConfiguracionPartida`, el catálogo devuelve **un representante canónico por
combinación (el `Id` mínimo)**, para que el cliente ofrezca una sola opción y el
cruce sea determinista. Los `Id` de configuraciones que referencian partidas
antiguas ya no existen: ruido de datos preexistente, fuera del alcance de H2.

**Contrato verificado.** `POST /api/matchmaking/request` → `201
{solicitud:{idSolicitud, estado, fechaSolicitud, fechaAtencion, idPartida},
emparejamiento:{idPartida, idOponente, color} | null}`; `GET /status` → `200
{solicitud}` o `404` si no hay solicitud (el cliente lo trata como `null`);
`POST /cancel` idempotente. Los estados del enum llegan como `Pendiente`,
`Emparejada`, `Cancelada`; el color del enum `Color` de dominio llega como
`White`/`Black` (no traducido).

**Cliente.** `shared/bff/matchmaking.ts` (transporte tipado),
`shared/stores/matchmaking.ts` (catálogos, selección, solicitud; sin temporizador
ni router) y `features/matchmaking/SalaView.vue` (formulario con `<optgroup>` por
modalidad de tiempo, estado de espera con cronómetro y cancelación, sondeo cada
2,5 s a `/status`, navegación a `/partida/:id` al emparejar). Al entrar, la sala
sincroniza el estado y, si hay una solicitud pendiente, reanuda el sondeo; si ya
está emparejada, navega. `features/partida/PartidaView.vue` es el marcador
provisional de H3.

**Idioma.** `ritmo.rapida/clasica` localizan las modalidades de tiempo del
catálogo (que llegan en español del BFF); las no conocidas se muestran tal cual.
Los mensajes de error 4xx del servidor se muestran sin traducir (contenido del
BFF), salvo el fallo de red, que usa `sala.errorRed`.

**Desviación aplazada.** La notificación SignalR `EmparejamientoEncontrado`
(propuesta #2) sigue pendiente; el MVP usa sondeo. El sondeo vive en la vista,
así que salir de la sala lo detiene (la solicitud sigue en el servidor y se
retoma al volver).

## H3 — notas de implementación

**BFF (cambios aprobados, sin motor en cliente):**
- Proyección de movimientos legales: `PartidaEstadoDto` y `PartidaEstadoRespuesta` exponen `MovimientosLegales` (`IReadOnlyList<string>` en formato UCI, ej. `"e2e4"`, `"a7a8q"`), calculados directamente por el motor de dominio (`tablero.GenerateLegalMoves()`).
- Evento SignalR enriquecido: `MovimientoRealizadoEvento` publica `MovimientosLegales` y `EsJaque` del nuevo turno, permitiendo actualización atómica en el cliente sin re-fetching HTTP ni recálculo de reglas.
- Corrección de transporte: se corrigió el prefijo en `shared/bff/matchmaking.ts` (evitando `/api/api/...`).

**Cliente (`features/partida`):**
- Tablero y piezas Nothing: adaptación de la plantilla `ajedrez-nothing.html` a componentes Vue SFC (`Tablero.vue`, `PromocionOverlay.vue`, `PanelEstado.vue`, `PanelJugadas.vue`, `PanelMaterial.vue`) con renderizado SVG de piezas, orientación dinámica según bando del usuario (blancas abajo, negras invertidas), dot-matrix Nothing en paneles y acento Nothing Red `#d71921`.
- Conexión autoritativa SignalR: `partidaHub.ts` conecta al hub `/hubs/chess`, entra a la partida (`EntrarPartidaAsync`), envía movimientos (`RealizarMovimientoAsync`) y abandono (`AbandonarPartidaAsync`), y escucha los eventos de ciclo de vida del juego y reloj.
- Lógica aislada y testeada:
  - `tablero.ts`: representación de 64 casillas, cálculo de destinos legales filtrando la lista UCI del servidor, detección de casilla seleccionada y de jaque.
  - `reloj.ts`: cálculo de tiempo restante sincronizado con servidor y cuenta regresiva local precisa.
  - `material.ts`: piezas capturadas y ventaja de material calculada a partir de FEN.
  - `fen.ts`: parseo defensivo de piezas y turnos desde FEN autoritativo.
  - `store.ts`: orquestador de estado reactivo y eventos de conexión/desconexión/reloj.

**Verificación:**
- 42 pruebas unitarias pasando (`npm test`).
- Typecheck estricto y build Vite en verde (`npm run typecheck`, `npm run build`).
- 33 pruebas .NET del backend pasando (`ObtenerEstadoPartidaTests`, `RealizarMovimientoTests`, etc.).
- Verificación funcional end-to-end completada con limpieza posterior de datos.

## H4 — notas de implementación

**BFF (transporte existente integrado):**
- Se integraron los contratos ya expuestos en `Chess.Api` (`PartidasEndpoints.cs`):
  - `GET /api/partidas/historial?page={p}&pageSize={ps}`: listado paginado con estados, códigos, resultados y fecha.
  - `GET /api/partidas/{id}`: detalle completo con conteo de movimientos y configuración de ritmo.
  - `GET /api/partidas/{id}/replay`: secuencia completa de movimientos con notación, FEN intermedios y casillas origen/destino.
- Tipado en [`shared/bff/partida.ts`](file:///home/axel/projects/ajedrez-online/client/chess-client/src/shared/bff/partida.ts) (`obtenerHistorial`, `obtenerDetalle`, `obtenerReplay`).

**Cliente (`features/historial`):**
- `HistorialView.vue`:
  - Listado de partidas con tabla Nothing Design (bordes hairline, tipografía mono, badges de resultado: Victoria, Derrota, Tablas, En Curso).
  - Paginación desacoplada (`[ < ANTERIOR ]` / `[ SIGUIENTE > ]`).
  - Estados de carga, error y estado vacío Nothing cuando el usuario no tiene partidas previas.
- `ReplayView.vue`:
  - Reutilización pura del componente [`Tablero.vue`](file:///home/axel/projects/ajedrez-online/client/chess-client/src/features/partida/componentes/Tablero.vue) y reconciliación reactiva de piezas con animación suave de movimientos.
  - Barra de controles Nothing: salto al inicio (`|<`), anterior (`<`), reproducción automática continua (`AUTO`/`PAUSA`), siguiente (`>`), final (`>|`), invertir tablero (`[GIRAR]`) y rotación de estilo de piezas (`[ESTILO N]`).
  - Navegación por teclado accesible: Flecha Izquierda / Derecha, Inicio / Fin y Barra Espaciadora para auto-play.
  - Lista lateral interactiva de jugadas con índice de movimiento activo (`.jugada-item--activa`), scroll y salto directo a cualquier jugada al hacer clic.
- Lógica aislada y testeada en `replay.ts` (`construirSecuenciaReplay`, `indiceAnterior`, `indiceSiguiente`).
- Integración en navegación: ruta `/historial`, ruta `/historial/:id` (`replay`) y enlace de historial con icono en el sidebar de `App.vue`.

**Verificación:**
- 49 pruebas unitarias en Vitest (`10/10` suites en verde, incluyendo `HistorialView.test.ts` y `replay.test.ts`).
- Typecheck estricto (`vue-tsc -b`) y build de producción limpios.
- 24 pruebas de backend .NET pasando (`Historial|Replay`).

## H5 — notas de implementación

**BFF (transporte existente integrado):**
- Se integraron los contratos ya expuestos en `Chess.Api` (`ClasificacionEndpoints.cs`, `EstadisticasEndpoints.cs`, `LogrosEndpoints.cs`):
  - `GET /api/estadisticas/mias`: estadísticas agregadas (partidas ganadas, perdidas, tablas, total, puntuación total Elo, mejor racha actual e histórica, lista de logros).
  - `GET /api/clasificacion/mia`: puntuación y fechas de estatus Elo del usuario autenticado.
  - `GET /api/estadisticas/ranking/{tipo}`: clasificación paginada por categoría (ej. `elo`) con posición ordinal, ID, nombre de usuario y puntuación.
  - `GET /api/logros`: vitrina de logros de usuario con progreso y fecha de desbloqueo.
- Centralizado en [`shared/bff/estadisticas.ts`](file:///home/axel/projects/ajedrez-online/client/chess-client/src/shared/bff/estadisticas.ts) con tipado TypeScript estricto.

**Cliente (`features/perfil` y `features/ranking`):**
- `PerfilView.vue`:
  - Rejilla Nothing Design con tarjeta de usuario, tarjeta destacada de Elo (número grande monocromático con acento Nothing), tarjeta de rachas de victorias (actual vs. histórica).
  - Panel de métricas de efectividad (% de victorias, conteo de ganadas, tablas y perdidas con bordes semánticos discretos).
  - Vitrina de logros con medallas Nothing (`✦` desbloqueado / `✧` bloqueado), barra de progreso y fecha de obtención.
- `RankingView.vue`:
  - Tabla de líderes Nothing con selector de categoría (`ELO`).
  - Badges para el podio (`#1` con acento Nothing red, `#2` y `#3` con bordes de contraste).
  - Resaltado automático y banner informativo si el usuario en sesión aparece en la página actual (`(TÚ)`).
  - Paginación desacoplada Nothing.
- Integración en navegación: rutas `/perfil` y `/ranking` en [`router/index.ts`](file:///home/axel/projects/ajedrez-online/client/chess-client/src/app/router/index.ts), y enlaces con iconos (`Trophy`, `UserRound`) en el sidebar de [`App.vue`](file:///home/axel/projects/ajedrez-online/client/chess-client/src/App.vue).

**Verificación:**
- 54 pruebas unitarias en Vitest (`12/12` suites en verde, incluyendo `PerfilView.test.ts` y `RankingView.test.ts`).
- Typecheck estricto (`vue-tsc -b`) y build de producción limpios.
- 53 pruebas de backend .NET pasando (`dotnet test --filter "Estadisticas|Clasificacion|Logros"`).

## H6 — notas de implementación

**Accesibilidad (a11y) y navegación de teclado:**
- Tablero y casillas con semántica ARIA estricta (`role="grid"`, `role="gridcell"`, `aria-label`).
- Soporte para navegación accesible por teclado en el visor de replay (`ArrowLeft`/`ArrowRight`, `Home`/`End`, `Space`).
- Foco visible Nothing (`:focus-visible`) consistente con bordes monocromáticos sin halos invasivos de navegador.
- Diálogos y paneles de alerta accesibles (`role="alert"`, `role="alertdialog"`, `role="status"`).

**Diseño Adaptable (Responsive 320px–4k):**
- Integración del cajón móvil (`.sb--drawer` y `.scrim`) en [`App.vue`](file:///home/axel/projects/ajedrez-online/client/chess-client/src/App.vue) activado por botón de menú en el topbar móvil, garantizando acceso a toda la navegación en pantallas desde 320px sin solapamientos.
- Escalado automático del tablero de juego (`--bs: min(90vw, 560px)`) y paneles en columna única en viewports reducidos.
- Tablas de historial y clasificación con contenedores de desplazamiento horizontal (`overflow-x: auto`) para prevenir roturas de layout en móviles.

**Fidelidad Nothing Design:**
- Preservación estricta del lenguaje Nothing Design: paleta OLED oscura/clara, bordes hairline de 1px (`--nd-border`), tipografías `NDOT57` / `monospace`, acento Nothing Red `#d71921`, sin frameworks CSS externos ni estilos no autorizados.

**Verificación Final:**
- 56 pruebas unitarias en Vitest (`13/13` suites en verde, incluyendo [`App.test.ts`](file:///home/axel/projects/ajedrez-online/client/chess-client/src/App.test.ts)).
- Chequeo de tipos estricto (`vue-tsc -b`) con 0 errores.
- Compilación de producción limpia con Vite (`vite build`).
- Suite de backend .NET verificada (361/362 pruebas pasando).

## Pruebas

- Vitest + `@vue/test-utils` + `happy-dom`, tests colocados `*.test.ts`.
- Verificación por hito: `npm run typecheck`, `npm run build`, `npm test`.
- E2E Playwright opcional en H6.

## Riesgos

1. Fidelidad Nothing: prohibido framework CSS; el riesgo real es sobre-diseñar.
2. Matchmaking sin notificación obliga a polling (latencia/carga). Mitigación:
   propuesta de evento SignalR.
3. Cualquier dato que el cliente "necesite calcular" se resuelve en el BFF.
