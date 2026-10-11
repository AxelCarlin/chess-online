<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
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

const orientacion = ref<'w' | 'b'>('w')
const conjunto = ref<ConjuntoPiezas>(1)
const piezas = ref<PiezaTablero[]>([])
const marcaFlash = ref(0)
const autoPlay = ref(false)
let temporizadorAutoPlay: ReturnType<typeof setInterval> | null = null

const mvContainerRef = ref<HTMLElement | null>(null)

const pasoActual = computed(() => {
  if (!secuencia.value) return null
  return secuencia.value.pasos[indiceActual.value] ?? null
})

function irAPaso(indice: number): void {
  if (!secuencia.value) return
  const clamped = Math.max(0, Math.min(secuencia.value.total - 1, indice))
  indiceActual.value = clamped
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
    indiceActual.value = 0
  }
  autoPlay.value = true
  detenerTemporizador()
  temporizadorAutoPlay = setInterval(() => {
    siguiente()
  }, 900)
}

function detenerAutoPlay(): void {
  autoPlay.value = false
  detenerTemporizador()
}

function detenerTemporizador(): void {
  if (temporizadorAutoPlay !== null) {
    clearInterval(temporizadorAutoPlay)
    temporizadorAutoPlay = null
  }
}

function girar(): void {
  orientacion.value = orientacion.value === 'w' ? 'b' : 'w'
}

function rotarEstilo(): void {
  conjunto.value = ((conjunto.value % 4) + 1) as ConjuntoPiezas
}

function autoScrollJugada(): void {
  void nextTick(() => {
    if (!mvContainerRef.value) return
    const activo = mvContainerRef.value.querySelector<HTMLElement>(
      '[aria-current="step"]',
    )
    if (activo) {
      const topOffset = activo.offsetTop - mvContainerRef.value.offsetTop - 60
      mvContainerRef.value.scrollTo({
        top: Math.max(0, topOffset),
        behavior: 'smooth',
      })
    }
  })
}

watch(pasoActual, (nuevo) => {
  if (!nuevo) {
    piezas.value = []
    return
  }
  piezas.value = reconciliarPiezas(
    piezas.value,
    nuevo.fen,
    nuevo.ultimo,
  )
  if (nuevo.ultimo) {
    marcaFlash.value++
  }
  autoScrollJugada()
})

