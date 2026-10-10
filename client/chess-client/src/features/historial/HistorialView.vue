<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { RouterLink } from 'vue-router'
import { useI18n } from '@/shared/i18n'
import { obtenerHistorial } from '@/shared/bff/partida'
import type { HistorialPartidasPaginado, ItemHistorialPartida } from '@/shared/bff/partida'

const { t, locale } = useI18n()

type FiltroResultado = 'all' | 'w' | 'd' | 'l'

const pagina = ref(1)
const tamano = ref(10)
const filtro = ref<FiltroResultado>('all')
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

function resultadoTipo(item: ItemHistorialPartida): 'w' | 'd' | 'l' | 'encurso' {
  if (item.estado === 'EnCurso') return 'encurso'
  if (!item.resultado || item.resultado === 'Tablas') return 'd'
  const ganoBlancas = item.resultado === 'VictoriaBlancas'
  const soyBlancas = item.colorDelUsuario === 'White'
  const gano = (ganoBlancas && soyBlancas) || (!ganoBlancas && !soyBlancas)
  return gano ? 'w' : 'l'
}

function resultadoTexto(item: ItemHistorialPartida): string {
  const tipo = resultadoTipo(item)
  if (tipo === 'encurso') return t('historial.enCurso')
  if (tipo === 'w') return t('historial.victoria')
  if (tipo === 'd') return t('historial.tablas')
  return t('historial.derrota')
}

function resultadoClase(item: ItemHistorialPartida): string {
  const tipo = resultadoTipo(item)
  if (tipo === 'w') return 'w'
  if (tipo === 'd') return 'd'
  if (tipo === 'l') return 'l'
  return 'encurso'
}

function formatearFecha(iso: string | null): string {
  if (!iso) return '—'
  try {
    const d = new Date(iso)
    const loc = locale.value === 'en' ? 'en-US' : 'es-ES'
    const fecha = d.toLocaleDateString(loc, {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
    })
    const hora = d.toLocaleTimeString(loc, {
      hour: '2-digit',
      minute: '2-digit',
      hour12: false,
    })
    return `${fecha} · ${hora}`
  } catch {
    return iso
  }
}

/** Partidas filtradas en el cliente */
const partidasFiltradas = computed(() => {
  if (!datos.value?.items) return []
  if (filtro.value === 'all') return datos.value.items
  return datos.value.items.filter((item) => resultadoTipo(item) === filtro.value)
})

const totalPartidasConteo = computed(() => partidasFiltradas.value.length)
</script>

<template>
  <main class="historial-main">
    <h1 class="historial-h1">{{ t('historial.titulo') }}</h1>

    <!-- Cargando -->
    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="lbl">{{ t('historial.cargando') }}</p>
    </div>

    <!-- Error -->
    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="lbl">{{ error }}</p>
      <button class="pb" type="button" @click="cargar(pagina)">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <template v-else-if="datos">
      <!-- Encabezado de sección + Filtros -->
      <div class="sh">
        <h2 class="mono">
          {{ totalPartidasConteo }} {{ totalPartidasConteo === 1 ? 'partida' : 'partidas' }}
        </h2>

        <div class="seg" role="group" aria-label="Filtrar por resultado">
          <button
            type="button"
            :aria-pressed="filtro === 'all'"
            @click="filtro = 'all'"
          >
            {{ t('historial.filtro.todas') }}
          </button>
          <button
            type="button"
            :aria-pressed="filtro === 'w'"
            @click="filtro = 'w'"
          >
            {{ t('historial.filtro.victorias') }}
          </button>
          <button
            type="button"
            :aria-pressed="filtro === 'd'"
            @click="filtro = 'd'"
          >
            {{ t('historial.filtro.tablas') }}
          </button>
          <button
            type="button"
            :aria-pressed="filtro === 'l'"
            @click="filtro = 'l'"
          >
            {{ t('historial.filtro.derrotas') }}
          </button>
        </div>
      </div>

      <!-- Contenedor Tabla -->
      <div class="box">
        <div v-if="!partidasFiltradas.length" class="empty">
          <b>[SIN PARTIDAS]</b>
          <p>
            {{ datos.items.length ? t('historial.sinCoincidencias') : t('historial.sinPartidas') }}
          </p>
        </div>

        <table v-else>
          <thead>
            <tr>
              <th scope="col">{{ t('historial.codigo') }}</th>
              <th scope="col">{{ t('historial.resultado') }}</th>
              <th scope="col" class="h-c">{{ t('historial.color') }}</th>
              <th scope="col">{{ t('historial.fecha') }}</th>
              <th scope="col" class="text-right">
                <span class="sr">{{ t('historial.verReplay') }}</span>
              </th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in partidasFiltradas" :key="item.idPartida">
              <td class="code">#{{ item.codigo }}</td>
              <td>
                <span class="res" :class="resultadoClase(item)">
                  {{ resultadoTexto(item) }}
                </span>
              </td>
              <td class="h-c">
                <span class="col-c">
                  <i :class="item.colorDelUsuario === 'White' ? 'w' : 'b'" />
                  {{ item.colorDelUsuario === 'White' ? t('partida.blancas') : t('partida.negras') }}
                </span>
              </td>
              <td class="fecha-cell">
                {{ formatearFecha(item.fechaInicio) }}
              </td>
              <td class="text-right">
                <RouterLink
                  class="pb"
                  :to="{ name: 'replay', params: { id: item.idPartida } }"
                  :aria-label="`${t('historial.verReplay')} #${item.codigo}`"
                >
                  <span class="tx">{{ t('historial.verReplay') }}</span>
                  <svg class="i" viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M5 12h14M13 6l6 6-6 6" />
                  </svg>
                </RouterLink>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Paginador -->
      <div v-if="datos.totalPaginas > 1" class="pager">
        <button
          class="pb"
          type="button"
          :disabled="pagina <= 1"
          :aria-label="t('historial.anterior')"
          @click="pagina--"
        >
          <svg class="i" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M15 6l-6 6 6 6" />
          </svg>
          <span class="tx">{{ t('historial.anterior') }}</span>
        </button>

        <span class="lbl">
          {{ t('historial.pagina', { actual: pagina, total: datos.totalPaginas }) }}
        </span>

        <button
          class="pb"
          type="button"
          :disabled="pagina >= datos.totalPaginas"
          :aria-label="t('historial.siguiente')"
          @click="pagina++"
        >
          <span class="tx">{{ t('historial.siguiente') }}</span>
          <svg class="i" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M9 6l6 6-6 6" />
          </svg>
        </button>
      </div>
    </template>
  </main>
