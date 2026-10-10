import { describe, expect, it } from 'vitest'
import { parsearUci, reconciliarPiezas } from './tablero'
import { parsearFen } from './fen'

const INICIAL = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('parsearUci', () => {
  it('interpreta origen y destino', () => {
    expect(parsearUci('e2e4')).toEqual({ origen: 'e2', destino: 'e4', promocion: undefined })
  })

  it('detecta la promoción de cinco caracteres', () => {
    expect(parsearUci('e7e8q')).toEqual({ origen: 'e7', destino: 'e8', promocion: 'q' })
  })

  it('rechaza cadenas que no son UCI', () => {
    expect(parsearUci('e2')).toBeNull()
    expect(parsearUci('z9z9')).toBeNull()
    expect(parsearUci('')).toBeNull()
  })
})

describe('reconciliarPiezas', () => {
  it('asigna ids únicos a las piezas de una posición inicial', () => {
    const piezas = reconciliarPiezas([], INICIAL, null)
    expect(piezas).toHaveLength(32)
    expect(new Set(piezas.map((p) => p.id)).size).toBe(32)
  })

  it('conserva el id de la pieza que se mueve', () => {
    const inicial = reconciliarPiezas([], INICIAL, null)
    const peonE2 = inicial.find((p) => p.casilla === 'e2')
    expect(peonE2).toBeDefined()

    const trasE4 = 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1'
    const movidas = reconciliarPiezas(inicial, trasE4, parsearUci('e2e4')!)

    expect(movidas.find((p) => p.casilla === 'e2')).toBeUndefined()
    const peonE4 = movidas.find((p) => p.casilla === 'e4')
    expect(peonE4?.id).toBe(peonE2?.id)
    expect(movidas).toHaveLength(32)
  })

  it('descarta la pieza capturada', () => {
    const antes = 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2'
    const despues = 'rnbqkbnr/pppp1ppp/8/4P3/8/8/PPPP1PPP/RNBQKBNR b KQkq - 0 2'

    const piezasAntes = reconciliarPiezas([], antes, null)
    expect(piezasAntes).toHaveLength(32)

    const piezasDespues = reconciliarPiezas(piezasAntes, despues, parsearUci('e4e5')!)
    expect(piezasDespues).toHaveLength(31)
    expect(piezasDespues.find((p) => p.casilla === 'e4')).toBeUndefined()
    expect(piezasDespues.find((p) => p.casilla === 'e5')?.tipo).toBe('p')
  })

  it('conserva los ids del rey y la torre en un enroque', () => {
    const antes = 'r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1'
    const despues = 'r3k2r/8/8/8/8/8/8/R4RK1 b kq - 1 1'

    const piezasAntes = reconciliarPiezas([], antes, null)
    const reyE1 = piezasAntes.find((p) => p.casilla === 'e1')
    const torreH1 = piezasAntes.find((p) => p.casilla === 'h1')

    const piezasDespues = reconciliarPiezas(piezasAntes, despues, parsearUci('e1g1')!)

    expect(piezasDespues.find((p) => p.casilla === 'g1')?.id).toBe(reyE1?.id)
    expect(piezasDespues.find((p) => p.casilla === 'f1')?.id).toBe(torreH1?.id)
    expect(piezasDespues.find((p) => p.casilla === 'a1')?.tipo).toBe('r')
  })

  it('refleja la promoción conservando el id del peón', () => {
    const antes = '4k3/P7/8/8/8/8/8/4K3 w - - 0 1'
    const despues = 'Q3k3/8/8/8/8/8/8/4K3 b - - 0 1'

    const piezasAntes = reconciliarPiezas([], antes, null)
    const peonA7 = piezasAntes.find((p) => p.casilla === 'a7')

    const piezasDespues = reconciliarPiezas(
      piezasAntes,
      despues,
      parsearUci('a7a8q')!,
    )

    const damaA8 = piezasDespues.find((p) => p.casilla === 'a8')
    expect(damaA8?.id).toBe(peonA7?.id)
    expect(damaA8?.tipo).toBe('q')
  })

  it('reconcilia sin cambios con un FEN idéntico', () => {
    const piezas = reconciliarPiezas([], INICIAL, null)
    const otraVez = reconciliarPiezas(piezas, INICIAL, null)
    expect(otraVez.map((p) => p.id).sort()).toEqual(piezas.map((p) => p.id).sort())
  })

  it('produce las mismas casillas que el FEN', () => {
    const fen = 'r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4'
    const piezas = reconciliarPiezas([], fen, null)
    const casillas = new Set(piezas.map((p) => p.casilla))
    for (const objetivo of parsearFen(fen).piezas) {
      expect(casillas.has(objetivo.casilla)).toBe(true)
    }
  })
})
