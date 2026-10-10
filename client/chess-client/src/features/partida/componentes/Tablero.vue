<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from '@/shared/i18n'
import type { ColorPieza } from '../fen'
import type { PiezaTablero, UltimoMovimiento } from '../tablero'
import type { DestinoLegal } from '../store'
import { svgPieza } from '../piezas'
import type { ConjuntoPiezas } from '../piezas'

const props = defineProps<{
  piezas: PiezaTablero[]
  orientacion: ColorPieza
  seleccion: string | null
  destinos: DestinoLegal[]
  ultimo: UltimoMovimiento | null
  reyEnJaque: string | null
  conjunto: ConjuntoPiezas
  marcaFlash: number
}>()

const emit = defineEmits<{ seleccionar: [casilla: string] }>()

const { t } = useI18n()

const COLUMNAS = 'abcdefgh'

interface CasillaVista {
  casilla: string
  oscura: boolean
  seleccionada: boolean
  destino: DestinoLegal | null
  ultima: boolean
  esDestinoUltimo: boolean
  jaque: boolean
  etiquetaRango: string | null
  etiquetaColumna: string | null
}

const casillas = computed<CasillaVista[]>(() => {
  const destinos = new Map(props.destinos.map((d) => [d.casilla, d]))
  const lista: CasillaVista[] = []
  for (let fila = 0; fila < 8; fila++) {
    for (let columna = 0; columna < 8; columna++) {
      const fileIdx = props.orientacion === 'w' ? columna : 7 - columna
      const rankIdx = props.orientacion === 'w' ? 7 - fila : fila
      const casilla = `${COLUMNAS[fileIdx]}${rankIdx + 1}`
      lista.push({
        casilla,
        oscura: (fileIdx + rankIdx) % 2 === 0,
        seleccionada: props.seleccion === casilla,
        destino: destinos.get(casilla) ?? null,
        ultima:
          props.ultimo?.origen === casilla || props.ultimo?.destino === casilla,
        esDestinoUltimo: props.ultimo?.destino === casilla,
        jaque: props.reyEnJaque === casilla,
        etiquetaRango: columna === 0 ? String(rankIdx + 1) : null,
        etiquetaColumna: fila === 7 ? COLUMNAS[fileIdx] : null,
      })
    }
  }
  return lista
})

const piezasVistas = computed(() =>
  props.piezas.map((pieza) => {
    const fileIdx = COLUMNAS.indexOf(pieza.casilla[0])
    const rankIdx = Number(pieza.casilla[1]) - 1
    const columna = props.orientacion === 'w' ? fileIdx : 7 - fileIdx
    const fila = props.orientacion === 'w' ? 7 - rankIdx : rankIdx
    return {
      id: pieza.id,
      transform: `translate(${columna * 100}%, ${fila * 100}%)`,
      svg: svgPieza(pieza.tipo, pieza.color, props.conjunto),
    }
  }),
)

function elegir(casilla: string): void {
  emit('seleccionar', casilla)
}
</script>

<template>
  <div class="board" role="grid" :aria-label="t('partida.tablero')">
    <div class="sqs">
      <div
        v-for="casilla in casillas"
        :key="casilla.casilla + (casilla.esDestinoUltimo ? `:${marcaFlash}` : '')"
        class="s"
        :class="{
          d: casilla.oscura,
          sel: casilla.seleccionada,
          mv: casilla.destino && !casilla.destino.captura,
          cp: casilla.destino && casilla.destino.captura,
          last: casilla.ultima,
          chk: casilla.jaque,
          flash: casilla.esDestinoUltimo,
        }"
        role="gridcell"
        :aria-label="casilla.casilla"
        @click="elegir(casilla.casilla)"
      >
        <span v-if="casilla.etiquetaRango" class="co r">{{ casilla.etiquetaRango }}</span>
        <span v-if="casilla.etiquetaColumna" class="co f">{{ casilla.etiquetaColumna }}</span>
      </div>
    </div>

    <div class="pieces">
      <div
        v-for="pieza in piezasVistas"
        :key="pieza.id"
        class="pc-el"
        :style="{ transform: pieza.transform }"
        v-html="pieza.svg"
      />
    </div>

    <slot />
  </div>
</template>
