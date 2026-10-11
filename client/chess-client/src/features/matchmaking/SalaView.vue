<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from '@/shared/i18n'
import { useMatchmakingStore } from '@/shared/stores/matchmaking'
import { claveRitmo, formatearRitmo } from './ritmos'

const { t } = useI18n()
const router = useRouter()
const store = useMatchmakingStore()

function nombreRitmo(descripcion: string): string {
  const clave = claveRitmo(descripcion)
  return clave ? t(clave) : descripcion
}

function normalizarTexto(txt: string): string {
  if (!txt) return ''
  const minus = txt.toLowerCase()
  if (minus === 'en linea') return 'En línea'
  if (minus === 'estandar') return 'Estándar'
  return txt
}

const tipoPartidaActual = computed(() => {
  const tOpt = store.tiposPartida.find((op) => op.id === store.idTipoPartida)
  return tOpt ? normalizarTexto(tOpt.descripcion) : ''
})

const modalidadActual = computed(() => {
  const mOpt = store.modalidadesPartida.find((op) => op.id === store.idModalidadPartida)
  return mOpt ? normalizarTexto(mOpt.descripcion) : ''
})

const resumenSeleccion = computed(() => {
  if (!store.configuracionElegida) return '—'
  const tp = tipoPartidaActual.value || 'En línea'
  const md = modalidadActual.value || 'Estándar'
  const config = store.configuracionElegida
  const minutos =
    config.tiempoInicial % 60 === 0
      ? config.tiempoInicial / 60
      : Number((config.tiempoInicial / 60).toFixed(1))
  return `${tp} · ${md} · ${minutos} min + ${config.incremento} s`
})

const puedeBuscar = computed(
  () =>
    !store.enviando &&
    store.idTipoPartida !== null &&
    store.idModalidadPartida !== null &&
    store.idConfiguracionPartida !== null,
)

const textoFallo = computed(() => {
  const fallo = store.fallo
  if (!fallo) return ''
  return fallo.tipo === 'red' ? t('sala.errorRed') : fallo.mensaje
})

// Cronómetro de espera
const inicio = ref<number | null>(null)
const ahora = ref(Date.now())

const tiempoFormateado = computed(() => {
  if (!store.pendiente || inicio.value === null) return '00:00'
  const s = Math.max(0, Math.floor((ahora.value - inicio.value) / 1000))
  const mins = String(Math.floor(s / 60)).padStart(2, '0')
  const segs = String(s % 60).padStart(2, '0')
  return `${mins}:${segs}`
})

// Animación de matriz de puntos (5x5)
const RING = [0, 1, 2, 3, 4, 9, 14, 19, 24, 23, 22, 21, 20, 15, 10, 5]
const tick = ref(0)

const puntosMatriz = computed(() => {
  const indicesOn = new Set<number>()
  if (store.idPartidaEncontrada !== null) {
    for (let i = 0; i < 25; i++) indicesOn.add(i)
  } else if (store.pendiente) {
    for (let k = 0; k < 4; k++) {
      indicesOn.add(RING[(tick.value + k) % 16])
    }
  }
  return Array.from({ length: 25 }, (_, i) => indicesOn.has(i))
})

let relojTimer: number | undefined
let sondeoTimer: number | undefined
let animTimer: number | undefined

function iniciarTemporizadores(): void {
  if (inicio.value === null) inicio.value = Date.now()
  ahora.value = Date.now()
  if (relojTimer === undefined) {
    relojTimer = window.setInterval(() => {
      ahora.value = Date.now()
    }, 1000)
  }
  if (animTimer === undefined) {
    animTimer = window.setInterval(() => {
      tick.value++
    }, 180)
  }
  if (sondeoTimer === undefined) {
    sondeoTimer = window.setInterval(() => {
      void store.refrescar()
    }, 2500)
  }
}

function detenerTemporizadores(): void {
  if (relojTimer !== undefined) {
    window.clearInterval(relojTimer)
    relojTimer = undefined
  }
  if (animTimer !== undefined) {
    window.clearInterval(animTimer)
    animTimer = undefined
  }
  if (sondeoTimer !== undefined) {
    window.clearInterval(sondeoTimer)
    sondeoTimer = undefined
  }
  inicio.value = null
}

