import type { MovimientoReplay, ReplayPartida } from '@/shared/bff/partida'
import type { UltimoMovimiento } from '@/features/partida/tablero'
import type { TipoPieza } from '@/features/partida/fen'

export const FEN_INICIAL = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

export interface PasoReplay {
  indice: number
  fen: string
  ultimo: UltimoMovimiento | null
  movimiento: MovimientoReplay | null
}

export interface SecuenciaReplay {
  pasos: PasoReplay[]
  total: number
}

/**
 * Convierte un replay del BFF en una secuencia navegable de pasos.
 * El índice 0 es siempre la posición inicial sin jugadas previas.
 * Los pasos 1..N corresponden a cada movimiento registrado.
 */
export function construirSecuenciaReplay(replay: ReplayPartida): SecuenciaReplay {
  const fenInicial = replay.fenInicial?.trim() || FEN_INICIAL
  const pasos: PasoReplay[] = [
    {
      indice: 0,
      fen: fenInicial,
      ultimo: null,
      movimiento: null,
    },
  ]

  for (let i = 0; i < replay.movimientos.length; i++) {
    const mov = replay.movimientos[i]
    pasos.push({
      indice: i + 1,
      fen: mov.fen,
      ultimo: {
        origen: mov.casillaOrigen,
        destino: mov.casillaDestino,
        promocion: mov.promocion ? (mov.promocion.toLowerCase() as TipoPieza) : undefined,
      },
      movimiento: mov,
    })
  }

  return {
    pasos,
    total: pasos.length,
  }
}

export function indiceSiguiente(actual: number, total: number): number {
  return actual < total - 1 ? actual + 1 : actual
}

export function indiceAnterior(actual: number): number {
  return actual > 0 ? actual - 1 : 0
}
