<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from '@/shared/i18n'
import { useMatchmakingStore } from '@/shared/stores/matchmaking'
import { agruparPorModalidad, claveRitmo, formatearRitmo } from './ritmos'

const { t } = useI18n()
const router = useRouter()
const store = useMatchmakingStore()

const grupos = computed(() => agruparPorModalidad(store.configuraciones))

function nombreRitmo(descripcion: string): string {
  const clave = claveRitmo(descripcion)
  return clave ? t(clave) : descripcion
}

const puedeBuscar = computed(
  () =>
    !store.enviando &&
    store.idTipoPartida !== null &&
    store.idModalidadPartida !== null &&
    store.idConfiguracionPartida !== null,
)

const ritmoElegido = computed(() =>
  store.configuracionElegida ? formatearRitmo(store.configuracionElegida) : '',
)

const textoFallo = computed(() => {
  const fallo = store.fallo
  if (!fallo) return ''
  return fallo.tipo === 'red' ? t('sala.errorRed') : fallo.mensaje
})

// Cronómetro de espera. Se apoya en el instante local en que arrancó la
// búsqueda para no depender de la zona horaria del `fechaSolicitud` del BFF.
const inicio = ref<number | null>(null)
const ahora = ref(Date.now())
const segundosEspera = computed(() => {
  if (!store.pendiente || inicio.value === null) return 0
  return Math.max(0, Math.floor((ahora.value - inicio.value) / 1000))
})

let reloj: number | undefined
let sondeo: number | undefined

function iniciarTemporizadores(): void {
  if (inicio.value === null) inicio.value = Date.now()
  ahora.value = Date.now()
  if (reloj === undefined) {
    reloj = window.setInterval(() => {
      ahora.value = Date.now()
    }, 1000)
  }
  // Sondeo mientras se espera oponente. El emparejamiento notificado por
  // SignalR es una mejora propuesta; el MVP usa `/status`.
  if (sondeo === undefined) {
    sondeo = window.setInterval(() => {
      void store.refrescar()
    }, 2500)
  }
}

function detenerTemporizadores(): void {
  if (reloj !== undefined) {
    window.clearInterval(reloj)
    reloj = undefined
  }
  if (sondeo !== undefined) {
    window.clearInterval(sondeo)
    sondeo = undefined
  }
  inicio.value = null
}

async function buscar(): Promise<void> {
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

onMounted(async () => {
  await store.cargarCatalogos()
  await store.refrescar()
  if (store.pendiente) iniciarTemporizadores()
  const id = store.idPartidaEncontrada
  if (id !== null) irAPartida(id)
})

onUnmounted(() => {
  detenerTemporizadores()
})
</script>

<template>
  <section class="vista">
    <header class="vista__cab">
      <p class="label">{{ t('sala.etiqueta') }}</p>
      <h1 class="titulo">{{ t('sala.titulo') }}</h1>
      <p class="vista__desc">{{ t('sala.descripcion') }}</p>
    </header>

    <!-- Selección de partida -->
    <form v-if="!store.pendiente" class="match__form" @submit.prevent="buscar">
      <div class="field">
        <label for="m-tipo">{{ t('sala.tipo') }}</label>
        <select id="m-tipo" v-model.number="store.idTipoPartida">
          <option v-for="opcion in store.tiposPartida" :key="opcion.id" :value="opcion.id">
            {{ opcion.descripcion }}
          </option>
        </select>
      </div>

      <div class="field">
        <label for="m-modalidad">{{ t('sala.modalidad') }}</label>
        <select id="m-modalidad" v-model.number="store.idModalidadPartida">
          <option v-for="opcion in store.modalidadesPartida" :key="opcion.id" :value="opcion.id">
            {{ opcion.descripcion }}
          </option>
        </select>
      </div>

      <div class="field">
        <label for="m-ritmo">{{ t('sala.ritmo') }}</label>
        <select id="m-ritmo" v-model.number="store.idConfiguracionPartida">
          <optgroup
            v-for="grupo in grupos"
            :key="grupo.modalidad"
            :label="nombreRitmo(grupo.modalidad)"
          >
            <option
              v-for="config in grupo.configuraciones"
              :key="config.id"
              :value="config.id"
            >
              {{ formatearRitmo(config) }}
            </option>
          </optgroup>
        </select>
      </div>

      <div v-if="textoFallo" class="form-error" role="alert">
        <p>{{ textoFallo }}</p>
        <button type="button" class="btn btn--fantasma" style="margin-top: 8px" @click="store.limpiar()">
          {{ t('sala.reiniciar') }}
        </button>
      </div>

      <div class="form-actions">
        <button type="submit" class="btn btn--primario" :disabled="!puedeBuscar">
          {{ t('sala.buscar') }}
        </button>
      </div>
    </form>

    <!-- Esperando oponente -->
    <div v-else class="panel-alerta match__espera" role="status">
      <span class="status-dot status-dot--acento" />
      <div class="match__espera-datos">
        <p class="label">{{ t('sala.buscando', { ritmo: ritmoElegido }) }}</p>
        <p class="vista__desc">{{ t('sala.espera') }}</p>
        <p class="match__tiempo">
          {{ segundosEspera }}<small>s</small>
        </p>
        <div class="form-actions">
          <button type="button" class="btn btn--acento" @click="cancelar">
            {{ t('sala.cancelar') }}
          </button>
        </div>
      </div>
    </div>
  </section>
</template>
