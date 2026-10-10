<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'
import { obtenerRanking } from '@/shared/bff/estadisticas'
import type { ItemRanking, RankingPaginado } from '@/shared/bff/estadisticas'

const { t } = useI18n()
const sesion = useSesionStore()

const categoria = ref('elo')
const pagina = ref(1)
const tamano = ref(20)
const datos = ref<RankingPaginado | null>(null)
const cargando = ref(true)
const error = ref<string | null>(null)

async function cargar(p: number): Promise<void> {
  cargando.value = true
  error.value = null
  try {
    datos.value = await obtenerRanking(categoria.value, p, tamano.value)
    pagina.value = p
  } catch {
    error.value = t('ranking.error')
  } finally {
    cargando.value = false
  }
}

onMounted(() => {
  void cargar(1)
})

watch(pagina, (nueva) => {
  if (nueva !== datos.value?.page) {
    void cargar(nueva)
  }
})

watch(categoria, () => {
  void cargar(1)
})

function esUsuarioActual(item: ItemRanking): boolean {
  return (
    item.idUsuario === sesion.usuario?.id ||
    item.nombreUsuario.toLowerCase() === (sesion.usuario?.nombre || '').toLowerCase()
  )
}

const posicionActualPropia = computed(() => {
  if (!datos.value?.items) return null
  const encontrado = datos.value.items.find(esUsuarioActual)
  return encontrado ? encontrado.posicion : null
})
</script>

<template>
  <div class="ranking-view">
    <div class="page-title-box">
      <div class="page-tag">{{ t('ranking.etiqueta') }}</div>
      <h1 class="page-title">{{ t('ranking.titulo') }}</h1>
    </div>

    <!-- Barra de selección de categoría -->
    <div class="ranking-categorias">
      <button
        class="btn btn--sm mono"
        :class="categoria === 'elo' ? 'btn--acento' : 'btn--fantasma'"
        type="button"
        @click="categoria = 'elo'"
      >
        ELO
      </button>
    </div>

    <div v-if="posicionActualPropia" class="banner-posicion mono text-sm" role="status">
      <span class="status-dot status-dot--acento" />
      <span>{{ t('ranking.tuPosicion', { pos: posicionActualPropia }) }}</span>
    </div>

    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="label">{{ t('ranking.cargando') }}</p>
    </div>

    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="label">{{ error }}</p>
      <button class="btn btn--fantasma" type="button" @click="cargar(pagina)">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <div v-else-if="!datos?.items.length" class="ranking-vacio mono text-muted">
      {{ t('ranking.sinRegistros') }}
    </div>

    <div v-else class="ranking-contenido">
      <div class="tabla-contenedor">
        <table class="tabla-nothing" aria-label="Tabla de clasificación">
          <thead>
            <tr>
              <th class="col-pos">{{ t('ranking.posicion') }}</th>
              <th>{{ t('ranking.jugador') }}</th>
              <th class="text-right">{{ t('ranking.puntuacion') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="item in datos.items"
              :key="item.idUsuario"
              class="fila-jugador"
              :class="{ 'fila-jugador--propia': esUsuarioActual(item) }"
            >
              <td class="mono font-bold col-pos">
                <span v-if="item.posicion === 1" class="pos-top pos-top--1">#1</span>
                <span v-else-if="item.posicion === 2" class="pos-top pos-top--2">#2</span>
                <span v-else-if="item.posicion === 3" class="pos-top pos-top--3">#3</span>
                <span v-else class="text-muted">#{{ item.posicion }}</span>
              </td>
              <td>
                <span class="mono font-bold">{{ item.nombreUsuario }}</span>
                <span v-if="esUsuarioActual(item)" class="badge-tu mono text-xs"> (TÚ)</span>
              </td>
              <td class="text-right mono font-bold elo-celda">
                {{ item.puntuacion }}
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div class="paginacion mono">
        <button
          class="btn btn--sm btn--fantasma"
          type="button"
          :disabled="pagina <= 1"
          @click="pagina--"
        >
          {{ t('ranking.anterior') }}
        </button>

        <span class="paginacion__info">
          {{ t('ranking.pagina', { actual: pagina, total: datos.totalPaginas || 1 }) }}
        </span>

        <button
          class="btn btn--sm btn--fantasma"
          type="button"
          :disabled="pagina >= (datos.totalPaginas || 1)"
          @click="pagina++"
        >
          {{ t('ranking.siguiente') }}
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.ranking-view {
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-4);
  max-width: 800px;
}

.ranking-categorias {
  display: flex;
  gap: var(--nd-space-2);
}

.banner-posicion {
  display: flex;
  align-items: center;
  gap: var(--nd-space-2);
  padding: var(--nd-space-3) var(--nd-space-4);
  border: 1px solid var(--nd-border);
  background: var(--nd-surface);
}

.ranking-vacio {
  padding: var(--nd-space-6);
  border: 1px dashed var(--nd-border);
  background: var(--nd-surface);
}

.tabla-contenedor {
  border: 1px solid var(--nd-border);
  background: var(--nd-surface);
  overflow-x: auto;
}

.tabla-nothing {
  width: 100%;
  border-collapse: collapse;
  text-align: left;
}

.tabla-nothing th {
  padding: var(--nd-space-3) var(--nd-space-4);
  font-family: var(--nd-font-mono);
  font-size: 11px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: var(--nd-text-muted);
  border-bottom: 1px solid var(--nd-border);
  background: var(--nd-surface-muted, var(--nd-surface));
}

.tabla-nothing td {
  padding: var(--nd-space-3) var(--nd-space-4);
  border-bottom: 1px solid var(--nd-border-subtle, var(--nd-border));
  font-size: 13px;
}

.fila-jugador:hover {
  background: rgba(255, 255, 255, 0.03);
}

.fila-jugador--propia {
  background: rgba(215, 25, 33, 0.06);
  border-left: 2px solid var(--nd-accent);
}

.col-pos {
  width: 80px;
}

.pos-top {
  display: inline-block;
  padding: 1px 6px;
  font-size: 11px;
}

.pos-top--1 {
  background: var(--nd-accent);
  color: #fff;
}

.pos-top--2 {
  border: 1px solid var(--nd-text-display);
}

.pos-top--3 {
  border: 1px solid var(--nd-border);
  color: var(--nd-text-muted);
}

.badge-tu {
  color: var(--nd-accent);
  margin-left: 6px;
}

.elo-celda {
  color: var(--nd-accent);
  font-size: 14px;
}

.paginacion {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--nd-space-4);
  padding: var(--nd-space-3) 0;
}

.paginacion__info {
  font-size: 12px;
  color: var(--nd-text-muted);
}

.text-right {
  text-align: right;
}

.font-bold {
  font-weight: 600;
}

.text-muted {
  color: var(--nd-text-muted);
}

.text-sm {
  font-size: 12px;
}

.text-xs {
  font-size: 10px;
}
</style>
