<script setup lang="ts">
import { useI18n } from '@/shared/i18n'
import type { ColorPieza, TipoPieza } from '../fen'
import { svgPieza } from '../piezas'
import type { ConjuntoPiezas } from '../piezas'

const props = defineProps<{ color: ColorPieza; conjunto: ConjuntoPiezas }>()

const emit = defineEmits<{
  elegir: [tipo: Extract<TipoPieza, 'q' | 'r' | 'b' | 'n'>]
  cancelar: []
}>()

const { t } = useI18n()
const opciones = ['q', 'r', 'b', 'n'] as const
</script>

<template>
  <div class="over on" @click.self="emit('cancelar')">
    <div class="promo">
      <p class="mono promo__titulo">{{ t('partida.promocion') }}</p>
      <div class="prr">
        <button
          v-for="tipo in opciones"
          :key="tipo"
          class="pb"
          type="button"
          @click="emit('elegir', tipo)"
          v-html="svgPieza(tipo, props.color, props.conjunto)"
        />
      </div>
    </div>
  </div>
</template>