async function buscar(): Promise<void> {
  if (store.pendiente) {
    await cancelar()
    return
  }
  await store.solicitar()
  if (store.pendiente) iniciarTemporizadores()
}

async function cancelar(): Promise<void> {
  await store.cancelar()
  detenerTemporizadores()
}

function irAPartida(id: number): void {
  detenerTemporizadores()
  void router.push({ name: 'partida', params: { id } })
}

watch(
  () => store.idPartidaEncontrada,
  (id) => {
    if (id !== null) irAPartida(id)
  },
)

// ── Indicador deslizante .seg ────────────────────────────────
const segTp = ref<HTMLElement | null>(null)
const segMd = ref<HTMLElement | null>(null)
const segTc = ref<HTMLElement | null>(null)

function posicionarInd(sg: HTMLElement | null): void {
  if (!sg) return
  const label = sg.querySelector<HTMLElement>('input:checked + label')
  const ind = sg.querySelector<HTMLElement>('.ind')
  if (!label || !ind) return
  ind.style.width = label.offsetWidth + 'px'
  ind.style.height = label.offsetHeight + 'px'
  ind.style.transform = `translate(${label.offsetLeft}px, ${label.offsetTop}px)`
}

function posicionarTodos(): void {
  posicionarInd(segTp.value)
  posicionarInd(segMd.value)
  posicionarInd(segTc.value)
}

function onRadioChange(sg: HTMLElement | null): void {
  posicionarInd(sg)
}

onMounted(async () => {
  await store.cargarCatalogos()
  await store.refrescar()
  if (store.pendiente) iniciarTemporizadores()
  const id = store.idPartidaEncontrada
  if (id !== null) irAPartida(id)

  // Posicionar indicadores sin transición al inicio
  requestAnimationFrame(() => {
    ;[segTp.value, segMd.value, segTc.value].forEach((sg) => {
      if (!sg) return
      const ind = sg.querySelector<HTMLElement>('.ind')
      if (ind) ind.style.transition = 'none'
    })
    posicionarTodos()
    // Forzar reflow y restaurar transición
    document.body.offsetWidth
    ;[segTp.value, segMd.value, segTc.value].forEach((sg) => {
      if (!sg) return
      const ind = sg.querySelector<HTMLElement>('.ind')
      if (ind) ind.style.transition = ''
    })
  })

  window.addEventListener('resize', posicionarTodos)
  if (document.fonts) {
    void document.fonts.ready.then(posicionarTodos)
  }
})

onUnmounted(() => {
  detenerTemporizadores()
  window.removeEventListener('resize', posicionarTodos)
})
</script>

