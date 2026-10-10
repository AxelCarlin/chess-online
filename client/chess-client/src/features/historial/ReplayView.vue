<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useI18n } from '@/shared/i18n'
import { obtenerReplay } from '@/shared/bff/partida'
import type { ReplayPartida } from '@/shared/bff/partida'
import {
  construirSecuenciaReplay,
  indiceAnterior,
  indiceSiguiente,
} from './replay'
import type { SecuenciaReplay } from './replay'
import Tablero from '@/features/partida/componentes/Tablero.vue'
import { reconciliarPiezas } from '@/features/partida/tablero'
import type { PiezaTablero } from '@/features/partida/tablero'
import type { ColorPieza } from '@/features/partida/fen'
import type { ConjuntoPiezas } from '@/features/partida/piezas'
import { lineasResultado, nombreColor } from '@/features/partida/resultado'

const { t, locale } = useI18n()
const ruta = useRoute()

const idPartida = computed(() => Number(ruta.params.id))

const replay = ref<ReplayPartida | null>(null)
const secuencia = ref<SecuenciaReplay | null>(null)
const indiceActual = ref(0)
const cargando = ref(true)
const error = ref<string | null>(null)

const orientacion = ref<ColorPieza>('w')
const conjunto = ref<ConjuntoPiezas>(1)
const piezas = ref<PiezaTablero[]>([])
const marcaFlash = ref(0)

const autoPlay = ref(false)
let autoInterval: ReturnType<typeof setInterval> | null = null

const mvContainerRef = ref<HTMLElement | null>(null)

const pasoActual = computed(() => {
  if (!secuencia.value) return null
  return secuencia.value.pasos[indiceActual.value] ?? null
})

watch(
  pasoActual,
  (paso) => {
    if (paso) {
      piezas.value = reconciliarPiezas(piezas.value, paso.fen, paso.ultimo)
      marcaFlash.value++
    }
  },
  { immediate: true },
)

function autoScrollJugada(): void {
  if (!mvContainerRef.value) return
  const cur = mvContainerRef.value.querySelector<HTMLElement>('[aria-current="step"]')
  if (cur) {
    const top = cur.offsetTop - mvContainerRef.value.clientHeight / 2 + cur.clientHeight / 2
    mvContainerRef.value.scrollTop = Math.max(0, top)
  }
}

watch(indiceActual, async () => {
  await nextTick()
  autoScrollJugada()
})

function irAPaso(indice: number): void {
  if (!secuencia.value) return
  const valido = Math.max(0, Math.min(secuencia.value.total - 1, indice))
  indiceActual.value = valido
}

function anterior(): void {
  irAPaso(indiceAnterior(indiceActual.value))
}

function siguiente(): void {
  if (!secuencia.value) return
  if (indiceActual.value >= secuencia.value.total - 1 && autoPlay.value) {
    detenerAutoPlay()
    return
  }
  irAPaso(indiceSiguiente(indiceActual.value, secuencia.value.total))
}

function inicio(): void {
  irAPaso(0)
}

function final(): void {
  if (!secuencia.value) return
  irAPaso(secuencia.value.total - 1)
}

function toggleAutoPlay(): void {
  if (autoPlay.value) {
    detenerAutoPlay()
  } else {
    iniciarAutoPlay()
  }
}

function iniciarAutoPlay(): void {
  if (!secuencia.value) return
  if (indiceActual.value >= secuencia.value.total - 1) {
    irAPaso(0)
  }
  autoPlay.value = true
  autoInterval = setInterval(() => {
    siguiente()
  }, 1000)
}

function detenerAutoPlay(): void {
  autoPlay.value = false
  if (autoInterval) {
    clearInterval(autoInterval)
    autoInterval = null
  }
}

function girar(): void {
  orientacion.value = orientacion.value === 'w' ? 'b' : 'w'
}

function rotarEstilo(): void {
  conjunto.value = ((conjunto.value % 2) + 1) as ConjuntoPiezas
}

function alPresionarTecla(e: KeyboardEvent): void {
  if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) return
  if (e.key === 'ArrowLeft') {
    e.preventDefault()
    detenerAutoPlay()
    anterior()
  } else if (e.key === 'ArrowRight') {
    e.preventDefault()
    detenerAutoPlay()
    siguiente()
  } else if (e.key === 'Home') {
    e.preventDefault()
    detenerAutoPlay()
    inicio()
  } else if (e.key === 'End') {
    e.preventDefault()
    detenerAutoPlay()
    final()
  } else if (e.key === ' ' && !(e.target instanceof HTMLButtonElement)) {
    e.preventDefault()
    toggleAutoPlay()
  }
}

