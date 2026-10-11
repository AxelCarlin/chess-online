<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from '@/shared/i18n'
import type { ColorPieza } from '../fen'
import type { PiezaTablero, UltimoMovimiento } from '../tablero'
import type { DestinoLegal } from '../store'
import { svgPieza } from '../piezas'
import type { ConjuntoPiezas } from '../piezas'

const props = defineProps<{
  piezas: PiezaTablero[]
  orientacion: ColorPieza
  seleccion: string | null
  destinos: DestinoLegal[]
  ultimo: UltimoMovimiento | null
  reyEnJaque: string | null
  conjunto: ConjuntoPiezas
  marcaFlash: number
}>()

const emit = defineEmits<{ seleccionar: [casilla: string] }>()

const { t } = useI18n()

const COLUMNAS = 'abcdefgh'
const EA = 'cubic-bezier(.22,1,.36,1)'

const boardRef = ref<HTMLElement | null>(null)
const fxRef = ref<HTMLElement | null>(null)
const mouseX = ref('-300px')
const mouseY = ref('-300px')

interface CasillaVista {
  casilla: string
  oscura: boolean
  seleccionada: boolean
  destino: DestinoLegal | null
  delayMs: number
  ultima: boolean
  esDestinoUltimo: boolean
  jaque: boolean
  etiquetaRango: string | null
  etiquetaColumna: string | null
  indiceGrid: number
}

const casillas = computed<CasillaVista[]>(() => {
  const mapaDestinos = new Map<string, { destino: DestinoLegal; index: number }>()
  props.destinos.forEach((d, idx) => mapaDestinos.set(d.casilla, { destino: d, index: idx }))

  const lista: CasillaVista[] = []
  for (let fila = 0; fila < 8; fila++) {
    for (let columna = 0; columna < 8; columna++) {
      const fileIdx = props.orientacion === 'w' ? columna : 7 - columna
      const rankIdx = props.orientacion === 'w' ? 7 - fila : fila
      const casilla = `${COLUMNAS[fileIdx]}${rankIdx + 1}`
      const infoDestino = mapaDestinos.get(casilla)

      lista.push({
        casilla,
        oscura: (fileIdx + rankIdx) % 2 === 0,
        seleccionada: props.seleccion === casilla,
        destino: infoDestino?.destino ?? null,
        delayMs: (infoDestino?.index ?? 0) * 25,
        ultima: props.ultimo?.origen === casilla || props.ultimo?.destino === casilla,
        esDestinoUltimo: props.ultimo?.destino === casilla,
        jaque: props.reyEnJaque === casilla,
        etiquetaRango: columna === 0 ? String(rankIdx + 1) : null,
        etiquetaColumna: fila === 7 ? COLUMNAS[fileIdx] : null,
        indiceGrid: fila * 8 + columna,
      })
    }
  }
  return lista
})

const piezasVistas = computed(() =>
  props.piezas.map((pieza) => {
    const fileIdx = COLUMNAS.indexOf(pieza.casilla[0])
    const rankIdx = Number(pieza.casilla[1]) - 1
    const columna = props.orientacion === 'w' ? fileIdx : 7 - fileIdx
    const fila = props.orientacion === 'w' ? 7 - rankIdx : rankIdx
    return {
      id: pieza.id,
      casilla: pieza.casilla,
      tipo: pieza.tipo,
      color: pieza.color,
      seleccionada: props.seleccion === pieza.casilla,
      transform: `translate(${columna * 100}%, ${fila * 100}%)`,
      svg: svgPieza(pieza.tipo, pieza.color, props.conjunto),
    }
  }),
)

function centroCasilla(casilla: string): [number, number] {
  if (!boardRef.value) return [0, 0]
  const fileIdx = COLUMNAS.indexOf(casilla[0])
  const rankIdx = Number(casilla[1]) - 1
  const c = props.orientacion === 'w' ? fileIdx : 7 - fileIdx
  const r = props.orientacion === 'w' ? 7 - rankIdx : rankIdx
  const q = boardRef.value.clientWidth / 8
  return [(c + 0.5) * q, (r + 0.5) * q]
}

function crearPunto(x: number, y: number, tamano: number): HTMLElement | null {
  if (!fxRef.value) return null
  const d = document.createElement('i')
  d.style.cssText = `position:absolute;left:${x - tamano / 2}px;top:${y - tamano / 2}px;width:${tamano}px;height:${tamano}px;border-radius:50%;background:var(--t1)`
  fxRef.value.appendChild(d)
  return d
}

function fxAnillo(x: number, y: number, q: number, maxEscala = 1.9, duracion = 700): void {
  if (!fxRef.value) return
  const d = document.createElement('i')
  d.style.cssText = `position:absolute;left:${x - q / 2}px;top:${y - q / 2}px;width:${q}px;height:${q}px;border:1.5px solid var(--t1);border-radius:50%`
  fxRef.value.appendChild(d)
  d.animate(
    [
      { transform: 'scale(.3)', opacity: 0.9 },
      { transform: `scale(${maxEscala})`, opacity: 0 },
    ],
    { duration: duracion, easing: EA },
  ).onfinish = () => d.remove()
}