<template>
  <div class="wrap">
    <h1>{{ t('sala.titulo') }}</h1>
    <p class="lead">{{ t('sala.descripcion') }}</p>

    <!-- Sección: Buscar partida -->
    <section aria-label="Buscar partida">
      <div class="sh">
        <h2>{{ t('sala.buscarPartida') }}</h2>
      </div>

      <div class="card">
        <form @submit.prevent="buscar">
          <fieldset id="fs" :disabled="store.pendiente || store.enviando">
            <!-- Tipo de partida -->
            <fieldset class="grpf">
              <legend class="lbl">{{ t('sala.tipo') }}</legend>
              <div ref="segTp" class="seg">
                <span class="ind" aria-hidden="true"></span>
                <template v-for="opcion in store.tiposPartida" :key="opcion.id">
                  <input
                    :id="`tp-${opcion.id}`"
                    v-model.number="store.idTipoPartida"
                    type="radio"
                    name="tp"
                    :value="opcion.id"
                    @change="onRadioChange(segTp)"
                  />
                  <label :for="`tp-${opcion.id}`">{{ normalizarTexto(opcion.descripcion) }}</label>
                </template>
              </div>
            </fieldset>

            <!-- Modo -->
            <fieldset class="grpf">
              <legend class="lbl">{{ t('sala.modalidad') }}</legend>
              <div ref="segMd" class="seg">
                <span class="ind" aria-hidden="true"></span>
                <template v-for="opcion in store.modalidadesPartida" :key="opcion.id">
                  <input
                    :id="`md-${opcion.id}`"
                    v-model.number="store.idModalidadPartida"
                    type="radio"
                    name="md"
                    :value="opcion.id"
                    @change="onRadioChange(segMd)"
                  />
                  <label :for="`md-${opcion.id}`">{{ normalizarTexto(opcion.descripcion) }}</label>
                </template>
              </div>
            </fieldset>

            <!-- Control de tiempo -->
            <fieldset class="grpf" style="margin-bottom: 0">
              <legend class="lbl">{{ t('sala.ritmo') }}</legend>
              <div ref="segTc" class="seg t">
                <span class="ind" aria-hidden="true"></span>
                <template v-for="config in store.configuraciones" :key="config.id">
                  <input
                    :id="`tc-${config.id}`"
                    v-model.number="store.idConfiguracionPartida"
                    type="radio"
                    name="tc"
                    :value="config.id"
                    @change="onRadioChange(segTc)"
                  />
                  <label :for="`tc-${config.id}`">
                    <b>{{ formatearRitmo(config) }}</b>
                    <small>{{ nombreRitmo(config.modalidadTiempo) }}</small>
                  </label>
                </template>
              </div>
            </fieldset>
          </fieldset>

          <!-- Resumen de selección -->
          <div class="sum">
            <span class="lbl">{{ t('sala.seleccion') }}</span>
            <b>{{ resumenSeleccion }}</b>
          </div>

          <!-- Estado de búsqueda / Animación matriz de puntos -->
          <div class="q" :class="{ on: store.pendiente || store.idPartidaEncontrada !== null }">
            <div class="matrix" aria-hidden="true">
              <i
                v-for="(activo, index) in puntosMatriz"
                :key="index"
                :class="{ on: activo }"
              />
            </div>
            <div class="st" role="status" aria-live="polite">
              <template v-if="store.idPartidaEncontrada !== null">
                {{ t('sala.rivalEncontrado') }}
              </template>
              <template v-else-if="store.pendiente">
                [Buscando] {{ tiempoFormateado }}
              </template>
            </div>
          </div>

          <!-- Error -->
          <div v-if="textoFallo" class="form-error" role="alert">
            <p class="st" style="color: var(--red)">{{ textoFallo }}</p>
            <button
              type="button"
              class="pb"
              style="margin-top: 8px; height: 32px"
              @click="store.limpiar()"
            >
              {{ t('sala.reiniciar') }}
            </button>
          </div>

          <!-- Botón de acción principal -->
          <button
            type="submit"
            class="pb pri"
            :disabled="!puedeBuscar && !store.pendiente"
          >
            {{ store.pendiente ? t('sala.cancelar') : t('sala.buscar') }}
          </button>
        </form>
      </div>
    </section>
  </div>
</template>

<style scoped>
.wrap {
  width: 100%;
  max-width: 640px;
  padding: 40px 32px 64px;
  box-sizing: border-box;
  display: block;
  height: auto;
  overflow: visible;
}

section,
.card,
fieldset {
  flex: none;
  height: auto;
  min-height: auto;
}

h1 {
  font: 800 clamp(28px, 4vw, 40px) / 1.1 'Doto', monospace;
  letter-spacing: 0.02em;
  text-transform: uppercase;
  margin-bottom: 8px;
  color: var(--t1);
}

.lead {
  font: 400 14px 'Space Grotesk', sans-serif;
  color: var(--t2);
  margin-bottom: var(--sec, 32px);
}

section {
  margin-bottom: var(--sec, 32px);
}

.sh {
  padding-bottom: 12px;
  margin-bottom: 16px;
  border-bottom: 1px solid var(--bd);
}

.sh h2 {
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin: 0;
  color: var(--t1);
}

.card {
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 20px;
  background: var(--bg);
}

fieldset {
  border: 0;
  padding: 0;
  margin: 0;
  min-width: 0;
}

.grpf {
  margin-bottom: 24px;
}

.grpf legend {
  padding: 0;
  margin-bottom: 8px;
}

