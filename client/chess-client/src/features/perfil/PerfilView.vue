<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'
import { obtenerMisEstadisticas } from '@/shared/bff/estadisticas'
import type { EstadisticasUsuario } from '@/shared/bff/estadisticas'
import PerfilCard from './componentes/PerfilCard.vue'
import BarraSegmentos from './componentes/BarraSegmentos.vue'
import LogroCard from './componentes/LogroCard.vue'

const { t, locale } = useI18n()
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

onMounted(() => { void cargar() })

/** Monograma de 2 letras a partir del nombre de usuario */
const mono = computed(() => {
  const n = sesion.usuario?.nombre ?? ''
  const parts = n.trim().split(/\s+/)
  if (parts.length >= 2) return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
  return n.slice(0, 2).toUpperCase() || '?'
})

/** Texto de posición en ranking desde la última partida */
const eloSub = computed(() => {
  if (!stats.value) return ''
  const partes: string[] = []
  if (stats.value.ultimaPartida) {
    try {
      const d = new Date(stats.value.ultimaPartida)
      const loc = locale.value === 'en' ? 'en-US' : 'es-ES'
      const prefijo = locale.value === 'en' ? 'since' : 'desde'
      partes.push(
        `${prefijo} ${d.toLocaleDateString(loc, { day: 'numeric', month: 'short', year: 'numeric' })}`,
      )
    } catch { /* noop */ }
  }
  return partes.join(' · ')
})

/** Efectividad mínimo 5 partidas */
const efectividad = computed(() => {
  if (!stats.value || stats.value.totalPartidas < 5) return null
  return Math.round((stats.value.partidasGanadas / stats.value.totalPartidas) * 100)
})

const logrosDesbloqueados = computed(() =>
  stats.value?.logros.filter((l) => l.desbloqueado).length ?? 0,
)
</script>

<template>
  <main class="perfil-main">
    <h1 class="perfil-h1">{{ t('perfil.titulo') }}</h1>

    <!-- Estado: cargando -->
    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="lbl">{{ t('perfil.cargando') }}</p>
    </div>

    <!-- Estado: error -->
    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="lbl">{{ error }}</p>
      <button class="btn btn--fantasma" type="button" @click="cargar">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <template v-else-if="stats">

      <!-- ── Sección: Identidad ─────────────────────────────────── -->
      <section aria-label="Identidad" class="g">

        <!-- Jugador -->
        <div class="c">
          <PerfilCard :label="t('perfil.jugador')">
            <div class="id">
              <div class="mg">{{ mono }}</div>
              <div class="id-datos">
                <b class="mono">{{ sesion.usuario?.nombre }}</b>
                <div class="m mono">ID #{{ stats.idUsuario }}</div>
                <div class="sub" style="margin-top:2px">{{ sesion.usuario?.correo }}</div>
              </div>
            </div>
          </PerfilCard>
        </div>

        <!-- ELO -->
        <div class="c">
          <PerfilCard :label="t('perfil.elo')">
            <div class="big mono">{{ stats.puntuacionTotal }}</div>
            <div class="sub elo-sub">{{ eloSub || '—' }}</div>
          </PerfilCard>
        </div>

        <!-- Rachas -->
        <div class="c">
          <PerfilCard :label="t('perfil.rachas')">
            <div class="pair">
              <div>
                <div class="lbl">{{ t('perfil.rachaActual') }}</div>
                <div class="val mono">{{ stats.mejorRachaActual }}</div>
              </div>
              <div>
                <div class="lbl">{{ t('perfil.mejorRacha') }}</div>
                <div class="val mono">{{ stats.mejorRachaHistorial }}</div>
              </div>
            </div>
            <!-- Últimos 7 días de actividad (dot = jugó, t = hoy) -->
            <div
              class="dots"
              role="img"
              :aria-label="`Racha actual: ${stats.mejorRachaActual}`"
            >
              <i v-for="n in 6" :key="n" />
              <i class="t" />
            </div>
          </PerfilCard>
        </div>

      </section>

      <!-- ── Sección: Resumen de partidas ──────────────────────── -->
      <section aria-label="Resumen de partidas">
        <div class="sh">
          <h2 class="mono">{{ t('perfil.resumen') }}</h2>
          <span class="lbl">
            {{ t('perfil.efectividad') }} ·
            {{ efectividad !== null ? efectividad + '%' : t('perfil.sinDatos') }}
          </span>
        </div>

        <PerfilCard :wide="true">
          <!-- Métricas numéricas -->
          <div class="st">
            <div>
              <div class="val mono">{{ stats.totalPartidas }}</div>
              <div class="lbl">{{ t('perfil.jugadas') }}</div>
            </div>
            <div>
              <div class="val mono">{{ stats.partidasGanadas }}</div>
              <div class="lbl">{{ t('perfil.ganadas') }}</div>
            </div>
            <div>
              <div class="val mono">{{ stats.partidasEmpatadas }}</div>
              <div class="lbl">{{ t('perfil.tablas') }}</div>
            </div>
            <div>
              <div class="val mono">{{ stats.partidasPerdidas }}</div>
              <div class="lbl">{{ t('perfil.perdidas') }}</div>
            </div>
          </div>

          <!-- Barra segmentada -->
          <BarraSegmentos
            style="margin-top: 24px"
            :ganadas="stats.partidasGanadas"
            :tablas="stats.partidasEmpatadas"
            :perdidas="stats.partidasPerdidas"
            :total="stats.totalPartidas"
          />
        </PerfilCard>
      </section>

      <!-- ── Sección: Logros ────────────────────────────────────── -->
      <section aria-label="Logros">
        <div class="sh">
          <h2 class="mono">{{ t('perfil.logros') }}</h2>
          <span class="lbl">
            {{ t('perfil.logrosDesbloqueados', {
              desbloqueados: logrosDesbloqueados,
              total: stats.logros.length,
            }) }}
          </span>
        </div>

        <div v-if="!stats.logros.length" class="lbl" style="padding: 8px 0">
          {{ t('perfil.sinLogros') }}
        </div>

        <div v-else class="g">
          <div
            v-for="logro in stats.logros"
            :key="logro.id"
            class="c"
          >
            <LogroCard :logro="logro" />
          </div>
        </div>
      </section>

    </template>
  </main>
