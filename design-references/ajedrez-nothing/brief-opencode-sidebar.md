# Brief: rediseñar el sidebar de Nutriólogo (estilo Nothing)

Adjunto `sidebar-nothing.html`: a la izquierda está mi sidebar actual con sus problemas, y a la derecha la versión objetivo, interactiva. **Replica la columna "Después" tal cual**: estructura, medidas, estados y comportamiento. Usa su código como referencia exacta (CSS y JS). Lo que cambia respecto a la maqueta es que mis rutas, mi estado y mis datos son reales.

Sin cambios en las rutas existentes: Inicio, Chat, Registrar, Objetivo, Mediciones, Perfil, Balance.

---

## 1. Problemas a corregir en el sidebar actual

1. **El ítem activo desplaza el icono y el texto** para hacer sitio al punto rojo. La fila activa queda desalineada del resto.
2. **Rojo mal usado.** Marca "estás en esta página". El rojo (`#D71921`) es solo para algo pendiente o con error.
3. **`SALIR` tiene la jerarquía invertida.** Borde grueso de ~2px, texto casi invisible. Es el elemento más ruidoso y el menos importante. Si es un anillo de foco, es un bug.
4. **Cuatro márgenes izquierdos distintos** (~16, 24, 28 y 16 px).
5. **Las líneas no continúan con el chat.** La línea del encabezado (~y78) y la del compositor (~y824) no coinciden con el borde del logo ni con el separador del pie (~y860).
6. **Lista plana de siete ítems** con la misma jerarquía y una etiqueta `NAVEGACIÓN` que no agrupa nada.
7. **`AXELCARLIN` usa el estilo de las etiquetas de sección**, así que parece un título y no la identidad del usuario.
8. **~490px de vacío** entre el último ítem y el pie.
9. **Wordmark demasiado fino y cuadro blanco con más peso que el contenido.**
10. **Filas de ~37px** (en táctil deben ser 44px) y texto secundario con contraste dudoso.

---

## 2. Estructura objetivo

```
[ encabezado 76px: monograma N 28px + wordmark ]   ← borde inferior
HOY
  Inicio · Chat · Registrar
SEGUIMIENTO
  Objetivo · Mediciones · Balance
(espacio flexible)
[ instrumento "HOY · KCAL": número + barra de 20 segmentos ]
[ pie 76px: monograma AX + usuario/estado + icono Perfil + icono Salir ]   ← borde superior
```

- **`Perfil` sale de la lista** y pasa al pie, como icono con `aria-label="Perfil"`.
- **`Salir` es un icono discreto** a la derecha del pie, sin caja ni borde grueso, con `aria-label="Salir"`.
- Encabezado y pie del sidebar miden **exactamente 76px**. La línea del encabezado del chat y la del compositor deben caer a la misma altura (usa la misma variable CSS para los tres).
- Un único margen horizontal de **20px** para logo, etiquetas, iconos y pie.
- Los ítems miden **44px** de alto.

---

## 3. Estado activo: píldora que desliza

- Una única píldora blanca (`background: var(--t1)`) con `border-radius: 999px`, posicionada de forma absoluta dentro del `<nav>`, que se mueve con `transform: translateY(var(--y))`.
- El ítem activo cambia su color a `var(--bg)` (texto e icono vía `currentColor`). **Nada se desplaza ni cambia de padding.**
- Transición de la píldora: `.5s cubic-bezier(.22,1,.36,1)`. Es movimiento fluido, sin rebote.
- Al cambiar de ruta, calcula `--y` con el `offsetTop` del enlace con `aria-current="page"`. Al cargar, colócala sin transición para que no "viaje" desde arriba.
- Recalcula `--y` si cambia el tamaño del sidebar, la fuente o el contenido.

```css
.th{position:absolute;left:12px;right:12px;top:0;height:44px;border-radius:999px;background:var(--t1);
  transform:translateY(var(--y,0));transition:transform .5s cubic-bezier(.22,1,.36,1)}
.nav a{position:relative;z-index:1;display:flex;align-items:center;gap:12px;height:44px;padding:0 13px;
  border-radius:999px;color:var(--t2);transition:color .3s cubic-bezier(.22,1,.36,1)}
.nav a:hover{color:var(--t1)} .nav a[aria-current=page]{color:var(--bg)}
```

## 4. Rojo: solo para algo pendiente

- El punto rojo (6px) va **al final de la fila** (`margin-left:auto`), no antes del icono.
- Debe aparecer **solo si el backend indica algo pendiente real**. Ejemplo: el asistente me dice que no tengo objetivo definido, entonces `Objetivo` muestra el punto. Cuando lo defino, desaparece.
- Tiene `role="img"` y `aria-label="Pendiente"`. El estado activo no usa rojo.
- **Prohibido** hardcodear el punto. Si no hay señal del backend, no se muestra.

## 5. Instrumento "HOY · KCAL"

