<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from 'vue'
import { useI18n } from '@/shared/i18n'
import type { MotivoFinalizacion, ResultadoPartida } from '@/shared/bff/partidaHub'
import type { ColorPieza } from '../fen'
import type { RelojVivo } from '../reloj'
import { formatearTiempo } from '../reloj'
import { lineasResultado, nombreColor } from '../resultado'

const props = defineProps<{
  turno: ColorPieza
  esMiTurno: boolean
  esJaque: boolean
  terminada: boolean
  resultado: ResultadoPartida | null
  motivo: MotivoFinalizacion | null
  relojVivo: RelojVivo | null
}>()

const { t } = useI18n()

const lineas = computed<string[]>(() => {
  if (props.terminada) {
    return lineasResultado(props.motivo, props.resultado, t)
  }
  const base = props.esMiTurno
    ? t('partida.tuTurno', { color: nombreColor(props.turno, t) })
    : t('partida.turno', { color: nombreColor(props.turno, t) })
  return props.esJaque ? [t('partida.jaque'), base] : [base]
})

// Matriz 5x5 de estado (patrones RING/X/PLUS de la plantilla Nothing).
const RING = [0, 1, 2, 3, 4, 9, 14, 19, 24, 23, 22, 21, 20, 15, 10, 5]
const X = [0, 6, 12, 18, 24, 4, 8, 16, 20]
const PLUS = [2, 7, 12, 17, 22, 10, 11, 13, 14]

const tick = ref(0)
let temporizador: ReturnType<typeof setInterval> | null = null
onMounted(() => {
  temporizador = setInterval(() => {
    tick.value += 1
  }, 180)
})
onUnmounted(() => {
  if (temporizador) clearInterval(temporizador)
})

const celdas = computed(() => {
  const encendidas = new Set<number>()
  let rojo = false
  const valor = tick.value

  if (props.terminada) {
    if (valor % 2) for (let i = 0; i < 25; i++) encendidas.add(i)
  } else if (props.esJaque) {
    for (const indice of X) encendidas.add(indice)
    rojo = valor % 2 === 0
  } else if (!props.esMiTurno) {
    // Esperando al rival: anillo giratorio.
    for (let k = 0; k < 4; k++) encendidas.add(RING[(valor + k) % 16])
  } else {
    PLUS.forEach((indice) => {
      if (indice !== 12 || valor % 6 < 4) encendidas.add(indice)
    })
  }

  return Array.from({ length: 25 }, (_, i) => ({
    on: encendidas.has(i),
    rojo: encendidas.has(i) && rojo,
  }))
})
</script>

<template>
  <div class="card">
    <div class="lab mono">{{ t('partida.estado') }}</div>
    <div class="status">
      <div class="matrix" aria-hidden="true">
        <i
          v-for="(celda, indice) in celdas"
          :key="indice"
          :class="{ on: celda.on, rd: celda.rojo }"
        />
      </div>
      <div class="stxt" aria-live="polite">
        <template v-for="(linea, indice) in lineas" :key="indice">
          <br v-if="indice > 0" />{{ linea }}
        </template>
      </div>
    </div>
    <div v-if="relojVivo" class="clk mono">
      <span :class="{ 'clk--activo': relojVivo.activo === 'w' }">
        [B {{ formatearTiempo(relojVivo.blanco) }}]
      </span>
      <span :class="{ 'clk--activo': relojVivo.activo === 'b' }">
        [N {{ formatearTiempo(relojVivo.negro) }}]
      </span>
    </div>
  </div>
</template>
