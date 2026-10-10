<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'
import { obtenerMisEstadisticas } from '@/shared/bff/estadisticas'
import type { EstadisticasUsuario } from '@/shared/bff/estadisticas'

const { t, formatearNumero } = useI18n()
const sesion = useSesionStore()

const stats = ref<EstadisticasUsuario | null>(null)
const cargando = ref(true)
const error = ref<string | null>(null)

async function cargar(): Promise<void> {
  cargando.value = true
  error.value = null
  try {
    stats.value = await obtenerMisEstadisticas()
  } catch {
    error.value = t('perfil.error')
  } finally {
    cargando.value = false
  }
}

onMounted(() => {
  void cargar()
})

const porcentajeVictorias = computed(() => {
  if (!stats.value || stats.value.totalPartidas === 0) return '0%'
  const ratio = (stats.value.partidasGanadas / stats.value.totalPartidas) * 100
  return `${formatearNumero(Math.round(ratio))}%`
})

const logrosDesbloqueados = computed(() => {
  if (!stats.value?.logros) return 0
  return stats.value.logros.filter((l) => l.desbloqueado).length
})

const monograma = computed(() => {
  const n = sesion.usuario?.nombre ?? ''
  const parts = n.trim().split(/\s+/)
  if (parts.length >= 2) return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
  return n.slice(0, 2).toUpperCase()
})

const anchoGanadas = computed(() => {
  if (!stats.value || stats.value.totalPartidas === 0) return 0
  return Math.round((stats.value.partidasGanadas / stats.value.totalPartidas) * 100)
})
const anchoTablas = computed(() => {
  if (!stats.value || stats.value.totalPartidas === 0) return 0
  return Math.round((stats.value.partidasEmpatadas / stats.value.totalPartidas) * 100)
})
const anchoDerrota = computed(() => {
  if (!stats.value || stats.value.totalPartidas === 0) return 0
  return Math.round((stats.value.partidasPerdidas / stats.value.totalPartidas) * 100)
})
</script>

