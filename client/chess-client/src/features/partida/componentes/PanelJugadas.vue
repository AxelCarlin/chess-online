<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { useI18n } from '@/shared/i18n'
import type { JugadaListada } from '../store'

const props = defineProps<{ jugadas: JugadaListada[] }>()

const { t } = useI18n()
const contenedor = ref<HTMLElement | null>(null)

interface FilaJugada {
  numero: number
  blanca: string
  negra: string
}

const filas = computed<FilaJugada[]>(() => {
  const lista = props.jugadas
  const resultado: FilaJugada[] = []
  for (let i = 0; i < lista.length; i += 2) {
    resultado.push({
      numero: Math.floor(i / 2) + 1,
      blanca: lista[i]?.notacion ?? '',
      negra: lista[i + 1]?.notacion ?? '',
    })
  }
  return resultado
})

const ultima = computed(() => props.jugadas.length - 1)

watch(
  () => props.jugadas.length,
  async () => {
    await nextTick()
    if (contenedor.value) contenedor.value.scrollTop = contenedor.value.scrollHeight
  },
)
</script>

<template>
  <div class="card">
    <div class="lab mono">{{ t('partida.jugadas') }}</div>
    <div ref="contenedor" class="moves">
      <template v-if="filas.length">
        <template v-for="fila in filas" :key="fila.numero">
          <b>{{ fila.numero }}.</b>
          <span :class="{ cur: (fila.numero - 1) * 2 === ultima }">{{ fila.blanca }}</span>
          <span :class="{ cur: (fila.numero - 1) * 2 + 1 === ultima }">{{ fila.negra }}</span>
        </template>
      </template>
      <span v-else class="mono moves__vacio">{{ t('partida.sinJugadas') }}</span>
    </div>
  </div>
</template>