</template>

<style scoped>
/* ── Layout Principal ─────────────────────────────────────── */
.historial-main {
  width: 100%;
  max-width: 992px;
  padding: 40px 32px 64px;
  display: flex;
  flex-direction: column;
}

.historial-h1 {
  font: 800 clamp(28px, 4vw, 40px) / 1.1 'Doto', monospace;
  letter-spacing: 0.02em;
  text-transform: uppercase;
  margin-bottom: 32px;
  color: var(--t1);
}

/* ── Encabezado de sección + Filtros ───────────────────────── */
.sh {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  flex-wrap: wrap;
  padding-bottom: 12px;
  margin-bottom: 16px;
  border-bottom: 1px solid var(--bd);
}

.sh h2 {
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t1);
  margin: 0;
}

/* ── Segmented Control (Filtros) ──────────────────────────── */
.seg {
  display: flex;
  gap: 4px;
}

.seg button {
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  height: 32px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid var(--bd);
  background: transparent;
  color: var(--t2);
  cursor: pointer;
  transition: background 0.2s var(--fl), color 0.2s var(--fl), border-color 0.2s var(--fl);
}

.seg button:hover {
  color: var(--t1);
  border-color: var(--bd2);
}

.seg button[aria-pressed='true'] {
  background: var(--t1);
  color: var(--bg);
  border-color: var(--t1);
}

.seg button:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

/* ── Contenedor Tabla ─────────────────────────────────────── */
.box {
  border: 1px solid var(--bd);
  border-radius: 16px;
  overflow: hidden;
  background: var(--bg);
}

table {
  width: 100%;
  border-collapse: collapse;
}

th {
  text-align: left;
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
  padding: 16px 20px 12px;
  background: var(--bg);
}

td {
  height: 64px;
  padding: 0 20px;
  border-top: 1px solid var(--bd);
  font: 400 13px 'Space Grotesk', sans-serif;
  color: var(--t2);
  white-space: nowrap;
  vertical-align: middle;
}

tbody tr {
  transition: background 0.2s var(--fl);
}

tbody tr:hover {
  background: var(--bd);
}

td.code {
  font: 700 13px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  color: var(--t1);
}

td:last-child,
th:last-child {
  text-align: right;
}

/* ── Badges de Resultado ───────────────────────────────────── */
.res {
  display: inline-flex;
  align-items: center;
  height: 24px;
  padding: 0 12px;
  border-radius: 999px;
  font: 700 10px 'Space Mono', monospace;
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
  box-shadow: inset 0 0 0 1px var(--bd2);
  color: var(--t1);
}

.res.encurso {
  box-shadow: inset 0 0 0 1px var(--t1);
  color: var(--t1);
}

/* ── Indicador de Color ────────────────────────────────────── */
.col-c {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.col-c i {
  width: 12px;
  height: 12px;
  border: 1px solid var(--t1);
  display: inline-block;
  flex: none;
}

.col-c i.w {
  background: #ffffff;
}

.col-c i.b {
  background: #000000;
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
  gap: 8px;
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

/* ── Paginador ────────────────────────────────────────────── */
.pager {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-top: 16px;
}

/* ── Estado Vacío ─────────────────────────────────────────── */
.empty {
  padding: 64px 20px;
  text-align: center;
}

.empty b {
  display: block;
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  margin-bottom: 8px;
  color: var(--t1);
}

.empty p {
  font-size: 13px;
  color: var(--t3);
  margin: 0;
}

/* ── Accesibilidad Screen Reader ──────────────────────────── */
.sr {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0 0 0 0);
  white-space: nowrap;
}

.mono {
  font-family: 'Space Mono', monospace;
  text-transform: uppercase;
  letter-spacing: 0.08em;
}

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

.text-right {
  text-align: right;
}

/* ── Responsive ───────────────────────────────────────────── */
@media (max-width: 760px) {
  .historial-main {
    padding: 24px 20px 48px;
  }

  .h-c {
    display: none;
  }

  td,
  th {
    padding-left: 12px;
    padding-right: 12px;
  }

  .pb .tx {
    display: none;
  }
}
</style>