<template>
  <div class="perfil-view">
    <div class="page-title-box">
      <div class="page-tag">{{ t('perfil.etiqueta') }}</div>
      <h1 class="page-title">{{ t('perfil.titulo') }}</h1>
    </div>

    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="label">{{ t('perfil.cargando') }}</p>
    </div>

    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="label">{{ error }}</p>
      <button class="btn btn--fantasma" type="button" @click="cargar">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <template v-else-if="stats">
      <!-- Fila superior: identidad · ELO · rachas -->
      <section class="perfil-rejilla">
        <!-- Identidad -->
        <div class="card-nd">
          <div class="card-nd__hd">
            <span class="card-nd__tag">{{ t('perfil.jugador') }}</span>
          </div>
          <div class="card-nd__bd identidad-bd">
            <div class="monograma mono" aria-hidden="true">{{ monograma }}</div>
            <div class="identidad-datos">
              <p class="identidad-nombre mono">{{ sesion.usuario?.nombre }}</p>
              <p class="identidad-sub mono">ID #{{ stats.idUsuario }}</p>
              <p class="identidad-sub mono">{{ sesion.usuario?.correo }}</p>
            </div>
          </div>
        </div>

        <!-- ELO -->
        <div class="card-nd">
          <div class="card-nd__hd">
            <span class="card-nd__tag">{{ t('perfil.elo') }}</span>
          </div>
          <div class="card-nd__bd elo-bd">
            <div class="elo-valor mono">{{ stats.puntuacionTotal }}</div>
            <p class="elo-sub mono">{{ t('perfil.puntuacion') }}</p>
          </div>
        </div>

        <!-- Rachas -->
        <div class="card-nd">
          <div class="card-nd__hd">
            <span class="card-nd__tag">{{ t('perfil.rachas') }}</span>
          </div>
          <div class="card-nd__bd rachas-bd">
            <div class="racha-bloque">
              <span class="racha-label mono">{{ t('perfil.rachaActual') }}</span>
              <span class="racha-valor mono">{{ stats.mejorRachaActual }}</span>
            </div>
            <div class="racha-divisor" />
            <div class="racha-bloque">
              <span class="racha-label mono">{{ t('perfil.mejorRacha') }}</span>
              <span class="racha-valor mono">{{ stats.mejorRachaHistorial }}</span>
            </div>
          </div>
        </div>
      </section>

      <!-- Resumen de partidas -->
      <section class="card-nd card-nd--full">
        <div class="card-nd__hd">
          <span class="card-nd__tag">{{ t('perfil.resumen') }}</span>
          <span class="card-nd__meta mono">{{ t('perfil.efectividad') }}: {{ porcentajeVictorias }}</span>
        </div>
        <div class="card-nd__bd resumen-bd">
          <!-- Métricas numéricas -->
          <div class="metricas-fila">
            <div class="metrica">
              <span class="metrica__val mono">{{ stats.totalPartidas }}</span>
              <span class="metrica__lbl mono">{{ t('perfil.jugadas') }}</span>
            </div>
            <div class="metrica">
              <span class="metrica__val mono">{{ stats.partidasGanadas }}</span>
              <span class="metrica__lbl mono">{{ t('perfil.ganadas') }}</span>
            </div>
            <div class="metrica">
              <span class="metrica__val mono">{{ stats.partidasEmpatadas }}</span>
              <span class="metrica__lbl mono">{{ t('perfil.tablas') }}</span>
            </div>
            <div class="metrica">
              <span class="metrica__val mono">{{ stats.partidasPerdidas }}</span>
              <span class="metrica__lbl mono">{{ t('perfil.perdidas') }}</span>
            </div>
          </div>
          <!-- Barra segmentada V/E/D -->
          <div
            class="barra-segment"
            role="img"
            :aria-label="`${anchoGanadas}% ganadas, ${anchoTablas}% tablas, ${anchoDerrota}% perdidas`"
          >
            <div class="barra-segment__tramo barra-segment__tramo--v" :style="{ flexBasis: anchoGanadas + '%' }" />
            <div class="barra-segment__tramo barra-segment__tramo--e" :style="{ flexBasis: anchoTablas + '%' }" />
            <div class="barra-segment__tramo barra-segment__tramo--d" :style="{ flexBasis: anchoDerrota + '%' }" />
          </div>
          <div class="barra-leyenda mono">
            <span class="leyenda-item leyenda-item--v">V {{ anchoGanadas }}%</span>
            <span class="leyenda-item leyenda-item--e">E {{ anchoTablas }}%</span>
            <span class="leyenda-item leyenda-item--d">D {{ anchoDerrota }}%</span>
          </div>
        </div>
      </section>

      <!-- Logros -->
      <section class="card-nd card-nd--full">
        <div class="card-nd__hd">
          <span class="card-nd__tag">{{ t('perfil.logros') }}</span>
          <span class="card-nd__meta mono">
            {{ t('perfil.logrosDesbloqueados', { desbloqueados: logrosDesbloqueados, total: stats.logros.length }) }}
          </span>
        </div>
        <div class="card-nd__bd">
          <div v-if="!stats.logros.length" class="sin-logros mono">
            {{ t('perfil.sinLogros') }}
          </div>
          <div v-else class="logros-rejilla">
            <div
              v-for="logro in stats.logros"
              :key="logro.id"
              class="logro"
              :class="{ 'logro--activo': logro.desbloqueado }"
            >
              <div class="logro__cab">
                <span class="logro__icono mono" aria-hidden="true">
                  {{ logro.desbloqueado ? '✦' : '✧' }}
                </span>
                <span class="logro__tipo mono">{{ logro.tipo }}</span>
              </div>
              <p v-if="logro.descripcion" class="logro__desc mono">{{ logro.descripcion }}</p>
              <div class="logro__pie">
                <template v-if="logro.desbloqueado">
                  <span class="logro__badge mono">{{ t('perfil.desbloqueado') }}</span>
                </template>
                <template v-else>
                  <div class="logro__progreso-wrap">
                    <div
                      class="logro__progreso-fill"
                      :style="{ width: ((logro.progreso / logro.meta) * 100).toFixed(1) + '%' }"
                    />
                  </div>
                  <span class="logro__prog-txt mono">{{ logro.progreso }} / {{ logro.meta }}</span>
                </template>
              </div>
            </div>
          </div>
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped>
/* ── Layout base ───────────────────────────────────────── */
.perfil-view {
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-5);
  max-width: 1040px;
  margin: 0 auto;
  padding: 0 20px 40px;
}

/* ── Rejilla 3 columnas ─────────────────────────────────── */
.perfil-rejilla {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: var(--nd-space-4);
}

/* ── Tarjeta Nothing ────────────────────────────────────── */
.card-nd {
  background: var(--nd-surface);
  border: 1px solid var(--nd-border);
  display: flex;
  flex-direction: column;
}

.card-nd__hd {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 10px var(--nd-space-4);
  border-bottom: 1px solid var(--nd-border);
}