async function cargar(): Promise<void> {
  cargando.value = true
  error.value = null
  try {
    const r = await obtenerReplay(idPartida.value)
    replay.value = r
    secuencia.value = construirSecuenciaReplay(r)
    orientacion.value = r.colorDelUsuario === 'Black' ? 'b' : 'w'
    indiceActual.value = 0
  } catch {
    error.value = t('replay.error')
  } finally {
    cargando.value = false
  }
}

onMounted(() => {
  window.addEventListener('keydown', alPresionarTecla)
  void cargar()
})

onUnmounted(() => {
  window.removeEventListener('keydown', alPresionarTecla)
  detenerAutoPlay()
})

const textoResultado = computed(() => {
  if (!replay.value) return []
  return lineasResultado(replay.value.motivoFinalizacion, replay.value.resultado, t)
})

const fechaFormateada = computed(() => {
  if (!replay.value?.fechaInicio) return '—'
  try {
    const d = new Date(replay.value.fechaInicio)
    const loc = locale.value === 'en' ? 'en-US' : 'es-ES'
    const fecha = d.toLocaleDateString(loc, { day: 'numeric', month: 'short', year: 'numeric' })
    const hora = d.toLocaleTimeString(loc, { hour: '2-digit', minute: '2-digit', hour12: false })
    return `${fecha} · ${hora}`
  } catch {
    return replay.value.fechaInicio
  }
})

interface ParJugadas {
  numero: number
  blancas: { pasoIndice: number; notacion: string }
  negras?: { pasoIndice: number; notacion: string }
}

const paresJugadas = computed<ParJugadas[]>(() => {
  if (!replay.value?.movimientos) return []
  const resultado: ParJugadas[] = []
  let parActual: ParJugadas | null = null

  replay.value.movimientos.forEach((mov, idx) => {
    const notacionUci = `${mov.casillaOrigen.toLowerCase()}${mov.casillaDestino.toLowerCase()}`
    const notacionTxt = mov.notacion || notacionUci
    const pasoIdx = idx + 1

    if (mov.color === 'White') {
      parActual = {
        numero: mov.numero,
        blancas: { pasoIndice: pasoIdx, notacion: notacionTxt },
      }
      resultado.push(parActual)
    } else {
      if (parActual && parActual.numero === mov.numero) {
        parActual.negras = { pasoIndice: pasoIdx, notacion: notacionTxt }
      } else {
        resultado.push({
          numero: mov.numero,
          blancas: { pasoIndice: 0, notacion: '—' },
          negras: { pasoIndice: pasoIdx, notacion: notacionTxt },
        })
      }
    }
  })

  return resultado
})

const totalMovimientos = computed(() => replay.value?.movimientos.length ?? 0)
</script>

