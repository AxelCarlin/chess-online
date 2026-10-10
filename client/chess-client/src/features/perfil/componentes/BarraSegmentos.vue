<!-- BarraSegmentos.vue ─────────────────────────────────────────────
  Barra de 20 segmentos discreta para visualizar proporciones V/E/D.
  Segmentos "on" → --t1, "d" → --t3, vacío → recuadro --bd2.
  ────────────────────────────────────────────────────────────────── -->
<script setup lang="ts">
const props = defineProps<{
  ganadas: number
  tablas: number
  perdidas: number
  total: number
  /** Número de segmentos totales (default 20) */
  segmentos?: number
}>()

const N = props.segmentos ?? 20

/** Devuelve un array de N estados: 'v' | 'e' | 'd' | 'l' (vacío) */
function slots(): ('v' | 'e' | 'd' | 'l')[] {
  if (props.total === 0) return Array(N).fill('l')
  const v = Math.round((props.ganadas / props.total) * N)
  const e = Math.round((props.tablas / props.total) * N)
  const d = N - v - e
  return [
    ...Array(v).fill('v'),
    ...Array(Math.max(0, e)).fill('e'),
    ...Array(Math.max(0, d)).fill('d'),
  ]
}

const pctV = props.total ? Math.round((props.ganadas / props.total) * 100) : 0
const pctE = props.total ? Math.round((props.tablas / props.total) * 100) : 0
const pctD = props.total ? Math.round((props.perdidas / props.total) * 100) : 0
</script>

<template>
  <div class="bseg-wrap">
    <!-- Barra de segmentos -->
    <div
      class="seg"
      role="img"
      :aria-label="`Victorias ${pctV}%, tablas ${pctE}%, derrotas ${pctD}%`"
    >
      <i
        v-for="(s, i) in slots()"
        :key="i"
        :class="s === 'v' ? 'on' : s === 'e' ? 'd' : s === 'd' ? 'l' : ''"
      />
    </div>

    <!-- Leyenda -->
    <div class="leg lbl">
      <span><i />&nbsp;V {{ pctV }}%</span>
      <span><i class="d" />&nbsp;E {{ pctE }}%</span>
      <span><i class="l" />&nbsp;D {{ pctD }}%</span>
    </div>
  </div>
</template>

<style scoped>
.bseg-wrap {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.seg {
  display: flex;
  gap: 3px;
  height: 10px;
}

.seg i {
  flex: 1;
  background: var(--bd);
}

.seg i.on { background: var(--t1); }
.seg i.d  { background: var(--t3); }
.seg i.l  { background: transparent; box-shadow: inset 0 0 0 1px var(--bd2); }

.leg {
  display: flex;
  gap: 20px;
  flex-wrap: wrap;
}

.leg span {
  display: flex;
  align-items: center;
  gap: 8px;
}

.leg i {
  width: 10px;
  height: 10px;
  display: inline-block;
  background: var(--t1);
  flex: none;
}

.leg i.d { background: var(--t3); }
.leg i.l { background: transparent; box-shadow: inset 0 0 0 1px var(--bd2); }

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}
</style>
