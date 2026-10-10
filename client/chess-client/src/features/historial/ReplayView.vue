<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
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
import type { ColorPieza } from '@/features/partida/fen'
import type { ConjuntoPiezas } from '@/features/partida/piezas'
import { lineasResultado, nombreColor } from '@/features/partida/resultado'

const { t } = useI18n()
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
  conjunto.value = ((conjunto.value + 1) % 3) as ConjuntoPiezas
}

function alPresionarTecla(e: KeyboardEvent): void {
  if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) return
  if (e.key === 'ArrowLeft') {
    e.preventDefault()
    anterior()
  } else if (e.key === 'ArrowRight') {
    e.preventDefault()
    siguiente()
  } else if (e.key === 'Home') {
    e.preventDefault()
    inicio()
  } else if (e.key === 'End') {
    e.preventDefault()
    final()
  } else if (e.key === ' ') {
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
</script>

<template>
  <div class="replay-view">
    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="label">{{ t('replay.cargando') }}</p>
    </div>

    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="label">{{ error }}</p>
      <button class="btn btn--fantasma" style="text-decoration: none;" type="button" @click="cargar">
        {{ t('ui.reintentar') }}
      </button>
      <RouterLink class="btn btn--fantasma" style="text-decoration: none;" to="/historial">
        {{ t('replay.volver') }}
      </RouterLink>
    </div>

    <template v-else-if="replay && secuencia">
      <header class="replay-cab">
        <div>
          <div class="page-tag">{{ t('replay.etiqueta') }} · #{{ replay.codigo }}</div>
          <h1 class="page-title doto-title">{{ t('replay.titulo').toUpperCase() }}</h1>
        </div>

        <div class="replay-cab__meta">
          <RouterLink class="btn mono" style="text-decoration: none;" to="/historial">
            {{ t('replay.volver') }}
          </RouterLink>
        </div>
      </header>

      <div class="replay-layout">
        <section class="replay-tablero-col">
          <div class="boardwrap">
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

          <div class="replay-controles">
            <button
              class="btn btn--fantasma btn--sm mono"
              type="button"
              :disabled="indiceActual <= 0"
              :title="t('replay.inicio')"
              @click="inicio"
            >
              [ |< ]
            </button>

            <button
              class="btn btn--fantasma btn--sm mono"
              type="button"
              :disabled="indiceActual <= 0"
              :title="t('replay.anterior')"
              @click="anterior"
            >
              [ < ]
            </button>

            <button
              class="btn btn--sm mono"
              :class="autoPlay ? 'btn--acento' : 'btn--fantasma'"
              type="button"
              @click="toggleAutoPlay"
            >
              [ AUTO ]
            </button>

            <button
              class="btn btn--fantasma btn--sm mono"
              type="button"
              :disabled="indiceActual >= secuencia.total - 1"
              :title="t('replay.siguiente')"
              @click="siguiente"
            >
              [ > ]
            </button>

            <button
              class="btn btn--fantasma btn--sm mono"
              type="button"
              :disabled="indiceActual >= secuencia.total - 1"
              :title="t('replay.final')"
              @click="final"
            >
              [ >| ]
            </button>

            <button
              class="btn btn--fantasma btn--sm mono"
              type="button"
              @click="girar"
            >
              [ FLIP ]
            </button>

            <button
              class="btn btn--fantasma btn--sm mono"
              type="button"
              @click="rotarEstilo"
            >
              [ STYLE ]
            </button>
          </div>
        </section>

        <aside class="replay-panel-col">
          <div class="panel-box">
            <div class="panel-box__hd">
              <span class="mono">{{ t('partida.estado') }}</span>
            </div>
            <div class="panel-box__bd">
              <div class="meta-fila">
                <span class="label text-muted">{{ t('historial.resultado') }}:</span>
                <span class="mono font-bold">
                  {{ textoResultado.length ? textoResultado.join(' · ') : replay.estado }}
                </span>
              </div>
              <div class="meta-fila">
                <span class="label text-muted">{{ t('historial.color') }}:</span>
                <span class="mono">
                  {{ nombreColor(replay.colorDelUsuario === 'White' ? 'w' : 'b', t) }}
                </span>
              </div>
              <div class="meta-fila">
                <span class="label text-muted">{{ t('replay.jugadaActual', { n: indiceActual, total: secuencia.total - 1 }) }}</span>
                <span v-if="pasoActual?.movimiento" class="mono font-bold" style="color: var(--t1)">
                  {{ pasoActual.movimiento.numero }}. {{ pasoActual.movimiento.casillaOrigen.toLowerCase() }} &rarr; {{ pasoActual.movimiento.casillaDestino.toLowerCase() }}
                </span>
                <span v-else class="mono text-muted jugada-tag">
                  {{ t('replay.posicionInicial') }}
                </span>
              </div>
            </div>
          </div>

          <div class="panel-box panel-box--flex">
            <div class="panel-box__hd">
              <span class="mono">{{ t('partida.jugadas') }}</span>
              <span class="mono text-muted text-sm">({{ replay.movimientos.length }})</span>
            </div>
            <div class="panel-box__bd jugadas-lista">
              <div
                class="jugada-item mono"
                :class="{ 'jugada-item--activa': indiceActual === 0 }"
                role="button"
                tabindex="0"
                @click="irAPaso(0)"
                @keydown.enter="irAPaso(0)"
                style="grid-column: 1 / -1"
              >
                <span class="text-muted" style="width: 24px; display: inline-block">0.</span>
                <span>INITIAL POSITION</span>
              </div>

              <div
                v-for="(mov, idx) in replay.movimientos"
                :key="mov.numero + '-' + mov.casillaDestino"
                class="jugada-item mono"
                :class="{ 'jugada-item--activa': indiceActual === idx + 1 }"
                role="button"
                tabindex="0"
                @click="irAPaso(idx + 1)"
                @keydown.enter="irAPaso(idx + 1)"
              >
                <span v-if="mov.color === 'White'" class="text-muted" style="width: 24px; display: inline-block">{{ mov.numero }}.</span>
                <span v-else style="width: 24px; display: inline-block"></span>
                <span class="font-bold">{{ mov.casillaOrigen.toLowerCase() }} &rarr; {{ mov.casillaDestino.toLowerCase() }}</span>
              </div>
            </div>
          </div>
        </aside>
      </div>
    </template>
  </div>
</template>

<style scoped>
.replay-view {
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-5);
  max-width: 1040px;
  margin: 0 auto;
  padding: var(--nd-space-5);
}