<template>
  <main class="replay-main">
    <h1 class="replay-h1">{{ t('replay.titulo') }}</h1>

    <!-- Estado: cargando -->
    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="lbl">{{ t('replay.cargando') }}</p>
    </div>

    <!-- Estado: error -->
    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="lbl">{{ error }}</p>
      <button class="pb" type="button" @click="cargar">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <template v-else-if="replay && secuencia">
      <!-- Encabezado de sección -->
      <div class="sh">
        <h2 class="mono">Partida #{{ replay.codigo }}</h2>
        <span class="lbl">[Repetición]</span>
      </div>

      <!-- Layout 2 columnas -->
      <div class="lay">
        <!-- Columna Izquierda: Tablero + Controles -->
        <div class="tablero-col">
          <div class="board">
            <Tablero
              :piezas="piezas"
              :orientacion="orientacion"
              :seleccion="null"
              :destinos="[]"
              :ultimo="pasoActual?.ultimo ?? null"
              :rey-en-jaque="null"
              :conjunto="conjunto"
              :marca-flash="marcaFlash"
            />
          </div>

          <!-- Barra de controles de reproducción -->
          <div class="bar" role="group" aria-label="Controles de reproducción">
            <button
              class="cb"
              type="button"
              :disabled="indiceActual <= 0"
              :aria-label="t('replay.inicio')"
              @click="detenerAutoPlay(); inicio()"
            >
              <svg class="i" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M6 5v14M18 6l-8 6 8 6z" />
              </svg>
            </button>

            <button
              class="cb"
              type="button"
              :disabled="indiceActual <= 0"
              :aria-label="t('replay.anterior')"
              @click="detenerAutoPlay(); anterior()"
            >
              <svg class="i" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M15 6l-6 6 6 6" />
              </svg>
            </button>

            <button
              class="cb"
              :class="{ on: autoPlay }"
              type="button"
              :aria-label="autoPlay ? t('replay.pausar') : t('replay.reproducir')"
              @click="toggleAutoPlay"
            >
              <svg v-if="!autoPlay" class="i" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M8 5l11 7-11 7z" />
              </svg>
              <svg v-else class="i" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M8 5v14M16 5v14" />
              </svg>
            </button>

            <button
              class="cb"
              type="button"
              :disabled="indiceActual >= secuencia.total - 1"
              :aria-label="t('replay.siguiente')"
              @click="detenerAutoPlay(); siguiente()"
            >
              <svg class="i" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M9 6l6 6-6 6" />
              </svg>
            </button>

            <button
              class="cb"
              type="button"
              :disabled="indiceActual >= secuencia.total - 1"
              :aria-label="t('replay.final')"
              @click="detenerAutoPlay(); final()"
            >
              <svg class="i" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M18 5v14M6 6l8 6-8 6z" />
              </svg>
            </button>

            <span class="sp" />

            <button class="pb" type="button" @click="girar">
              [Girar]
            </button>
            <button class="pb" type="button" @click="rotarEstilo">
              [Estilo {{ conjunto }}]
            </button>
          </div>
        </div>

        <!-- Columna Derecha: Información + Lista de Jugadas -->
        <div class="panel-col">
          <!-- Tarjeta 1: Resultado e Información -->
          <div class="card">
            <div class="lbl">Resultado</div>
            <dl>
              <dt>Estado</dt>
              <dd>
                <span class="res">
                  {{ textoResultado.length ? textoResultado[0] : replay.estado }}
                </span>
              </dd>

              <dt v-if="textoResultado.length > 1">Motivo</dt>
              <dd v-if="textoResultado.length > 1">
                {{ textoResultado[1] }}
              </dd>

              <dt>Jugaste</dt>
              <dd>
                {{ nombreColor(replay.colorDelUsuario === 'White' ? 'w' : 'b', t) }}
              </dd>

              <dt>Fecha</dt>
              <dd>{{ fechaFormateada }}</dd>
            </dl>

            <!-- Barra de progreso interactiva -->
            <div class="prog">
              <div class="row">
                <span class="lbl">Jugada</span>
                <span class="lbl" style="color: var(--t1)">
                  {{ indiceActual }} / {{ totalMovimientos }}
                </span>
              </div>
              <div class="pg" role="group" aria-label="Ir a una jugada">
                <button
                  v-for="k in totalMovimientos"
                  :key="k"
                  type="button"
                  :class="{ on: k <= indiceActual }"
                  :aria-label="`Ir a la jugada ${k}`"
                  @click="detenerAutoPlay(); irAPaso(k)"
                />
              </div>
            </div>
          </div>

          <!-- Tarjeta 2: Lista de Jugadas (Movimientos) -->
          <div class="card">
            <div class="row-hd">
              <span class="lbl">Jugadas</span>
              <span class="lbl">{{ totalMovimientos }}</span>
            </div>

            <div ref="mvContainerRef" class="mv">
              <button
                class="z mono"
                type="button"
                :aria-current="indiceActual === 0 ? 'step' : undefined"
                @click="detenerAutoPlay(); irAPaso(0)"
              >
                Posición inicial
              </button>

              <div
                v-for="par in paresJugadas"
                :key="par.numero"
                class="mr"
              >
                <span class="n mono">{{ par.numero }}.</span>

                <!-- Jugada Blancas -->
                <button
                  type="button"
                  class="mono"
                  :aria-current="indiceActual === par.blancas.pasoIndice ? 'step' : undefined"
                  @click="detenerAutoPlay(); irAPaso(par.blancas.pasoIndice)"
                >
                  {{ par.blancas.notacion }}
                </button>

                <!-- Jugada Negras -->
                <button
                  v-if="par.negras"
                  type="button"
                  class="mono"
                  :aria-current="indiceActual === par.negras.pasoIndice ? 'step' : undefined"
                  @click="detenerAutoPlay(); irAPaso(par.negras.pasoIndice)"
                >
                  {{ par.negras.notacion }}
                </button>
                <span v-else />
              </div>
            </div>

            <div class="keys lbl">
              <span>[←] [→] mover</span>
              <span>[espacio] reproducir</span>
            </div>
          </div>
        </div>
      </div>
    </template>
  </main>
</template>

<style scoped>
/* ── Layout Principal ─────────────────────────────────────── */
.replay-main {
  width: 100%;
  max-width: 1040px;
  padding: 40px 32px 64px;
  display: flex;
  flex-direction: column;
}

.replay-h1 {
  font: 800 clamp(28px, 4vw, 40px) / 1.1 'Doto', monospace;
  letter-spacing: 0.02em;
  text-transform: uppercase;
  margin-bottom: 32px;
  color: var(--t1);
}