function fxEstallido(x: number, y: number, q: number, n = 12): void {
  if (!fxRef.value) return
  for (let k = 0; k < n; k++) {
    const d = crearPunto(x, y, 4 + Math.random() * 3)
    if (!d) continue
    const angulo = Math.random() * 6.283
    const radio = q * (0.5 + Math.random() * 0.7)
    d.animate(
      [
        { transform: 'translate(0,0) scale(1)', opacity: 1 },
        { transform: `translate(${Math.cos(angulo) * radio}px,${Math.sin(angulo) * radio}px) scale(.2)`, opacity: 0 },
      ],
      { duration: 600 + Math.random() * 400, easing: EA },
    ).onfinish = () => d.remove()
  }
}

function fxConvergencia(x: number, y: number, q: number): void {
  if (!fxRef.value) return
  for (let k = 0; k < 10; k++) {
    const angulo = Math.random() * 6.283
    const radio = q * (0.8 + Math.random() * 0.4)
    const d = crearPunto(x + Math.cos(angulo) * radio, y + Math.sin(angulo) * radio, 4 + Math.random() * 2)
    if (!d) continue
    d.animate(
      [
        { transform: 'translate(0,0) scale(.6)', opacity: 0 },
        { opacity: 1, offset: 0.5 },
        { transform: `translate(${-Math.cos(angulo) * radio}px,${-Math.sin(angulo) * radio}px) scale(.3)`, opacity: 0 },
      ],
      { duration: 320 + Math.random() * 120, easing: 'cubic-bezier(.5,0,.9,.6)' },
    ).onfinish = () => d.remove()
  }
}

function fxRastro(origen: string, destino: string): void {
  if (!fxRef.value) return
  const [x1, y1] = centroCasilla(origen)
  const [x2, y2] = centroCasilla(destino)
  for (let k = 1; k <= 6; k++) {
    setTimeout(() => {
      const u = k / 7
      const d = crearPunto(x1 + (x2 - x1) * u, y1 + (y2 - y1) * u, 7 - k * 0.6)
      if (d) {
        d.animate(
          [
            { opacity: 0.9, transform: 'scale(1)' },
            { opacity: 0, transform: 'scale(.2)' },
          ],
          { duration: 500, easing: 'ease-out' },
        ).onfinish = () => d.remove()
      }
    }, k * 45)
  }
}

function fxOndaInicial(): void {
  if (!boardRef.value) return
  const cuadros = boardRef.value.querySelectorAll('.s')
  cuadros.forEach((cuadro, k) => {
    const fila = Math.floor(k / 8)
    const col = k % 8
    const el = cuadro as HTMLElement
    el.style.setProperty('--sd', `${(fila + col) * 40}ms`)
    el.classList.add('in')
  })
  setTimeout(() => {
    cuadros.forEach((cuadro) => cuadro.classList.remove('in'))
  }, 1600)
}

function onPointerMove(e: PointerEvent): void {
  if (!boardRef.value) return
  const rect = boardRef.value.getBoundingClientRect()
  mouseX.value = `${e.clientX - rect.left}px`
  mouseY.value = `${e.clientY - rect.top}px`
}

function onPointerLeave(): void {
  mouseX.value = '-300px'
  mouseY.value = '-300px'
}