</template>

<style scoped>
/* ── Layout ───────────────────────────────────────────────── */
.perfil-main {
  width: 100%;
  max-width: 992px;
  padding: 40px 32px 64px;
  display: flex;
  flex-direction: column;
}

.perfil-h1 {
  font: 800 clamp(28px, 4vw, 40px) / 1.1 'Doto', monospace;
  letter-spacing: 0.02em;
  text-transform: uppercase;
  margin-bottom: 32px;
  color: var(--t1);
}

section {
  margin-bottom: 32px;
}

/* ── Layout ───────────────────────────────────────────────── */
.perfil-main {
  width: 100%;
  max-width: 992px;
  padding: 40px 32px 64px;
  display: flex;
  flex-direction: column;
}

.perfil-h1 {
  font: 800 clamp(28px, 4vw, 40px) / 1.1 'Doto', monospace;
  letter-spacing: 0.02em;
  text-transform: uppercase;
  margin-bottom: 32px;
  color: var(--t1);
}

section {
  margin-bottom: 32px;
}

/* ── Grid 12 columnas — minmax(0) evita que desborden ──── */
.g {
  display: grid;
  grid-template-columns: repeat(12, minmax(0, 1fr));
  gap: 12px;
}

/* Cada celda por defecto ocupa 4 de 12 cols (un tercio) */
.c {
  grid-column: span 4;
  min-width: 0;          /* permite que el contenido se comprima */
}

/* La tarjeta llena toda la altura de la celda */
.c > * {
  height: 100%;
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

/* ── Identidad ───────────────────────────────────────────── */
.id {
  display: flex;
  gap: 16px;
  align-items: center;
  margin-top: 12px;
}

.id-datos {
  min-width: 0;   /* permite truncar dentro del flex */
  overflow: hidden;
}

.id-datos b,
.id-datos .m,
.id-datos .sub {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.mg {
  width: 56px;
  height: 56px;
  border: 1px solid var(--t1);
  display: grid;
  place-items: center;
  font: 800 20px 'Doto', monospace;
  flex: none;
  color: var(--t1);
  letter-spacing: 0.04em;
}

.id b {
  display: block;
  font: 700 18px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  margin-bottom: 4px;
  color: var(--t1);
}

.m {
  font: 400 12px 'Space Mono', monospace;
  color: var(--t3);
  letter-spacing: 0.08em;
}

/* ── ELO ─────────────────────────────────────────────────── */
.big {
  font: 700 56px / 1 'Space Mono', monospace;
  margin: 12px 0 8px;
  color: var(--t1);
}

/* Una sola línea para no inflar la tarjeta */
.elo-sub {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

/* ── Rachas ──────────────────────────────────────────────── */
.pair {
  display: flex;
  gap: 32px;
  margin-top: 12px;
}

.val {
  font: 700 32px / 1 'Space Mono', monospace;
  margin-top: 8px;
  color: var(--t1);
}

/* Puntos de actividad (últimos 7 días) */
.dots {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-top: 20px;
}

.dots i {
  width: 8px;
  height: 8px;
  border-radius: 50%;
  background: var(--bd2);
  flex: none;
}

.dots i.on { background: var(--t1); }
.dots i.t  { background: transparent; border: 1px solid var(--t1); }

/* ── Resumen: grid métricas ──────────────────────────────── */
.st {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 12px;
}

/* ── Tipografía compartida ───────────────────────────────── */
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

/* ── Responsive ──────────────────────────────────────────── */
@media (max-width: 760px) {
  .perfil-main {
    padding: 24px 20px 48px;
  }

  .g > .c {
    grid-column: span 12;
  }

  .st {
    grid-template-columns: repeat(2, 1fr);
  }
}

@media (max-width: 640px) {
  .perfil-main {
    padding: 20px 16px 32px;
  }

  .perfil-h1 {
    margin-bottom: 20px;
  }

  .big {
    font-size: clamp(36px, 10vw, 56px);
  }
}

@media (max-width: 900px) and (min-width: 761px) {
  .g > .c:first-child {
    grid-column: span 12;
  }

  .g > .c:nth-child(2),
  .g > .c:nth-child(3) {
    grid-column: span 6;
  }
}
</style>
