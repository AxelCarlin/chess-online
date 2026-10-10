<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from '@/shared/i18n'
import { svgPieza } from '../piezas'
import type { ConjuntoPiezas } from '../piezas'
import type { MaterialTablero } from '../material'

const props = defineProps<{
  material: MaterialTablero
  conjunto: ConjuntoPiezas
}>()

const { t } = useI18n()

const segmentos = computed(() => {
  const balance = props.material.balance
  const encendidos = Math.round(10 + Math.max(-10, Math.min(10, balance)))
  return Array.from({ length: 20 }, (_, i) => i < encendidos)
})

const balanceTexto = computed(() => {
  const balance = props.material.balance
  if (balance === 0) return t('partida.igualado')
  return t('partida.ventaja', {
    color: balance > 0 ? t('partida.blancas') : t('partida.negras'),
    n: String(Math.abs(balance)),
  })
})
</script>

<template>
  <div class="card">
    <div class="lab mono">{{ t('partida.material') }}</div>

    <div class="caps" aria-label="Capturas de blancas">
      <template v-if="material.capturadasPorBlancas.length">
        <span
          v-for="(tipo, indice) in material.capturadasPorBlancas"
          :key="`w-${indice}`"
          class="cap"
          v-html="svgPieza(tipo, 'b', conjunto)"
        />
      </template>
      <span v-else class="mono caps__vacio">{{ t('partida.capturasBlancas') }}</span>
    </div>

    <div class="caps" aria-label="Capturas de negras">
      <template v-if="material.capturadasPorNegras.length">
        <span
          v-for="(tipo, indice) in material.capturadasPorNegras"
          :key="`b-${indice}`"
          class="cap"
          v-html="svgPieza(tipo, 'w', conjunto)"
        />
      </template>
      <span v-else class="mono caps__vacio">{{ t('partida.capturasNegras') }}</span>
    </div>

    <div class="mbar" role="img" :aria-label="balanceTexto">
      <i v-for="(encendido, indice) in segmentos" :key="indice" :class="{ on: encendido }" />
    </div>
    <div class="mono caps__balance">{{ balanceTexto }}</div>
  </div>
</template>