function alPresionarTecla(e: KeyboardEvent): void {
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

/** Resultado calculado desde la perspectiva del usuario (Victoria / Derrota / Tablas) */
const resultadoUsuario = computed<'w' | 'd' | 'l'>(() => {
  if (!replay.value?.resultado || replay.value.resultado === 'Tablas') return 'd'
  const ganoBlancas = replay.value.resultado === 'VictoriaBlancas'
  const soyBlancas = replay.value.colorDelUsuario === 'White'
  const gano = (ganoBlancas && soyBlancas) || (!ganoBlancas && !soyBlancas)
  return gano ? 'w' : 'l'
})

const estadoTexto = computed(() => {
  if (resultadoUsuario.value === 'w') return t('historial.victoria')
  if (resultadoUsuario.value === 'd') return t('historial.tablas')
  return t('historial.derrota')
})

const motivoTexto = computed(() => {
  if (!replay.value) return ''
  const lineas = lineasResultado(replay.value.motivoFinalizacion, replay.value.resultado, t)
  return lineas.join(' · ')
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
  <div class="replay-main">
    <h1 class="replay-h1">{{ t('replay.titulo') }}</h1>

    <!-- Cargando -->
    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="lbl">{{ t('replay.cargando') }}</p>
    </div>

    <!-- Error -->
    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="lbl">{{ error }}</p>
      <button class="pb" type="button" @click="cargar">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <template v-else-if="replay && secuencia">
      <!-- Encabezado de sección con botón de volver al historial y datos útiles -->
      <div class="sh">
        <div class="sh-left">
          <RouterLink class="pb pb--back" :to="{ name: 'historial' }">
            ← {{ t('replay.volver') }}
          </RouterLink>
          <h2 class="mono">#{{ replay.codigo }}</h2>
        </div>
        <span class="lbl sh-meta">
          {{ fechaFormateada }} · {{ totalMovimientos }} {{ totalMovimientos === 1 ? t('replay.jugada') : t('replay.jugadas') }}
        </span>
      </div>

      <!-- Layout 2 columnas -->
      <div class="lay">
        <!-- Columna Izquierda: Tablero + Controles -->
        <div class="tablero-col">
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

          <!-- Barra de controles de reproducción -->
          <div class="bar" role="group" :aria-label="t('replay.etiqueta')">
            <div class="controls-playback">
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
            </div>

            <div class="controls-actions">
              <span class="lbl orientation-lbl">
                {{ orientacion === 'b' ? t('replay.vistaNegras') : t('replay.vistaBlancas') }}
              </span>
              <button class="pb" type="button" @click="girar">
                {{ t('replay.girar') }}
              </button>
              <button class="pb" type="button" @click="rotarEstilo">
                {{ t('replay.estilo', { n: conjunto }) }}
              </button>
            </div>
          </div>
        </div>

        <!-- Columna Derecha: Información + Lista de Jugadas (Sin encoger) -->
        <div class="panel-col">
          <!-- Tarjeta 1: Resultado e Información -->
          <div class="card">
            <div class="lbl">{{ t('replay.resultado') }}</div>
            <dl>
              <dt>{{ t('replay.estado') }}</dt>
              <dd>
                <span class="res" :class="resultadoUsuario">
                  {{ estadoTexto }}
                </span>
              </dd>

              <dt v-if="motivoTexto">{{ t('replay.motivo') }}</dt>
              <dd v-if="motivoTexto">
                {{ motivoTexto }}
              </dd>

              <dt>{{ t('replay.jugaste') }}</dt>
              <dd>
                {{ nombreColor(replay.colorDelUsuario === 'White' ? 'w' : 'b', t) }}
              </dd>

              <dt>{{ t('historial.fecha') }}</dt>
              <dd>{{ fechaFormateada }}</dd>
            </dl>

            <!-- Barra de progreso interactiva -->
            <div class="prog">
              <div class="row">
                <span class="lbl">{{ t('replay.jugada') }}</span>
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
                  :aria-label="`${t('replay.jugada')} ${k}`"
                  @click="detenerAutoPlay(); irAPaso(k)"
                />
              </div>
            </div>
          </div>

          <!-- Tarjeta 2: Lista de Jugadas (Movimientos) -->
          <div class="card">
            <div class="row-hd">
              <span class="lbl">{{ t('replay.jugadas') }}</span>
              <span class="lbl">{{ totalMovimientos }}</span>
            </div>

            <div ref="mvContainerRef" class="mv">
              <button
                class="z mono"
                type="button"
                :aria-current="indiceActual === 0 ? 'step' : undefined"
                @click="detenerAutoPlay(); irAPaso(0)"
              >
                {{ t('replay.posicionInicial') }}
              </button>

              <div
                v-for="par in paresJugadas"
                :key="par.numero"
                class="mr"
              >
                <span class="n">{{ par.numero }}.</span>
                <button
                  type="button"
                  :aria-current="indiceActual === par.blancas.pasoIndice ? 'step' : undefined"
                  @click="detenerAutoPlay(); irAPaso(par.blancas.pasoIndice)"
                >
                  {{ par.blancas.notacion }}
                </button>
                <button
                  v-if="par.negras"
                  type="button"
                  :aria-current="indiceActual === par.negras.pasoIndice ? 'step' : undefined"
                  @click="detenerAutoPlay(); irAPaso(par.negras.pasoIndice)"
                >
                  {{ par.negras.notacion }}
                </button>
                <span v-else />
              </div>
            </div>

            <!-- Atajos de teclado -->
            <div class="keys">
              <span class="lbl">{{ t('replay.moverAtajo') }}</span>
              <span class="lbl">{{ t('replay.reproducirAtajo') }}</span>
            </div>
          </div>
        </div>
      </div>
    </template>
  </div>
</template>

<style scoped>
/* ── Layout Principal ─────────────────────────────────────── */
.replay-main {
  width: 100%;
  max-width: 992px;
  padding: 40px 32px 64px;
  box-sizing: border-box;
  display: block;
  height: auto;
  overflow: visible;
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
  align-items: center;
  gap: 16px;
  flex-wrap: wrap;
  padding-bottom: 12px;
  margin-bottom: 20px;
  border-bottom: 1px solid var(--bd);
}

.sh-left {
  display: flex;
  align-items: center;
  gap: 16px;
}

.pb--back {
  height: 32px;
  padding: 0 12px;
}

.sh h2 {
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin: 0;
  color: var(--t1);
}

.sh-meta {
  color: var(--t2);
}

/* ── Grid Principal de 2 Columnas ─────────────────────────── */
.lay {
  display: grid;
  grid-template-columns: minmax(0, 560px) minmax(280px, 1fr);
  gap: 32px;
  align-items: start;
}

.tablero-col {
  width: 100%;
  max-width: 560px;
}

/* ── Barra de Controles (.bar) ────────────────────────────── */
.bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  flex-wrap: wrap;
  margin-top: 16px;
  width: 100%;
  max-width: 560px;
}

.controls-playback {
  display: flex;
  align-items: center;
  gap: 8px;
  flex: none;
}

.controls-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.orientation-lbl {
  font-size: 10px;
  color: var(--t3);
  text-transform: uppercase;
  margin-right: 4px;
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
  flex: none;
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
  display: block;
  height: auto;
  overflow: visible;
}

.panel-col .card {
  flex: none;
  height: auto;
  min-height: auto;
}

.card {
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 20px;
  background: var(--bg);
}

.card + .card {
  margin-top: 16px;
}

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

/* ── Badge de Resultado ────────────────────────────────────── */
.res {
  display: inline-flex;
  align-items: center;
  height: 24px;
  padding: 0 10px;
  border-radius: 4px;
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.res.w {
  background: var(--t1);
  color: var(--bg);
}

.res.d {
  background: var(--t3);
  color: var(--bg);
}

.res.l {
  background: transparent;
  border: 1px solid var(--bd2);
  color: var(--t2);
}

/* ── Barra de Progreso (.prog + .pg) ───────────────────────── */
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
  transition: background 0.15s var(--fl);
}

.pg button.on {
  background: var(--t1);
}

.pg button:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

/* ── Lista de Jugadas (.mv + .mr) ─────────────────────────── */
.row-hd {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.mv {
  position: relative;
  max-height: 300px;
  overflow-y: auto;
  margin: 16px -8px 0;
  padding: 0 8px;
}

.mr {
  display: grid;
  grid-template-columns: 28px 1fr 1fr;
  gap: 4px;
  align-items: center;
  margin-bottom: 2px;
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
  margin-bottom: 6px;
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

/* ── Atajos de Teclado (.keys) ────────────────────────────── */
.keys {
  margin-top: 16px;
  display: flex;
  gap: 16px;
  flex-wrap: wrap;
}

/* ── Botones Píldora (.pb) ─────────────────────────────────── */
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
  text-decoration: none;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  white-space: nowrap;
  flex: none;
  min-width: max-content;
  box-sizing: border-box;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
}

.pb:hover:not(:disabled) {
  background: var(--t1);
  color: var(--bg);
}

.pb:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

.pb:disabled {
  color: var(--t3);
  border-color: var(--bd);
  cursor: default;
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

.mono {
  font-family: 'Space Mono', monospace;
}

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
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

  .bar {
    justify-content: flex-start;
  }
}

@media (max-width: 640px) {
  .replay-main {
    padding: 20px 16px 32px;
  }

  .replay-h1 {
    margin-bottom: 20px;
  }
}
</style>
