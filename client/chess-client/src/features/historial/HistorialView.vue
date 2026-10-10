<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { RouterLink } from 'vue-router'
import { useI18n } from '@/shared/i18n'
import { obtenerHistorial } from '@/shared/bff/partida'
import type { HistorialPartidasPaginado, ItemHistorialPartida } from '@/shared/bff/partida'

const { t } = useI18n()

const pagina = ref(1)
const tamano = ref(10)
const datos = ref<HistorialPartidasPaginado | null>(null)
const cargando = ref(true)
const error = ref<string | null>(null)

async function cargar(p: number): Promise<void> {
  cargando.value = true
  error.value = null
  try {
    datos.value = await obtenerHistorial(p, tamano.value)
    pagina.value = p
  } catch {
    error.value = t('historial.error')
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

function resultadoTexto(item: ItemHistorialPartida): string {
  if (item.estado === 'EnCurso') return t('historial.enCurso')
  if (!item.resultado) return item.estado
  if (item.resultado === 'Tablas') return t('historial.tablas')
  const ganoBlancas = item.resultado === 'VictoriaBlancas'
  const soyBlancas = item.colorDelUsuario === 'White'
  const gano = (ganoBlancas && soyBlancas) || (!ganoBlancas && !soyBlancas)
  return gano ? t('historial.victoria') : t('historial.derrota')
}

function resultadoClase(item: ItemHistorialPartida): string {
  if (item.estado === 'EnCurso') return 'badge--encurso'
  if (item.resultado === 'Tablas') return 'badge--tablas'
  const ganoBlancas = item.resultado === 'VictoriaBlancas'
  const soyBlancas = item.colorDelUsuario === 'White'
  const gano = (ganoBlancas && soyBlancas) || (!ganoBlancas && !soyBlancas)
  return gano ? 'badge--victoria' : 'badge--derrota'
}

function formatearFecha(iso: string | null): string {
  if (!iso) return '—'
  try {
    const f = new Date(iso)
    return f.toLocaleDateString(undefined, {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    })
  } catch {
    return iso
  }
}
</script>

<template>
  <div class="historial-view">
    <div class="page-title-box">
      <div class="page-tag">{{ t('historial.etiqueta') }}</div>
      <h1 class="page-title">{{ t('historial.titulo') }}</h1>
    </div>

    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="label">{{ t('historial.cargando') }}</p>
    </div>

    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="label">{{ error }}</p>
      <button class="btn btn--fantasma" type="button" @click="cargar(pagina)">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <div v-else-if="!datos?.items.length" class="historial-vacio">
      <p class="mono text-muted">{{ t('historial.sinPartidas') }}</p>
      <RouterLink class="btn btn--acento" to="/">
        {{ t('nav.sala') }}
      </RouterLink>
    </div>

    <div v-else class="historial-contenido">
      <div class="tabla-contenedor">
        <table class="tabla-nothing" aria-label="Historial de partidas">
          <thead>
            <tr>
              <th>{{ t('historial.codigo') }}</th>
              <th>{{ t('historial.resultado') }}</th>
              <th>{{ t('historial.color') }}</th>
              <th>{{ t('historial.fecha') }}</th>
              <th class="text-right">{{ t('historial.verReplay') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in datos.items" :key="item.idPartida" class="fila-partida">
              <td class="mono font-bold">#{{ item.codigo }}</td>
              <td>
                <span class="badge" :class="resultadoClase(item)">
                  {{ resultadoTexto(item) }}
                </span>
              </td>
              <td class="mono text-sm">
                {{ item.colorDelUsuario === 'White' ? t('partida.blancas') : t('partida.negras') }}
              </td>
              <td class="mono text-sm text-muted">
                {{ formatearFecha(item.fechaInicio) }}
              </td>
              <td class="text-right">
                <RouterLink
                  class="btn btn--sm btn--fantasma mono"
                  :to="{ name: 'replay', params: { id: item.idPartida } }"
                >
                  {{ t('historial.verReplay') }}
                </RouterLink>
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
          {{ t('historial.anterior') }}
        </button>

        <span class="paginacion__info">
          {{ t('historial.pagina', { actual: pagina, total: datos.totalPaginas || 1 }) }}
        </span>

        <button
          class="btn btn--sm btn--fantasma"
          type="button"
          :disabled="pagina >= (datos.totalPaginas || 1)"
          @click="pagina++"
        >
          {{ t('historial.siguiente') }}
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.historial-view {
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-5);
  max-width: 900px;
}

.historial-vacio {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: var(--nd-space-4);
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

.fila-partida:hover {
  background: rgba(255, 255, 255, 0.03);
}

.badge {
  display: inline-block;
  padding: 2px 8px;
  font-family: var(--nd-font-mono);
  font-size: 10px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  border: 1px solid var(--nd-border);
}

.badge--victoria {
  border-color: #2e7d32;
  color: #81c784;
}

.badge--derrota {
  border-color: var(--nd-accent);
  color: var(--nd-accent);
}

.badge--tablas {
  border-color: var(--nd-text-muted);
  color: var(--nd-text-muted);
}

.badge--encurso {
  border-color: #f57c00;
  color: #ffb74d;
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

.text-sm {
  font-size: 12px;
}

.font-bold {
  font-weight: 600;
}
</style>