.card-nd__tag {
  font-family: var(--nd-font-mono, monospace);
  font-size: 10px;
  letter-spacing: 0.12em;
  text-transform: uppercase;
  color: var(--t3, #8c8c8c);
}

.card-nd__meta {
  font-size: 10px;
  letter-spacing: 0.08em;
  color: var(--t3, #8c8c8c);
}

.card-nd__bd {
  padding: var(--nd-space-4);
  flex: 1;
  display: flex;
  flex-direction: column;
  justify-content: center;
}

/* ── Identidad ───────────────────────────────────────────── */
.identidad-bd {
  flex-direction: row;
  align-items: center;
  gap: var(--nd-space-4);
  justify-content: flex-start;
}

.monograma {
  width: 48px;
  height: 48px;
  border: 1px solid var(--nd-border);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 18px;
  color: var(--t1, #fff);
  flex-shrink: 0;
  letter-spacing: 0.04em;
}

.identidad-datos {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.identidad-nombre {
  font-size: 16px;
  font-weight: 600;
  color: var(--t1, #fff);
  margin: 0;
}

.identidad-sub {
  font-size: 11px;
  color: var(--t3, #8c8c8c);
  margin: 0;
}

/* ── ELO ─────────────────────────────────────────────────── */
.elo-bd {
  gap: 6px;
}

.elo-valor {
  font-size: 42px;
  font-weight: 700;
  line-height: 1;
  color: var(--t1, #fff);
}

.elo-sub {
  font-size: 11px;
  color: var(--t3, #8c8c8c);
  margin: 0;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

/* ── Rachas ──────────────────────────────────────────────── */
.rachas-bd {
  flex-direction: row;
  align-items: center;
  gap: 0;
}

.racha-bloque {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 6px;
  align-items: center;
}

.racha-divisor {
  width: 1px;
  height: 40px;
  background: var(--nd-border);
  flex-shrink: 0;
}

.racha-label {
  font-size: 10px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: var(--t3, #8c8c8c);
}

.racha-valor {
  font-size: 32px;
  font-weight: 700;
  line-height: 1;
  color: var(--t1, #fff);
}

/* ── Resumen ─────────────────────────────────────────────── */
.resumen-bd {
  gap: var(--nd-space-4);
}

.metricas-fila {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: var(--nd-space-3);
}

.metrica {
  display: flex;
  flex-direction: column;
  gap: 4px;
  padding: var(--nd-space-3);
  border: 1px solid var(--nd-border);
}

.metrica__val {
  font-size: 28px;
  font-weight: 700;
  line-height: 1;
  color: var(--t1, #fff);
}

.metrica__lbl {
  font-size: 10px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: var(--t3, #8c8c8c);
}

/* Barra segmentada */
.barra-segment {
  display: flex;
  height: 4px;
  overflow: hidden;
  background: var(--nd-border);
  gap: 2px;
}

.barra-segment__tramo {
  height: 100%;
  transition: flex-basis 0.3s ease;
  min-width: 2px;
}

.barra-segment__tramo--v { background: var(--t1, #fff); }
.barra-segment__tramo--e { background: var(--t3, #8c8c8c); }
.barra-segment__tramo--d { background: var(--nd-border); }

.barra-leyenda {
  display: flex;
  gap: var(--nd-space-4);
}

.leyenda-item {
  font-size: 10px;
  letter-spacing: 0.08em;
  color: var(--t3, #8c8c8c);
  display: flex;
  align-items: center;
  gap: 6px;
}

.leyenda-item::before {
  content: '';
  display: inline-block;
  width: 8px;
  height: 2px;
}

.leyenda-item--v::before { background: var(--t1, #fff); }
.leyenda-item--e::before { background: var(--t3, #8c8c8c); }
.leyenda-item--d::before { background: var(--nd-border); }

/* ── Logros ──────────────────────────────────────────────── */
.sin-logros {
  font-size: 12px;
  color: var(--t3, #8c8c8c);
  padding: var(--nd-space-3) 0;
}

.logros-rejilla {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: var(--nd-space-3);
}

.logro {
  padding: var(--nd-space-3);
  border: 1px dashed var(--nd-border);
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-2);
  opacity: 0.5;
}

.logro--activo {
  border-style: solid;
  opacity: 1;
}

.logro__cab {
  display: flex;
  align-items: center;
  gap: var(--nd-space-2);
}

.logro__icono {
  font-size: 14px;
  color: var(--t1, #fff);
}

.logro__tipo {
  font-size: 12px;
  font-weight: 600;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t1, #fff);
}

.logro__desc {
  font-size: 11px;
  line-height: 1.5;
  color: var(--t3, #8c8c8c);
  margin: 0;
}

.logro__pie {
  display: flex;
  flex-direction: column;
  gap: 4px;
  margin-top: auto;
}

.logro__badge {
  display: inline-block;
  font-size: 10px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: var(--t1, #fff);
  border: 1px solid var(--t1, #fff);
  padding: 2px 6px;
  align-self: flex-start;
}

.logro__progreso-wrap {
  height: 2px;
  background: var(--nd-border);
  position: relative;
  overflow: hidden;
}

.logro__progreso-fill {
  position: absolute;
  left: 0;
  top: 0;
  height: 100%;
  background: var(--t2, #b3b3b3);
  transition: width 0.3s ease;
}

.logro__prog-txt {
  font-size: 10px;
  color: var(--t3, #8c8c8c);
}

/* ── Utilidades ──────────────────────────────────────────── */
.mono {
  font-family: var(--nd-font-mono, monospace);
}
</style>