- Ocupa el espacio vacío, justo encima del pie: etiqueta mono 11px, número grande (`22px` Space Mono) con la meta en gris, y una barra de 20 segmentos (`flex`, `gap:3px`, alto 10px, apagado `var(--bd)`, encendido `var(--t1)`).
- **Datos reales**: kcal consumidas hoy y meta salen del backend. Segmentos encendidos = `Math.round(consumidas / meta * 20)`, con tope en 20.
- Si no hay meta definida o no hay datos, **oculta el bloque** o muestra `[SIN OBJETIVO]`. Nunca inventes valores.
- Los segmentos se encienden con un pequeño escalonado (~45 ms por segmento) al cargar; con `prefers-reduced-motion`, aparecen de golpe.
- `role="img"` y un `aria-label` con los números reales ("1240 de 1400 kilocalorías").

## 6. Pie de usuario

- Monograma cuadrado de 28px con las iniciales (borde 1px, Doto). Al lado, el nombre (Space Mono 12px, mayúsculas) y debajo el estado (`LOCAL`) en gris 10px.
- A la derecha, dos botones icono de 36px (círculo al hover): Perfil y Salir. El hover cambia color y fondo `var(--bd)`.
- El nombre del usuario **no usa** el estilo de etiqueta de sección.

## 7. Modo riel (pantallas intermedias, ≈ 900px o menos)

- Ancho `64px` con transición `.5s` del mismo ease.
- Se ocultan etiquetas, grupos, wordmark, instrumento, nombre, punto rojo y Perfil. Quedan iconos, monograma y el icono de Salir (que debe seguir accesible).
- La píldora se convierte sola en un círculo (queda de 40×44).
- Cada ítem lleva `title` y `aria-label`, de modo que el tooltip y el lector de pantalla sigan funcionando. El punto pendiente se anuncia en el `title` ("Objetivo, pendiente").
- Por debajo de ≈ 640px, convierte el sidebar en un **cajón deslizable** con botón de menú (con `aria-expanded`), cierre con Esc y foco atrapado mientras está abierto.

## 8. Tokens (los mismos del chat; no inventes grises nuevos)

```css
:root{--bg:#000;--bd:#262626;--bd2:#4a4a4a;--t1:#fff;--t2:#b0b0b0;--t3:#8c8c8c;--red:#D71921;--fl:cubic-bezier(.22,1,.36,1)}
/* claro: --bg:#f5f5f5; --bd:#e0e0e0; --bd2:#9a9a9a; --t1:#000; --t2:#555; --t3:#6b6b6b */
```
- Etiquetas: Space Mono 11px, mayúsculas, `letter-spacing:.08em`. Wordmark y monograma: Doto 800.
- Iconos: SVG de línea 18px, `stroke: currentColor`, `stroke-width: 1.5`, extremos redondeados.
- Sin sombras, blur ni gradientes. Esquinas: píldoras (999px) para ítems y botones; sin cajas cuadradas con borde grueso.

## 9. Accesibilidad

- `<nav aria-label="Principal">`, con el activo marcado por `aria-current="page"` (no solo por color o punto).
- Foco visible: contorno de 2px en `var(--t1)` con `outline-offset:-2px` en los ítems. Nunca rojo.
- Todo se puede usar con teclado. Los botones de icono tienen `aria-label`.
- Comprueba que el texto secundario supere 4.5:1 en oscuro y claro.
- `prefers-reduced-motion`: sin transiciones ni escalonado.

---

## 10. Criterios de aceptación

1. Cambiar de página mueve la píldora con suavidad; ningún icono ni texto cambia de posición.
2. Los iconos y textos de todas las filas quedan alineados en el mismo eje vertical (mismo margen izquierdo).
3. Las líneas del encabezado y del pie del sidebar caen a la misma altura que las del encabezado y el compositor del chat (verifica con la regla del navegador).
4. El punto rojo aparece **solo** si el backend lo pide, y desaparece cuando el pendiente se resuelve. Sin señal, no hay rojo.
5. El instrumento HOY refleja los datos reales (cambia al registrar una comida); sin datos o sin objetivo, no muestra números inventados.
6. `Salir` y `Perfil` son iconos con etiqueta accesible; no hay ningún borde de 2px.
7. Modo riel y cajón funcionan; en riel siguen siendo accesibles Salir y los tooltips.
8. Navegación completa por teclado, con foco siempre visible.
9. Claro y oscuro con contraste suficiente.

**Antes de entregar,** dime qué datos reales usas para el punto pendiente y para el instrumento HOY, y señala cuáles no pudiste conectar.

---

## 11. Ampliación (v2 de la maqueta): elementos nuevos

La maqueta ahora incluye más piezas. Replícalas también. Si algo de esta sección choca con las secciones 2 a 7, **esta sección tiene prioridad**.

**Acciones rápidas (bajo el encabezado, antes de la navegación)**
- Dos botones fantasma (píldora de 40px, borde `var(--bd2)`): **Nueva conversación** (tecla `N`) y **Buscar** (`⌘K` / `Ctrl+K`). Cada uno muestra su atajo en un `kbd` pequeño a la derecha. En riel quedan solo con el icono.
- La tecla `N` solo actúa si el foco no está en un campo de texto y no hay modificadores.