function fxFinal(tipo: 'win' | 'loss' | 'draw' | 'cancel', casillaRey?: string): void {
  if (!boardRef.value || !fxRef.value) return
  boardRef.value.dataset.k = tipo
  const q = boardRef.value.clientWidth / 8
  const w = boardRef.value.clientWidth

  if (tipo === 'win') {
    const [x, y] = casillaRey ? centroCasilla(casillaRey) : [w / 2, w / 2]
    ;[0, 1, 2].forEach((n) => setTimeout(() => fxAnillo(x, y, q * 1.2, 4, 1400), n * 260))
    // Partículas ascendentes de celebración
    for (let k = 0; k < 35; k++) {
      setTimeout(() => {
        const d = crearPunto(Math.random() * w, w, 3 + Math.random() * 4)
        if (!d) return
        const h = w * (0.4 + Math.random() * 0.6) * -1
        d.animate(
          [
            { transform: 'translateY(0)', opacity: 1 },
            { transform: `translateY(${h}px)`, opacity: 0 },
          ],
          { duration: 1600 + Math.random() * 1400, easing: 'ease-out' },
        ).onfinish = () => d.remove()
      }, Math.random() * 1400)
    }
  } else if (tipo === 'loss') {
    // Partículas descendentes
    for (let k = 0; k < 25; k++) {
      setTimeout(() => {
        const d = crearPunto(Math.random() * w, 0, 3 + Math.random() * 3)
        if (!d) return
        d.style.background = 'var(--t3)'
        const h = w * (0.4 + Math.random() * 0.6)
        d.animate(
          [
            { transform: 'translateY(0)', opacity: 0.8 },
            { transform: `translateY(${h}px)`, opacity: 0 },
          ],
          { duration: 1600 + Math.random() * 1400, easing: 'ease-out' },
        ).onfinish = () => d.remove()
      }, Math.random() * 1200)
    }
  } else if (tipo === 'draw') {
    // Escaneo láser horizontal
    const linea = document.createElement('div')
    linea.style.cssText = 'position:absolute;left:0;right:0;height:2px;background:var(--t1)'
    fxRef.value.appendChild(linea)
    linea.animate([{ top: '0%' }, { top: '100%' }], { duration: 1400, iterations: 2, easing: 'steps(24)' }).onfinish = () => linea.remove()
  } else if (tipo === 'cancel') {
    // Barra diagonal tachada
    const svgEl = document.createElementNS('http://www.w3.org/2000/svg', 'svg')
    svgEl.setAttribute('viewBox', '0 0 100 100')
    svgEl.setAttribute('preserveAspectRatio', 'none')
    svgEl.style.cssText = 'position:absolute;inset:0;width:100%;height:100%'
    svgEl.innerHTML = '<line x1="0" y1="0" x2="100" y2="100" pathLength="100" stroke="var(--t2)" stroke-width="1.5" vector-effect="non-scaling-stroke" stroke-dasharray="100" stroke-dashoffset="100"/>'
    fxRef.value.appendChild(svgEl)
    const lineChild = svgEl.firstChild as SVGElement | null
    if (lineChild) {
      lineChild.animate([{ strokeDashoffset: '100' }, { strokeDashoffset: '0' }], { duration: 900, easing: EA, fill: 'forwards' })
    }
  }
}

// Escuchar últimos movimientos para disparar rastro y estallido
watch(
  () => props.ultimo,
  (ult, anterior) => {
    if (!ult || ult === anterior) return
    const [x, y] = centroCasilla(ult.destino)
    const q = boardRef.value ? boardRef.value.clientWidth / 8 : 40

    fxRastro(ult.origen, ult.destino)

    // Detectar si fue captura (el origen movió a una casilla con pieza previa)
    setTimeout(() => {
      fxAnillo(x, y, q)
      fxConvergencia(x, y, q)
      fxEstallido(x, y, q, 10)
    }, 250)
  },
)

onMounted(() => {
  fxOndaInicial()
})

defineExpose({
  dispararFin: fxFinal,
  fxOndaInicial,
})

function elegir(casilla: string): void {
  emit('seleccionar', casilla)
}
</script>

<template>
  <div
    ref="boardRef"
    class="board"
    role="grid"
    :aria-label="t('partida.tablero')"
    @pointermove="onPointerMove"
    @pointerleave="onPointerLeave"
  >
    <!-- Cuadrícula 8x8 -->
    <div class="sqs">
      <div
        v-for="casilla in casillas"
        :key="casilla.casilla + (casilla.esDestinoUltimo ? `:${marcaFlash}` : '')"
        class="s"
        :class="{
          d: casilla.oscura,
          sel: casilla.seleccionada,
          mv: casilla.destino && !casilla.destino.captura,
          cp: casilla.destino && casilla.destino.captura,
          last: casilla.ultima,
          chk: casilla.jaque,
          flash: casilla.esDestinoUltimo,
        }"
        :style="casilla.destino ? { '--d': `${casilla.delayMs}ms` } : undefined"
        role="gridcell"
        :aria-label="casilla.casilla"
        @click="elegir(casilla.casilla)"
      >
        <span v-if="casilla.etiquetaRango" class="co r">{{ casilla.etiquetaRango }}</span>
        <span v-if="casilla.etiquetaColumna" class="co f">{{ casilla.etiquetaColumna }}</span>
      </div>
    </div>

    <!-- Onda reactiva de luz de Nothing OS -->
    <div
      class="wave"
      :style="{ '--mx': mouseX, '--my': mouseY }"
      aria-hidden="true"
    />

    <!-- Capa de piezas SVG con animación de levitación -->
    <div class="pieces">
      <div
        v-for="pieza in piezasVistas"
        :key="pieza.id"
        class="pc-el"
        :class="{ lift: pieza.seleccionada }"
        :style="{ transform: pieza.transform }"
        v-html="pieza.svg"
      />
    </div>

    <!-- Capa de efectos de partículas -->
    <div ref="fxRef" class="fx" aria-hidden="true" />

    <!-- Overlays (promoción, fin de partida) -->
    <slot />
  </div>
</template>