.replay-cab {
  margin-bottom: var(--nd-space-4);
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--nd-space-4);
  flex-wrap: wrap;
}

.replay-layout {
  display: flex;
  flex-wrap: wrap;
  gap: var(--nd-space-5);
  justify-content: center;
  align-items: stretch;
}

@media (max-width: 768px) {
  .replay-layout {
  display: flex;
  flex-wrap: wrap;
  gap: var(--nd-space-5);
  justify-content: center;
  align-items: stretch;
}
}

.replay-tablero-col {
  flex: 0 0 auto;
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-4);
  width: min(90vw, 560px);
}

.boardwrap {
  width: 100%;
  aspect-ratio: 1;
  position: relative;
  background: var(--nd-surface);
  border: 1px solid var(--nd-border);
}

.replay-controles {
  display: flex;
  flex-wrap: wrap;
  gap: var(--nd-space-2);
  align-items: center;
  justify-content: flex-start;
  padding: var(--nd-space-3);
  background: var(--nd-surface);
  border: 1px solid var(--nd-border);
}

.replay-panel-col {
  flex: 1 1 340px;
  max-width: 500px;
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-4);
}

.panel-box {
  background: var(--nd-surface);
  border: 1px solid var(--nd-border);
}

.panel-box--flex {
  display: flex;
  flex-direction: column;
  max-height: 440px;
}

.panel-box__hd {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--nd-space-3) var(--nd-space-4);
  border-bottom: 1px solid var(--nd-border);
  font-size: 11px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
}

.panel-box__bd {
  padding: var(--nd-space-4);
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-2);
}

.meta-fila {
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-size: 13px;
}

.jugada-tag {
  color: var(--nd-accent);
}

.jugadas-lista {
  overflow-y: auto;
  display: grid;
  grid-template-columns: 1fr 1fr;
  max-height: 360px;
  display: flex;
  flex-direction: column;
  gap: 2px;
  padding: var(--nd-space-2);
}

.jugada-item {
  display: flex;
  align-items: center;
  gap: var(--nd-space-2);
  padding: 6px 10px;
  font-size: 13px;
  cursor: pointer;
  border: 1px solid transparent;
  transition: background 0.1s ease;
}

.jugada-item:hover {
  background: rgba(255, 255, 255, 0.04);
}

.jugada-item--activa {
  background: var(--t1);
  border-color: var(--t1);
  color: var(--bg);
}

.font-bold {
  font-weight: 600;
}

.text-muted {
  color: var(--nd-text-muted);
}

.text-sm {
  font-size: 11px;
}

.text-xs {
  font-size: 10px;
}
</style>

<style scoped>
.doto-title {
  font-family: var(--nd-font-dot);
  font-weight: 800;
  text-transform: uppercase;
}
</style>
