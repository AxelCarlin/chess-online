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

function esUsuarioActual(item: ItemRanking): boolean {
  return (
    item.idUsuario === sesion.usuario?.id ||
    item.nombreUsuario.toLowerCase() === (sesion.usuario?.nombre || '').toLowerCase()
  )
}

function monograma(nombre: string): string {
  const n = nombre.trim()
  return n.slice(0, 2).toUpperCase() || '?'
}

const BASE_ELO = 1000

const topElo = computed(() => {
  if (!datos.value?.items.length) return BASE_ELO
  return datos.value.items[0].puntuacion
})

function calcularSegmentos(puntuacion: number): number {
  const max = Math.max(1, topElo.value - BASE_ELO)
  const diff = Math.max(0, puntuacion - BASE_ELO)
  return Math.max(0, Math.min(20, Math.round((diff / max) * 20)))
}
</script>

<template>
  <main class="ranking-main">
    <h1 class="ranking-h1">{{ t('ranking.titulo') }}</h1>

    <!-- Estado: cargando -->
    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="lbl">{{ t('ranking.cargando') }}</p>
    </div>

    <!-- Estado: error -->
    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="lbl">{{ error }}</p>
      <button class="pb" type="button" @click="cargar(pagina)">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <template v-else-if="datos">
      <!-- Encabezado de sección -->
      <div class="sh">
        <h2 class="mono">
          {{ datos.total }} {{ datos.total === 1 ? 'jugador' : 'jugadores' }}
        </h2>
        <span class="lbl">{{ t('ranking.orden') }}: ELO</span>
      </div>

      <!-- Estado: sin registros -->
      <div v-if="!datos.items.length" class="box empty">
        <b class="lbl text-t1">[SIN JUGADORES]</b>
        <p class="sub" style="margin-top: 8px">{{ t('ranking.sinRegistros') }}</p>
      </div>

      <!-- Tabla de clasificación -->
      <div v-else class="box">
        <table aria-label="Tabla de clasificación">
          <thead>
            <tr>
              <th scope="col">{{ t('ranking.posicion') }}</th>
              <th scope="col">{{ t('ranking.jugador') }}</th>
              <th scope="col" class="hb">Distancia al líder</th>
              <th scope="col" class="text-right">{{ t('ranking.puntuacion') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="item in datos.items"
              :key="item.idUsuario"
              :class="{ me: esUsuarioActual(item) }"
            >
              <!-- Puesto -->
              <td>
                <span
                  class="rk mono"
                  :class="{ f: item.posicion === 1 }"
                >
                  #{{ item.posicion }}
                </span>
              </td>

              <!-- Jugador -->
              <td>
                <div class="pl">
                  <span class="mg mono">{{ monograma(item.nombreUsuario) }}</span>
                  <b class="mono">{{ item.nombreUsuario }}</b>
                  <small v-if="esUsuarioActual(item)" class="mono">(TÚ)</small>
                </div>
              </td>

              <!-- Distancia al líder (segmentos) -->
              <td class="hb">
                <div
                  class="bar"
                  role="img"
                  :aria-label="`${calcularSegmentos(item.puntuacion)} de 20 segmentos`"
                >
                  <i
                    v-for="k in 20"
                    :key="k"
                    :class="{ on: k <= calcularSegmentos(item.puntuacion) }"
                  />
                </div>
              </td>

              <!-- ELO -->
              <td class="elo text-right mono">
                {{ item.puntuacion }}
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
          {{ t('ranking.pagina', { actual: pagina, total: datos.totalPaginas }) }}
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

      <!-- Nota de pie -->
      <p class="lbl foot hb">Barra: distancia al líder, desde 1000 ELO</p>
    </template>
  </main>
</template>

<style scoped>
/* ── Layout ───────────────────────────────────────────────── */
.ranking-main {
  width: 100%;
  max-width: 992px;
  padding: 40px 32px 64px;
  display: flex;
  flex-direction: column;
}

.ranking-h1 {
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

/* ── Contenedor Tabla ─────────────────────────────────────── */
.box {
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 8px;
  background: var(--bg);
  overflow-x: auto;
  -webkit-overflow-scrolling: touch;
}

table {
  width: 100%;
  border-collapse: separate;
  border-spacing: 0 4px;
}

th {
  text-align: left;
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
  padding: 12px 12px 8px;
}

/* ── Variables de fila ────────────────────────────────────── */
tbody tr {
  --c1: var(--t1);
  --cu: var(--bd2);
}

tbody tr.me {
  --c1: var(--bg);
  --cu: color-mix(in srgb, var(--bg) 35%, transparent);
}

td {
  height: 64px;
  padding: 0 12px;
  font: 400 13px 'Space Grotesk', sans-serif;
  color: var(--c1);
  transition: background 0.2s var(--fl);
  vertical-align: middle;
}

td:first-child,
th:first-child {
  padding-left: 16px;
}

td:last-child,
th:last-child {
  padding-right: 16px;
  text-align: right;
}

td:first-child {
  border-radius: 12px 0 0 12px;
}

td:last-child {
  border-radius: 0 12px 12px 0;
}

tbody tr:hover td {
  background: var(--bd);
}

/* Fila del usuario actual (Invertida) */
tr.me td,
tr.me:hover td {
  background: var(--t1);
}

/* ── Badge de Puesto (.rk) ────────────────────────────────── */
.rk {
  display: inline-grid;
  place-items: center;
  min-width: 40px;
  height: 24px;
  padding: 0 10px;
  border-radius: 999px;
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.04em;
  border: 1px solid var(--c1);
}

.rk.f {
  background: var(--t1);
  color: var(--bg);
  border-color: transparent;
}

tr.me .rk.f {
  background: var(--bg);
  color: var(--t1);
  border-color: transparent;
}

/* ── Bloque Jugador ───────────────────────────────────────── */
.pl {
  display: flex;
  align-items: center;
  gap: 12px;
}

.mg {
  width: 28px;
  height: 28px;
  border: 1px solid var(--c1);
  display: grid;
  place-items: center;
  font: 800 13px 'Doto', monospace;
  flex: none;
}

.pl b {
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  color: var(--c1);
}

.pl small {
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--c1);
}

/* ── Barra de Distancia ───────────────────────────────────── */
.bar {
  display: flex;
  gap: 3px;
  height: 10px;
  width: 160px;
}

.bar i {
  flex: 1;
  background: var(--cu);
}

.bar i.on {
  background: var(--c1);
}

/* ── Valor ELO ────────────────────────────────────────────── */
.elo {
  color: var(--c1);
}

/* ── Valor ELO ────────────────────────────────────────────── */
.elo {
  font: 700 16px 'Space Mono', monospace;
  font-variant-numeric: tabular-nums;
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

.foot {
  margin-top: 16px;
}

/* ── Estado Vacío ─────────────────────────────────────────── */
.empty {
  padding: 64px 20px;
  text-align: center;
}

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

.sub {
  font: 400 13px 'Space Grotesk', sans-serif;
  color: var(--t2);
}

.mono {
  font-family: 'Space Mono', monospace;
  text-transform: uppercase;
  letter-spacing: 0.08em;
}

.text-right {
  text-align: right;
}

.text-t1 {
  color: var(--t1);
}

/* ── Responsive ───────────────────────────────────────────── */
@media (max-width: 760px) {
  .ranking-main {
    padding: 24px 20px 48px;
  }

  .hb {
    display: none;
  }

  .pb .tx {
    display: none;
  }
}

@media (max-width: 640px) {
  .ranking-main {
    padding: 20px 16px 32px;
  }

  .ranking-h1 {
    margin-bottom: 20px;
  }

  .bar {
    display: none;
  }
}
</style>