/* ── Segmented control ────────────────────────────────────── */
.seg {
  position: relative;
  display: flex;
  gap: 4px;
  padding: 4px;
  border: 1px solid var(--bd2);
  border-radius: 999px;
}

.seg input {
  position: absolute;
  width: 1px;
  height: 1px;
  opacity: 0;
}

.seg label {
  position: relative;
  z-index: 1;
  flex: 1;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  height: 40px;
  border-radius: 999px;
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t1);
  cursor: pointer;
  transition:
    color 0.3s var(--fl),
    background 0.2s var(--fl);
}

.seg label:hover {
  background: var(--bd);
}

.seg input:checked + label,
.seg input:checked + label:hover {
  color: var(--bg);
  background: transparent;
}

.seg input:focus-visible + label {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

/* Indicador deslizante */
.seg .ind {
  position: absolute;
  left: 0;
  top: 0;
  border-radius: 999px;
  background: var(--t1);
  z-index: 0;
  transition:
    transform 0.5s var(--fl),
    width 0.5s var(--fl),
    height 0.5s var(--fl);
}

/* Variante tall para control de tiempo */
.seg.t label {
  height: 56px;
  gap: 2px;
}

.seg.t label b {
  font: 700 16px 'Space Mono', monospace;
  letter-spacing: 0.04em;
}

.seg.t label small {
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  color: var(--t2);
}

.seg.t input:checked + label small {
  color: var(--bg);
}

fieldset:disabled .seg {
  opacity: 0.55;
}

/* ── Resumen ──────────────────────────────────────────────── */
.sum {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  margin: 8px 0 16px;
  padding-top: 20px;
  border-top: 1px solid var(--bd);
}

.sum b {
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t1);
}

/* ── Estado de búsqueda ───────────────────────────────────── */
.q {
  display: none;
  align-items: center;
  gap: 16px;
  margin-bottom: 16px;
}

.q.on {
  display: flex;
}

.matrix {
  display: grid;
  grid-template-columns: repeat(5, 5px);
  gap: 4px;
  flex: none;
}

.matrix i {
  width: 5px;
  height: 5px;
  border-radius: 50%;
  background: var(--bd);
}

.matrix i.on {
  background: var(--t1);
}

.st {
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  line-height: 1.6;
  color: var(--t1);
}

/* ── Botones ──────────────────────────────────────────────── */
.pb {
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  height: 40px;
  padding: 0 20px;
  border-radius: 999px;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  white-space: nowrap;
  flex: none;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
  box-sizing: border-box;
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
  border-color: var(--bd2);
  cursor: not-allowed;
}

.pb.pri {
  background: var(--t1);
  color: var(--bg);
  border-color: var(--t1);
  height: 48px;
  width: 100%;
}

.pb.pri:hover:not(:disabled) {
  background: transparent;
  color: var(--t1);
}

.pb.pri:disabled {
  background: transparent;
  color: var(--t3);
  border-color: var(--bd2);
}

/* ── Misc ─────────────────────────────────────────────────── */
.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

.row {
  display: flex;
  gap: 12px;
  align-items: flex-end;
}

.row .f {
  flex: 1;
}

.row .f label {
  display: block;
  margin-bottom: 8px;
}

.row input {
  width: 100%;
  height: 40px;
  border-radius: 999px;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  padding: 0 20px;
  font: 400 14px 'Space Grotesk', sans-serif;
  box-sizing: border-box;
}

.row input::placeholder {
  color: var(--t3);
  opacity: 0.5;
}

.row input:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

.form-error {
  margin-bottom: 16px;
}

/* ── Responsive ───────────────────────────────────────────── */
@media (max-width: 640px) {
  .wrap {
    padding: 20px 16px 32px;
  }

  .seg.t {
    flex-wrap: wrap;
    border-radius: 28px;
  }

  .seg.t label {
    flex: 1 1 28%;
  }

  .row {
    flex-direction: column;
    align-items: stretch;
  }
}

@media (prefers-reduced-motion: reduce) {
  * {
    transition: none !important;
    animation: none !important;
  }
}
</style>
