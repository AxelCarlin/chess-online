import { describe, expect, it } from 'vitest'
import { parsearFen } from './fen'

const INICIAL = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('parsearFen', () => {
  it('extrae las 32 piezas de la posición inicial', () => {
    const posicion = parsearFen(INICIAL)
    expect(posicion.piezas).toHaveLength(32)
    expect(posicion.turno).toBe('w')
    expect(posicion.enroques).toBe('KQkq')
  })

  it('coloca cada pieza en su casilla con tipo y color', () => {
    const posicion = parsearFen(INICIAL)
    const porCasilla = new Map(posicion.piezas.map((p) => [p.casilla, p]))

    expect(porCasilla.get('a1')).toMatchObject({ tipo: 'r', color: 'w' })
    expect(porCasilla.get('e1')).toMatchObject({ tipo: 'k', color: 'w' })
    expect(porCasilla.get('d1')).toMatchObject({ tipo: 'q', color: 'w' })
    expect(porCasilla.get('e8')).toMatchObject({ tipo: 'k', color: 'b' })
    expect(porCasilla.get('d8')).toMatchObject({ tipo: 'q', color: 'b' })
    expect(porCasilla.get('e2')).toMatchObject({ tipo: 'p', color: 'w' })
    expect(porCasilla.get('e7')).toMatchObject({ tipo: 'p', color: 'b' })
  })

  it('lee el medio movimiento al paso y los contadores', () => {
    const posicion = parsearFen('8/8/8/8/4P3/8/8/8 b - e3 0 5')
    expect(posicion.turno).toBe('b')
    expect(posicion.alPaso).toBe('e3')
    expect(posicion.numeroJugada).toBe(5)
  })

  it('tolera un FEN incompleto sin romper el render', () => {
    const posicion = parsearFen('8/8')
    expect(posicion.piezas).toHaveLength(0)
    expect(posicion.turno).toBe('w')
    expect(posicion.numeroJugada).toBe(1)
  })
})
