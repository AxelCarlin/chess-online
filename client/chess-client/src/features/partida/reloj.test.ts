import { describe, expect, it } from 'vitest'
import { calcularReloj, formatearTiempo } from './reloj'
import type { EstadoRelojServidor } from '@/shared/bff/partidaHub'

function reloj(parcial: Partial<EstadoRelojServidor>): EstadoRelojServidor {
  return {
    tiempoBlancoRestante: 100,
    tiempoNegroRestante: 200,
    colorActivo: 'White',
    fechaServidor: '2026-01-01T00:00:00.000Z',
    ...parcial,
  }
}

const ANCLA = Date.parse('2026-01-01T00:00:00.000Z')

describe('formatearTiempo', () => {
  it('formatea minutos y segundos con dos dígitos', () => {
    expect(formatearTiempo(0)).toBe('00:00')
    expect(formatearTiempo(59)).toBe('00:59')
    expect(formatearTiempo(65)).toBe('01:05')
    expect(formatearTiempo(600)).toBe('10:00')
  })

  it('añade las horas cuando supera la hora', () => {
    expect(formatearTiempo(3661)).toBe('1:01:01')
  })

  it('nunca muestra tiempos negativos', () => {
    expect(formatearTiempo(-5)).toBe('00:00')
  })
})

describe('calcularReloj', () => {
  it('descuenta el tiempo transcurrido al bando activo', () => {
    const vivo = calcularReloj(reloj({ colorActivo: 'White' }), ANCLA + 5000)
    expect(vivo.blanco).toBe(95)
    expect(vivo.negro).toBe(200)
    expect(vivo.activo).toBe('w')
  })

  it('descuenta al bando negro cuando es su turno', () => {
    const vivo = calcularReloj(reloj({ colorActivo: 'Black' }), ANCLA + 5000)
    expect(vivo.blanco).toBe(100)
    expect(vivo.negro).toBe(195)
    expect(vivo.activo).toBe('b')
  })

  it('no descuenta a nadie si no hay color activo', () => {
    const vivo = calcularReloj(reloj({ colorActivo: null }), ANCLA + 5000)
    expect(vivo.blanco).toBe(100)
    expect(vivo.negro).toBe(200)
    expect(vivo.activo).toBeNull()
  })

  it('no baja de cero aunque el ancla quede en el futuro', () => {
    const vivo = calcularReloj(reloj({ colorActivo: 'White' }), ANCLA - 5000)
    expect(vivo.blanco).toBe(100)
  })
})
