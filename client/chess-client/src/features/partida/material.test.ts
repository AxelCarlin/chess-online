import { describe, expect, it } from 'vitest'
import { calcularMaterial } from './material'

const INICIAL = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('calcularMaterial', () => {
  it('no reporta capturas en la posición inicial', () => {
    const material = calcularMaterial(INICIAL)
    expect(material.capturadasPorBlancas).toHaveLength(0)
    expect(material.capturadasPorNegras).toHaveLength(0)
    expect(material.balance).toBe(0)
  })

  it('registra un peón negro capturado por blancas', () => {
    // Falta el peón a7 negro.
    const fen = 'rnbqkbnr/1ppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
    const material = calcularMaterial(fen)
    expect(material.capturadasPorBlancas).toEqual(['p'])
    expect(material.balance).toBe(1)
  })

  it('registra una dama blanca capturada por negras', () => {
    // Falta la dama d1 blanca.
    const fen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNB1KBNR w KQkq - 0 1'
    const material = calcularMaterial(fen)
    expect(material.capturadasPorNegras).toEqual(['q'])
    expect(material.balance).toBe(-9)
  })

  it('compensa capturas de ambos bandos', () => {
    // Negras sin dama (d8) ni torre (h8); blancas sin alfil (c1).
    const fen = 'rnb1kbn1/pppppppp/8/8/8/8/PPPPPPPP/RN1QKBNR w KQkq - 0 1'
    const material = calcularMaterial(fen)
    expect(material.capturadasPorBlancas).toEqual(['q', 'r'])
    expect(material.capturadasPorNegras).toEqual(['b'])
    expect(material.balance).toBe(9 + 5 - 3)
  })
})