/* ── Encabezado de sección ────────────────────────────────── */
.sh {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 12px;
  padding-bottom: 12px;
  margin-bottom: 20px;
  border-bottom: 1px solid var(--bd);
}

.sh h2 {
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t1);
  margin: 0;
}

/* ── Grid Layout 2 columnas ───────────────────────────────── */
.lay {
  display: grid;
  grid-template-columns: minmax(0, 560px) minmax(280px, 1fr);
  gap: 32px;
  align-items: start;
}

.tablero-col {
  display: flex;
  flex-direction: column;
}

.board {
  width: 100%;
  aspect-ratio: 1;
  position: relative;
  border: 1px solid var(--bd2);
  background: var(--bg);
}

/* ── Barra de Controles (.bar) ────────────────────────────── */
.bar {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  margin-top: 16px;
  width: 100%;
}

.cb {
  width: 40px;
  height: 40px;
  border-radius: 50%;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  display: grid;
  place-items: center;
  cursor: pointer;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
}

.cb:hover:not(:disabled) {
  background: var(--t1);
  color: var(--bg);
}

.cb.on {
  background: var(--t1);
  color: var(--bg);
}

.cb:disabled {
  color: var(--t3);
  border-color: var(--bd);
  cursor: default;
}

.cb:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

/* ── Tarjetas del Panel Derecho (.card) ────────────────────── */
.panel-col {
  display: flex;
  flex-direction: column;
}

.card {
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 20px;
  background: var(--bg);
}

.card + .card {
  margin-top: 12px;
}

/* Definition List (DL) */
dl {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 12px 20px;
  margin-top: 16px;
}

dt {
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
  align-self: center;
}

dd {
  font: 400 13px 'Space Grotesk', sans-serif;
  color: var(--t1);
  text-align: right;
  margin: 0;
}

.res {
  display: inline-flex;
  align-items: center;
  height: 24px;
  padding: 0 12px;
  border-radius: 999px;
  font: 700 10px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  box-shadow: inset 0 0 0 1px var(--bd2);
  color: var(--t1);
}

/* ── Barra de Progreso de Jugadas (.prog) ────────────────── */
.prog {
  margin-top: 20px;
}

.prog .row {
  display: flex;
  justify-content: space-between;
  margin-bottom: 8px;
}

.pg {
  display: flex;
  gap: 3px;
}

.pg button {
  flex: 1;
  height: 10px;
  border: 0;
  padding: 0;
  background: var(--bd);
  cursor: pointer;
}

.pg button.on {
  background: var(--t1);
}

.pg button:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

/* ── Lista de Movimientos (.mv) ───────────────────────────── */
.row-hd {
  display: flex;
  justify-content: space-between;
}

.mv {
  position: relative;
  max-height: 300px;
  overflow-y: auto;
  margin: 16px -8px 0;
  padding: 0 8px;
  scrollbar-width: thin;
  scrollbar-color: var(--bd2) transparent;
}

.mr {
  display: grid;
  grid-template-columns: 28px 1fr 1fr;
  gap: 4px;
  align-items: center;
}

.mr .n {
  font: 400 11px 'Space Mono', monospace;
  color: var(--t3);
}

.mv button {
  height: 36px;
  text-align: left;
  padding: 0 10px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--t2);
  font: 400 13px 'Space Mono', monospace;
  cursor: pointer;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.mv button:hover {
  background: var(--bd);
  color: var(--t1);
}

.mv button[aria-current='step'] {
  background: var(--t1);
  color: var(--bg);
  font-weight: 700;
}

.mv button:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: -2px;
}

.mv .z {
  width: 100%;
  margin-bottom: 4px;
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.keys {
  margin-top: 12px;
  display: flex;
  gap: 16px;
  flex-wrap: wrap;
}

/* ── Utilidades Tipográficas y Botones Píldora ─────────────── */
.pb {
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
  text-decoration: none;
}

.pb:hover:not(:disabled) {
  background: var(--t1);
  color: var(--bg);
}

.pb:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

svg.i {
  width: 18px;
  height: 18px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.5;
  stroke-linecap: round;
  stroke-linejoin: round;
  flex: none;
}

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

.mono {
  font-family: 'Space Mono', monospace;
  text-transform: uppercase;
  letter-spacing: 0.08em;
}

.sp {
  flex: 1;
}

/* ── Responsive ───────────────────────────────────────────── */
@media (max-width: 1100px) {
  .lay {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 760px) {
  .replay-main {
    padding: 24px 20px 48px;
  }

  .pb .tx {
    display: none;
  }
}
</style>
