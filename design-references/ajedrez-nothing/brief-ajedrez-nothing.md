# Brief: interfaz de ajedrez (estilo Nothing)

Adjunto `ajedrez-nothing.html`: es la maqueta interactiva. **Replícala tal cual** (estructura, medidas, estados y animaciones) y usa su CSS y JS como referencia exacta. Si lo integras en una app real, sustituye solo lo que se indica en la sección 9.

---

## 1. Estructura

```
[ encabezado: wordmark AJEDREZ (Doto) + [NOTHING / V1] + botón [MODO] ]  ← borde inferior
[ tablero 8×8 ]            [ panel 340px ]
                             Estado (matriz 5×5 + texto + reloj)
                             Material (capturas + barra de 20 segmentos)
                             Jugadas
                             Laboratorio (4 demos)
                             Botones: NUEVA · DESHACER · GIRAR · 2 JUG/VS CPU · ESTILO
[ catálogo de piezas: 4 filas × 6 piezas ]
```

- Tablero cuadrado: `min(92vw, 640px)`. El panel se coloca a un lado y baja debajo en pantallas estrechas (`flex-wrap`).
- Una sola lógica de tema (oscuro por defecto, claro con `prefers-color-scheme` o con el botón `[MODO]`).

## 2. Tokens (no inventes grises nuevos)

```css
:root{--bg:#000;--bd:#262626;--bd2:#4a4a4a;--t1:#fff;--t2:#b0b0b0;--t3:#8c8c8c;--red:#D71921;--fl:cubic-bezier(.22,1,.36,1)}
/* claro: --bg:#f5f5f5; --bd:#e0e0e0; --bd2:#9a9a9a; --t1:#000; --t2:#555; --t3:#6b6b6b */
```

- Fuentes: Doto 800 (wordmark y mensajes de fin de partida), Space Mono (etiquetas, 11px, mayúsculas, `letter-spacing:.08em`), Space Grotesk (base).
- Sin sombras ni blur. Botones y tarjetas con esquinas redondeadas; borde de 1px.
- **Rojo solo como interrupción**: únicamente el contorno del rey en jaque y el patrón X de la matriz. Nunca para selección ni hover.

## 3. Tablero

- Casillas claras = `--bg` (o `--lt`); oscuras = `--sq` (`#262626` en oscuro, `--bd2` en claro) con trama de puntos (`radial-gradient` de 1px cada 8px).
- Coordenadas (números a la izquierda, letras abajo) en Space Mono 9px, color `--t3`.
- Marcas: última jugada = contorno 1px `--t2`; seleccionada = contorno 2px `--t1`; destino libre = punto central (22% de la casilla); destino con captura = anillo; jaque = contorno 2px `--red`.
- Las marcas usan `mix-blend-mode:difference` para verse sobre piezas blancas y negras.

## 4. Piezas

- SVG de línea en `viewBox="0 0 45 45"`, `stroke-width:1.5`, extremos redondeados, un `<svg>` por pieza.
- **Diseño 01 (línea)** y **Diseño 02 (geométrico)**: cada uno con las 6 piezas (peón, caballo, alfil, torre, dama, rey). Se cambia con `[ESTILO]` sin reiniciar la partida.
- Colores fijos, independientes del tema: blancas `fill:#fff; stroke:#000`; negras `fill:#111; stroke:#fff`. Los detalles internos (ojo, centro) usan la clase `.dt`.
- **Importante (bug ya corregido):** el contenedor de la pieza mide `12.5%` sin padding. El margen interno (`8%`) va en el `<svg>`, no en el contenedor. Un padding en porcentaje en el contenedor se calcula sobre el ancho del tablero y hace desaparecer la pieza.
- Las piezas son elementos absolutos sobre una capa aparte (`.pieces`), no hijos de las casillas, para poder animar su movimiento. Cada pieza tiene un `id` estable.

## 5. Animación (percusiva, sin rebote)

- Movimiento: `transform: translate(col*100%, fila*100%)` con transición `.45s var(--fl)`.
- Caballo: salto con `scale 1 → 1.4 → 1` en 450ms (Web Animations API).
- Captura: la pieza capturada se desvanece con `steps(6)` y se reduce a 0.6.
- Destino de la jugada: destello `steps(4)`. Piezas nuevas: aparición `steps(4)`.
- Al crear una pieza, colócala **sin transición** (para que no viaje desde 0,0) y reactiva la transición después de forzar el reflow.
- Voltear el tablero recoloca las piezas sin transición.
- `prefers-reduced-motion`: sin transiciones ni animaciones.

## 6. Reglas del juego (implementar completas)

