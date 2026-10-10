<!-- LogroCard.vue ──────────────────────────────────────────────────
  Tarjeta de logro individual.
  - Desbloqueado: fondo --t1, texto --bg (inversión), barra llena.
  - Bloqueado: borde normal, texto --t3, barra parcial.
  ────────────────────────────────────────────────────────────────── -->
<script setup lang="ts">
import type { LogroUsuario } from '@/shared/bff/estadisticas'

const props = defineProps<{ logro: LogroUsuario }>()

const N = Math.min(props.logro.meta, 10)
const encendidos = Math.round((props.logro.progreso / props.logro.meta) * N)

function segClass(i: number): string {
  if (props.logro.desbloqueado) return i < N ? 'on' : ''
  return i < encendidos ? 'on' : ''
}
</script>

<template>
  <div class="ach" :class="{ u: logro.desbloqueado }">
    <h3>
      <span class="dm" aria-hidden="true" />
      {{ logro.tipo }}
    </h3>
    <p>{{ logro.descripcion ?? '' }}</p>

    <!-- Barra de progreso segmentada -->
    <div
      class="seg"
      role="img"
      :aria-label="`${logro.progreso} de ${logro.meta}`"
    >
      <i v-for="i in N" :key="i" :class="segClass(i - 1)" />
    </div>

    <!-- Pie: estado y contador -->
    <div class="row lbl">
      <span>
        {{ logro.desbloqueado ? (logro.fechaDesbloqueo ? `Desbloqueado · ${fmtFecha(logro.fechaDesbloqueo)}` : 'Desbloqueado') : 'Pendiente' }}
      </span>
      <span>{{ logro.progreso }} / {{ logro.meta }}</span>
    </div>
  </div>
</template>

<script lang="ts">
// Helper estático fuera del setup para no arrastrar computed
function fmtFecha(iso: string): string {
  try {
    return new Date(iso).toLocaleDateString('es', { day: 'numeric', month: 'short', year: 'numeric' })
  } catch {
    return iso
  }
}
</script>

<style scoped>
.ach {
  display: flex;
  flex-direction: column;
  gap: 8px;
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 20px;
}

.ach h3 {
  display: flex;
  align-items: center;
  gap: 8px;
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.ach p {
  font: 400 13px / 1.4 'Space Grotesk', sans-serif;
  color: var(--t3);
  min-height: 36px;
  margin: 0;
}

/* Rombo indicador */
.dm {
  width: 10px;
  height: 10px;
  transform: rotate(45deg);
  border: 1px solid currentColor;
  flex: none;
  display: inline-block;
}

/* Estado desbloqueado: inversión total */
.ach.u {
  background: var(--t1);
  border-color: var(--t1);
  color: var(--bg);
}

.ach.u p,
.ach.u .row {
  color: var(--bg);
}

.ach.u .dm {
  background: currentColor;
}

/* Barra segmentada */
.seg {
  display: flex;
  gap: 3px;
  height: 6px;
}

.seg i {
  flex: 1;
  background: var(--bd);
}

.seg i.on {
  background: var(--t1);
}

/* En modo desbloqueado la paleta se invierte */
.ach.u .seg i {
  background: color-mix(in srgb, var(--bg) 25%, transparent);
}

.ach.u .seg i.on {
  background: var(--bg);
}

/* Pie */
.row {
  display: flex;
  justify-content: space-between;
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}
</style>
