import { parsearFen } from './fen'
import type { ColorPieza, TipoPieza } from './fen'

/**
 * Material mostrado en el panel: piezas capturadas por cada bando y balance.
 * Se deriva del FEN (presentación), nunca de reglas ni de un recuento propio de
 * la partida. Las promociones pueden hacer que un peón figure como capturado y
 * que la pieza promocionada no descuadre el balance; es una aproximación visual
 * aceptable para H3.
 */
export interface MaterialTablero {
  /** Piezas negras ausentes del tablero (las capturó el bando blanco). */
  capturadasPorBlancas: TipoPieza[]
  /** Piezas blancas ausentes del tablero (las capturó el bando negro). */
  capturadasPorNegras: TipoPieza[]
  /** > 0 ventaja blanca; < 0 ventaja negra; 0 igualdad. */
  balance: number
}

const INICIAL: Record<TipoPieza, number> = { p: 8, n: 2, b: 2, r: 2, q: 1, k: 1 }
const VALOR: Record<TipoPieza, number> = { p: 1, n: 3, b: 3, r: 5, q: 9, k: 0 }
const ORDEN: readonly TipoPieza[] = ['q', 'r', 'b', 'n', 'p']

function conteoVacio(): Record<TipoPieza, number> {
  return { p: 0, n: 0, b: 0, r: 0, q: 0, k: 0 }
}

export function calcularMaterial(fen: string): MaterialTablero {
  const conteo: Record<ColorPieza, Record<TipoPieza, number>> = {
    w: conteoVacio(),
    b: conteoVacio(),
  }
  for (const pieza of parsearFen(fen).piezas) {
    conteo[pieza.color][pieza.tipo] += 1
  }

  function ausentes(color: ColorPieza): TipoPieza[] {
    const lista: TipoPieza[] = []
    for (const tipo of ORDEN) {
      const faltan = Math.max(0, INICIAL[tipo] - conteo[color][tipo])
      for (let i = 0; i < faltan; i++) lista.push(tipo)
    }
    return lista
  }

  const suma = (piezas: TipoPieza[]): number =>
    piezas.reduce((total, tipo) => total + VALOR[tipo], 0)

  const capturadasPorBlancas = ausentes('b')
  const capturadasPorNegras = ausentes('w')
  return {
    capturadasPorBlancas,
    capturadasPorNegras,
    balance: suma(capturadasPorBlancas) - suma(capturadasPorNegras),
  }
}
