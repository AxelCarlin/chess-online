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



const maxPuntuacion = computed(() => {
  return datos.value?.items.length ? Math.max(...datos.value.items.map(i => i.puntuacion)) : 1000
})

function calcularSegmentos(puntuacion: number): number {
  return Math.max(1, Math.ceil((puntuacion / maxPuntuacion.value) * 20))
}

</script>

<template>
  <div class="ranking-view">
    <div class="page-title-box">
      <div class="page-tag">{{ t('ranking.etiqueta') }}</div>
      <h1 class="page-title doto-title">{{ t('ranking.titulo').toUpperCase() }}</h1>
    </div>

    <!-- Barra de selección de categoría -->
        <div class="ranking-filtros mono text-t3 text-sm" style="margin-bottom: var(--nd-space-2);">
      {{ t('ranking.orden') }}: <span class="font-bold text-t1">ELO</span>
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
                <span v-if="item.posicion === 1" class="pos-badge pos-badge--1">#1</span>
                <span v-else-if="item.posicion === 2" class="pos-badge pos-badge--2">#2</span>
                <span v-else-if="item.posicion === 3" class="pos-badge pos-badge--3">#3</span>
                <span v-else class="text-muted">#{{ item.posicion }}</span>
              </td>
              <td>
                <span class="mono text-t3">{{ item.nombreUsuario }}</span>
                <span v-if="esUsuarioActual(item)" class="badge-tu mono text-xs"> (TÚ)</span>
              </td>
                            <td class="text-right mono font-bold elo-celda">
                <div>{{ item.puntuacion }}</div>
                <div class="mbar" aria-hidden="true" style="justify-content: flex-end; width: 80px; margin-left: auto;">
                  <i v-for="n in 20" :key="n" :class="{ on: n <= calcularSegmentos(item.puntuacion) }" />
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div v-if="(datos?.totalPaginas || 1) > 1" class="paginacion mono">
        <button
          class="btn btn--pill"
          type="button"
          :disabled="pagina <= 1"
          @click="pagina--"
        >
          [ < ]
        </button>

        <span class="paginacion__info">
          {{ t('ranking.pagina', { actual: pagina, total: datos.totalPaginas || 1 }) }}
        </span>

        <button
          class="btn btn--pill"
          type="button"
          :disabled="pagina >= (datos.totalPaginas || 1)"
          @click="pagina++"
        >
          [ > ]
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>

.doto-title {
  font-family: var(--nd-font-dot);
  font-weight: 800;
  text-transform: uppercase;
}

.ranking-view {
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-5);
  max-width: 600px;
  margin: 0 auto;
  padding: var(--nd-space-5);
  width: 100%;
}

.page-title-box {
  margin-bottom: var(--nd-space-3);
}

.ranking-categorias {
  display: flex;
  justify-content: flex-start;
}

.seg {
  display: inline-flex;
  padding: 4px;
  background: transparent;
  border: 1px solid var(--bd);
  border-radius: 999px;
}
.seg-btn {
  background: transparent;
  border: none;
  color: var(--t2);
  padding: 6px 16px;
  border-radius: 999px;
  font-family: var(--nd-font-mono);
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.2s;
}
.seg-btn:hover {
  color: var(--t1);
}
.seg-btn--on {
  background: var(--t1);
  color: var(--bg);
}

.tabla-contenedor {
  border: 1px solid var(--bd);
  background: transparent;
  overflow-x: auto;
  border-radius: 16px;
}

.tabla-nothing {
  width: 100%;
  border-collapse: collapse;
  text-align: left;
}

.tabla-nothing th {
  padding: var(--nd-space-4) var(--nd-space-4);
  font-family: var(--nd-font-mono);
  font-size: 11px;
  font-weight: 400;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: var(--t3);
  border-bottom: 1px solid var(--bd);
}

.tabla-nothing td {
  padding: var(--nd-space-4) var(--nd-space-4);
  border-bottom: 1px solid var(--bd2);
  font-size: 13px;
  height: 48px;
}

.fila-jugador {
  transition: background 0.1s;
}

.fila-jugador:hover {
  background: rgba(255, 255, 255, 0.03);
}

.fila-jugador--propia {
  background: var(--t1);
  color: var(--bg);
}

.fila-jugador--propia .text-t2 {
  color: var(--bg);
}

.fila-jugador--propia .pos-badge {
  border-color: var(--bg);
  color: var(--bg);
}

.fila-jugador--propia .elo-celda {
  color: var(--bg);
}

.fila-jugador--propia .mbar i {
  background: rgba(0, 0, 0, 0.2);
}

.fila-jugador--propia .mbar i.on {
  background: var(--bg);
}

.col-pos {
  width: 70px;
}

.pos-badge {
  display: inline-block;
  padding: 2px 8px;
  font-size: 12px;
  border-radius: 4px;
}

.pos-badge--1 {
  background: var(--t1);
  color: var(--bg);
  font-weight: 700;
}

.fila-jugador--propia .pos-badge--1 {
  background: var(--bg);
  color: var(--t1);
}

.pos-badge--2 {
  border: 1px solid var(--t1);
  color: var(--t1);
}

.pos-badge--3 {
  border: 1px solid var(--t2);
  color: var(--t2);
}

.badge-tu {
  margin-left: 6px;
  font-weight: 700;
}

.elo-celda {
  font-size: 14px;
  color: var(--t1);
}

.text-t2 {
  color: var(--t2);
}

.mbar {
  display: flex;
  gap: 2px;
  height: 6px;
  margin-top: 6px;
}

.mbar i {
  flex: 1;
  background: var(--bd);
}

.mbar i.on {
  background: var(--t1);
}

.paginacion {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: var(--nd-space-4);
  padding: var(--nd-space-4) 0;
}

.paginacion__info {
  font-size: 12px;
  color: var(--t3);
}

.btn--pill {
  border-radius: 999px;
  padding: 8px 16px;
  border: 1px solid var(--bd);
  background: transparent;
  color: var(--t1);
  cursor: pointer;
  min-height: 44px;
}
.btn--pill:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}
.btn--pill:hover:not(:disabled) {
  border-color: var(--t1);
}
</style>
