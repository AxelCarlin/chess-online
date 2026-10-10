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

function formatearFecha(iso: string | null): string {
  if (!iso) return '—'
  try {
    const f = new Date(iso)
    return f.toLocaleDateString(undefined, {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    })
  } catch {
    return iso
  }
}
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
      <!-- Ficha de usuario y Elo -->
      <section class="perfil-rejilla-superior">
        <div class="card-nothing perfil-usuario-card">
          <div class="card-nothing__hd">
            <span class="label text-muted">{{ sesion.usuario?.correo }}</span>
          </div>
          <div class="card-nothing__bd">
            <h2 class="perfil-nombre mono">{{ sesion.usuario?.nombre }}</h2>
            <p class="text-sm text-muted mono">ID #{{ stats.idUsuario }}</p>
          </div>
        </div>

        <div class="card-nothing elo-card">
          <div class="card-nothing__hd">
            <span class="label text-muted">{{ t('perfil.elo') }}</span>
          </div>
          <div class="card-nothing__bd">
            <div class="elo-valor mono font-bold">{{ stats.puntuacionTotal }}</div>
            <p class="text-xs text-muted mono">
              {{ stats.ultimaPartida ? t('perfil.desbloqueadoEl', { fecha: formatearFecha(stats.ultimaPartida) }) : '—' }}
            </p>
          </div>
        </div>

        <div class="card-nothing rachas-card">
          <div class="card-nothing__hd">
            <span class="label text-muted">{{ t('perfil.rachas') }}</span>
          </div>
          <div class="card-nothing__bd rachas-datos">
            <div>
              <span class="label text-muted">{{ t('perfil.rachaActual') }}</span>
              <div class="mono font-bold text-xl">{{ stats.mejorRachaActual }}</div>
            </div>
            <div>
              <span class="label text-muted">{{ t('perfil.mejorRacha') }}</span>
              <div class="mono font-bold text-xl">{{ stats.mejorRachaHistorial }}</div>
            </div>
          </div>
        </div>
      </section>

      <!-- Estadísticas de partidas -->
      <section class="card-nothing">
        <div class="card-nothing__hd">
          <span class="label text-muted">{{ t('perfil.resumen') }}</span>
          <span class="mono text-muted text-sm">{{ t('perfil.efectividad') }}: {{ porcentajeVictorias }}</span>
        </div>
        <div class="card-nothing__bd">
          <div class="stats-metricas">
            <div class="metrica">
              <span class="metrica__valor mono font-bold">{{ stats.totalPartidas }}</span>
              <span class="metrica__label label text-muted">{{ t('perfil.jugadas') }}</span>
            </div>
            <div class="metrica metrica--victoria">
              <span class="metrica__valor mono font-bold">{{ stats.partidasGanadas }}</span>
              <span class="metrica__label label">{{ t('perfil.ganadas') }}</span>
            </div>
            <div class="metrica metrica--tablas">
              <span class="metrica__valor mono font-bold">{{ stats.partidasEmpatadas }}</span>
              <span class="metrica__label label">{{ t('perfil.tablas') }}</span>
            </div>
            <div class="metrica metrica--derrota">
              <span class="metrica__valor mono font-bold">{{ stats.partidasPerdidas }}</span>
              <span class="metrica__label label">{{ t('perfil.perdidas') }}</span>
            </div>
          </div>
        </div>
      </section>

      <!-- Vitrina de logros -->
      <section class="card-nothing">
        <div class="card-nothing__hd">
          <span class="label text-muted">{{ t('perfil.logros') }}</span>
          <span class="mono text-muted text-sm">
            {{ t('perfil.logrosDesbloqueados', { desbloqueados: logrosDesbloqueados, total: stats.logros.length }) }}
          </span>
        </div>
        <div class="card-nothing__bd">
          <div v-if="!stats.logros.length" class="text-muted mono text-sm">
            {{ t('perfil.sinLogros') }}
          </div>
          <div v-else class="logros-rejilla">
            <div
              v-for="logro in stats.logros"
              :key="logro.id"
              class="logro-item"
              :class="{ 'logro-item--desbloqueado': logro.desbloqueado }"
            >
              <div class="logro-item__cab">
                <span class="logro-item__icono" aria-hidden="true">
                  {{ logro.desbloqueado ? '✦' : '✧' }}
                </span>
                <span class="mono font-bold logro-item__titulo">{{ logro.tipo }}</span>
              </div>
              <p v-if="logro.descripcion" class="logro-item__desc text-muted">
                {{ logro.descripcion }}
              </p>
              <div class="logro-item__pie mono text-xs">
                <span v-if="logro.desbloqueado" class="logro-item__fecha">
                  {{ t('perfil.desbloqueadoEl', { fecha: formatearFecha(logro.fechaDesbloqueo) }) }}
                </span>
                <span v-else class="text-muted">
                  {{ t('perfil.enProgreso', { progreso: logro.progreso, meta: logro.meta }) }}
                </span>
              </div>
            </div>
          </div>
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped>
.perfil-view {
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-5);
  max-width: 900px;
}

.perfil-rejilla-superior {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
  gap: var(--nd-space-4);
}

.card-nothing {
  background: var(--nd-surface);
  border: 1px solid var(--nd-border);
  display: flex;
  flex-direction: column;
}

.card-nothing__hd {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: var(--nd-space-3) var(--nd-space-4);
  border-bottom: 1px solid var(--nd-border);
  font-size: 11px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
}

.card-nothing__bd {
  padding: var(--nd-space-4);
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-3);
}

.perfil-nombre {
  font-size: 20px;
  margin: 0;
}

.elo-valor {
  font-size: 36px;
  line-height: 1;
  color: var(--nd-accent);
}

.rachas-datos {
  display: flex;
  justify-content: space-between;
  gap: var(--nd-space-4);
}

.text-xl {
  font-size: 24px;
}

.stats-metricas {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
  gap: var(--nd-space-4);
}

.metrica {
  display: flex;
  flex-direction: column;
  gap: 4px;
  padding: var(--nd-space-3);
  border: 1px solid var(--nd-border);
  background: var(--nd-surface-muted, var(--nd-surface));
}

.metrica__valor {
  font-size: 28px;
  line-height: 1;
}

.metrica--victoria {
  border-color: #2e7d32;
  color: #81c784;
}

.metrica--tablas {
  border-color: var(--nd-text-muted);
  color: var(--nd-text-muted);
}

.metrica--derrota {
  border-color: var(--nd-accent);
  color: var(--nd-accent);
}

.logros-rejilla {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(250px, 1fr));
  gap: var(--nd-space-3);
}

.logro-item {
  padding: var(--nd-space-3);
  border: 1px dashed var(--nd-border);
  background: var(--nd-surface);
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-2);
  opacity: 0.6;
}

.logro-item--desbloqueado {
  border-style: solid;
  border-color: var(--nd-border);
  opacity: 1;
  background: rgba(255, 255, 255, 0.02);
}

.logro-item__cab {
  display: flex;
  align-items: center;
  gap: var(--nd-space-2);
}

.logro-item__icono {
  color: var(--nd-accent);
}

.logro-item__titulo {
  font-size: 13px;
}

.logro-item__desc {
  font-size: 12px;
  line-height: 1.4;
  margin: 0;
}

.logro-item__fecha {
  color: #81c784;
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
  font-size: 11px;
}
</style>