- Movimientos legales (filtrar los que dejan al propio rey en jaque), jaque, jaque mate, tablas por rey ahogado, enroque corto y largo, captura al paso.
- Coronación: selector con dama, torre, alfil y caballo (diálogo sobre un velo con `color-mix(in srgb, var(--bg) 88%, transparent)`; clic en el velo cancela). La CPU siempre elige dama.
- Notación en la lista de jugadas: `e4`, `exd5`, `O-O`, `+`, `#`, `=D` (D, T, A, C para la pieza coronada).
- Deshacer: guarda una copia del tablero antes de cada jugada. En modo CPU deshace jugada propia y de la CPU.
- Reloj: 10:00 por bando, corre solo tras la primera jugada, pierde quien llega a 0 (`[TIEMPO]`).
- CPU (negras): ordena jugadas por captura (valor ×2), penaliza dejar la pieza atacada y añade un factor aleatorio. Responde con ~700ms de retardo.

## 7. Panel

- **Estado:** matriz de 5×5 puntos (5px, gap 4px) que cambia cada 180ms: espera (cruz; con turno de negras solo la mitad inferior apagada), CPU pensando (anillo de 4 puntos que gira), jaque (X que parpadea en rojo), fin de partida (parpadeo total). Texto en Space Mono 12px mayúsculas: `TURNO · BLANCAS`, `[JAQUE]`, `[JAQUE MATE]`, `[TABLAS]`, `[TIEMPO]`, `[CPU PIENSA...]`, `[DEMO...]`.
- **Material:** piezas capturadas de cada bando (iconos de 20px) y barra de 20 segmentos (`gap:3px`, alto 10px, apagado `--bd`, encendido `--t1`) con `10 + ventaja` encendidos, acotado a 0–20. Valores: peón 1, caballo/alfil 3, torre 5, dama 9. `aria-label` con la ventaja real.
- **Jugadas:** rejilla `28px 1fr 1fr`, la última en `--t1`, scroll automático al final.
- **Laboratorio** (cuatro botones píldora, 40px):
  - `[ACOMODAR]`: reinicia y las 32 piezas vuelan desde posiciones al azar, con retardo escalonado de 35ms por pieza.
  - `[CAPTURAS]`: reproduce `e4 d5 exd5 Qxd5 Nc3 Qa5 Nf3 Qxa2 Rxa2`, una jugada cada 1.2s.
  - `[CORONAR]`: carga una posición con un peón en g7 y reproduce `g8=D`, `Ka7`, `Dg1`, `Kb7`.
  - `[ALFIL→DAMA]`: el alfil se aplasta en horizontal en 3 pasos (`scaleX 1→0`, `steps(3)`) y reaparece como dama. **Es solo un efecto visual, no una regla del ajedrez.**
  - Durante una demo el clic en el tablero queda desactivado, el reloj en pausa y la CPU inactiva. Al terminar se puede seguir jugando.

## 8. Catálogo

- 4 filas de 6 tarjetas (rey, dama, torre, alfil, caballo, peón): diseño 01 blancas, diseño 01 negras, diseño 02 blancas, diseño 02 negras. Cada tarjeta: borde 1px, radio 12px, nombre en Space Mono 10px debajo.

## 9. Accesibilidad

- Tablero `role="grid"`; cada casilla `role="gridcell"` con `aria-label` (`e4`).
- Botones con foco visible (contorno 2px `--t1`, `outline-offset:2px`). El texto de estado usa `aria-live="polite"`.
- Los botones de coronación llevan `aria-label` con el nombre de la pieza.
- Pendiente de mejorar: el tablero solo se maneja con ratón o toque; falta navegación por teclado entre casillas (flechas y Enter).

## 10. Criterios de aceptación

1. Las 32 piezas son visibles al cargar y ocupan su casilla completa.
2. Mover una pieza la desliza; el caballo salta; la pieza capturada se desvanece en pasos.
3. Todas las jugadas ilegales están bloqueadas (clavadas, jaque, enroque a través de casillas atacadas).
4. La coronación pide elegir pieza y la notación lo refleja.
5. `[ESTILO]` cambia las piezas del tablero y de las capturas sin reiniciar la partida.
6. `[ACOMODAR]`, `[CAPTURAS]`, `[CORONAR]` y `[ALFIL→DAMA]` funcionan y no dejan el tablero bloqueado al terminar.
7. El rojo solo aparece en el jaque.
8. Claro y oscuro con contraste suficiente; con `prefers-reduced-motion` no hay animaciones.
9. Girar el tablero invierte las coordenadas y mantiene las piezas en su casilla correcta.