**Historial bajo Chat**
- Un botón chevron (28px, en un `button` **hermano** del enlace, nunca dentro de un `<a>`) expande o colapsa la lista de conversaciones recientes. Usa `aria-expanded`, `aria-controls` y un `aria-label` que cambie ("Mostrar" / "Ocultar conversaciones").
- Animación con `grid-template-rows: 0fr → 1fr` (.5s, `--fl`). Colapsada, la lista debe quedar con `visibility:hidden` para que no reciba foco.
- Cada conversación mide 34px, va con sangría, en Space Grotesk 14px, color `--t3` (`--t1` al hover). La activa lleva `aria-current="true"`, texto `--t1` y un cuadradito de 4px a la izquierda. **No** mueve la píldora principal, que se queda en Chat.
- Los datos vienen de mis conversaciones reales. Una nueva conversación se añade arriba y queda activa.
- Recalcula la posición de la píldora al terminar la transición del historial (`transitionend`), porque los ítems de abajo se desplazan. Calcula `--y` con `getBoundingClientRect` relativo al `nav` más su `scrollTop`, y la altura de la píldora con la del ítem activo (no con un 44 fijo).

**Contador en Registrar**
- Una insignia de contorno (`border:1px solid var(--bd2)`, radio 999px, Space Mono 10px) con el número real de comidas de hoy. Con la píldora activa, el borde pasa a `var(--bg)`. Lleva texto oculto accesible ("3 comidas hoy"). Si es 0, no se muestra.

**Instrumento HOY ampliado**
- Además de kcal con la barra de 20 segmentos, añade tres barras finas de macros (P, C, G): fila con etiqueta, pista de 2px (`--bd`), relleno `--t1` con `transition: width 1s steps(20)`, y gramos a la derecha. Cada letra lleva su nombre completo en `title` y el grupo un `aria-label`.
- Debajo, una fila de **racha**: etiqueta "Racha N" y 7 puntos de 8px (últimos 7 días). Los días con registro van rellenos y el día de hoy como anillo. Es información real del backend (días consecutivos con al menos un registro).
- Todo con datos reales. Sin objetivo o sin datos, oculta esas filas.

**Paleta de comandos (`⌘K` / `Ctrl+K`)**
- Un diálogo (`role="dialog"`, `aria-modal="true"`) sobre un velo semitransparente con `color-mix(in srgb, var(--bg) 88%, transparent)`. Sin blur ni sombras.
- Campo `role="combobox"` con `aria-controls`, `aria-autocomplete="list"` y `aria-activedescendant`. Lista `role="listbox"` con opciones de 44px; la seleccionada va **invertida** (fondo `--t1`, texto `--bg`).
- Comandos: ir a cada ruta, registrar comida, nueva conversación, alternar riel, cambiar modo. Filtra por texto, navega con ↑↓ (circular), Enter ejecuta, Esc cierra y devuelve el foco al botón Buscar. El Tab queda atrapado en el campo.
- Navegar desde la paleta debe limpiar la marca de conversación activa, igual que un clic.

**Riel (≤ 900px o manual)**
- Las etiquetas **no** se eliminan del árbol de accesibilidad: se ocultan visualmente (clip de 1px) para que cada ítem conserve su nombre accesible.
- El pendiente (punto rojo) sigue visible como **insignia sobre el icono** (arriba a la derecha).
- Tooltips propios con `position:fixed` (el contenedor tiene scroll y recortaría uno absoluto): borde `--t1`, Space Mono 11px, aparece a la derecha del ítem con foco o hover, con fade `.2s` y desplazamiento de 4px. Solo en riel.

**Navegación por teclado**
- ↑ y ↓ mueven el foco entre los enlaces visibles de la lista, con vuelta al principio.

**Cajón móvil (< 640px)**
- Botón de menú con `aria-expanded` y `aria-controls`. El cajón mide 272px y entra con `transform: translateX` (.5s, `--fl`) sobre un velo que cierra al tocarlo.
- Cerrado lleva `inert`. Al abrir, el foco pasa al primer enlace y queda atrapado en el cajón; al cerrar con Esc, al elegir un destino o al tocar el velo, el foco vuelve al botón de menú.
- La ruta activa en el cajón va como píldora invertida estática. La barra superior muestra el nombre de la ruta actual entre corchetes (`[Chat]`).

### Criterios de aceptación adicionales
10. Abrir el historial no rompe la posición de la píldora: sigue sobre el ítem activo antes, durante y después de la animación.
11. `⌘K` abre la paleta desde cualquier punto; ↑↓, Enter y Esc funcionan sin ratón, y el foco regresa al botón Buscar.
12. Crear una conversación la añade arriba del historial, la marca activa y abre la lista si estaba cerrada.
13. En riel, un lector de pantalla sigue anunciando el nombre de cada ítem, y el pendiente se ve como insignia.
14. En móvil, con el cajón abierto no se puede tabular fuera de él, y `Esc` lo cierra devolviendo el foco al botón de menú.
15. Macros, racha y contador reflejan datos reales; si no hay datos, esos bloques no aparecen.
