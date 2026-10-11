import { describe, expect, it } from 'vitest'
import { agruparPorModalidad, claveRitmo, formatearRitmo } from './ritmos'
import type { ConfiguracionOpcion } from '@/shared/bff/matchmaking'

function config(parcial: Partial<ConfiguracionOpcion>): ConfiguracionOpcion {
  return {
    id: 1,
    tiempoInicial: 600,
    incremento: 0,
    idModalidadTiempo: 1,
    modalidadTiempo: 'Bullet',
    ...parcial,
  }
}

/** Los 5 controles reales en ConfiguracionPartida (DB corregida 2026-10-10) */
const CONFIG_REALES: ConfiguracionOpcion[] = [
  { id: 6829, tiempoInicial: 60,  incremento: 0, idModalidadTiempo: 1, modalidadTiempo: 'Bullet' },
  { id: 6830, tiempoInicial: 180, incremento: 0, idModalidadTiempo: 2, modalidadTiempo: 'Blitz'  },
  { id: 6831, tiempoInicial: 180, incremento: 2, idModalidadTiempo: 2, modalidadTiempo: 'Blitz'  },
  { id: 6832, tiempoInicial: 300, incremento: 3, idModalidadTiempo: 2, modalidadTiempo: 'Blitz'  },
  { id: 248,  tiempoInicial: 600, incremento: 0, idModalidadTiempo: 3, modalidadTiempo: 'Rápida' },
]

describe('ritmos', () => {
  it('formatea segundos en minutos+incremento', () => {
    expect(formatearRitmo(config({ tiempoInicial: 600, incremento: 0 }))).toBe('10+0')
    expect(formatearRitmo(config({ tiempoInicial: 180, incremento: 2 }))).toBe('3+2')
    expect(formatearRitmo(config({ tiempoInicial: 90,  incremento: 1 }))).toBe('1.5+1')
  })

  it('formatea correctamente los 5 controles reales de la BD', () => {
    expect(formatearRitmo(CONFIG_REALES[0]!)).toBe('1+0')   // Bullet 1+0
    expect(formatearRitmo(CONFIG_REALES[1]!)).toBe('3+0')   // Blitz  3+0
    expect(formatearRitmo(CONFIG_REALES[2]!)).toBe('3+2')   // Blitz  3+2
    expect(formatearRitmo(CONFIG_REALES[3]!)).toBe('5+3')   // Blitz  5+3
    expect(formatearRitmo(CONFIG_REALES[4]!)).toBe('10+0')  // Rápida 10+0
  })

  it('agrupa las configuraciones por modalidad conservando la inserción', () => {
    const grupos = agruparPorModalidad([
      config({ id: 1, modalidadTiempo: 'Bullet' }),
      config({ id: 2, modalidadTiempo: 'Blitz' }),
      config({ id: 3, modalidadTiempo: 'Bullet' }),
    ])

    expect(grupos.map((g) => g.modalidad)).toEqual(['Bullet', 'Blitz'])
    expect(grupos[0]?.configuraciones.map((c) => c.id)).toEqual([1, 3])
  })

  it('agrupa los 5 controles reales en 3 modalidades con conteos correctos', () => {
    const grupos = agruparPorModalidad(CONFIG_REALES)

    expect(grupos).toHaveLength(3)
    expect(grupos[0]?.modalidad).toBe('Bullet')
    expect(grupos[0]?.configuraciones).toHaveLength(1)
    expect(grupos[1]?.modalidad).toBe('Blitz')
    expect(grupos[1]?.configuraciones).toHaveLength(3)
    expect(grupos[2]?.modalidad).toBe('Rápida')
    expect(grupos[2]?.configuraciones).toHaveLength(1)
  })

  it('resuelve la clave i18n de las modalidades conocidas', () => {
    expect(claveRitmo('Rápida')).toBe('ritmo.rapida')
    expect(claveRitmo('clasica')).toBe('ritmo.clasica')
    expect(claveRitmo('Desconocida')).toBeNull()
  })

  it('resuelve claves i18n para los 5 modalidades reales de la BD', () => {
    const claves = CONFIG_REALES.map((c) => claveRitmo(c.modalidadTiempo))
    expect(claves).toEqual([
      'ritmo.bullet',
      'ritmo.blitz',
      'ritmo.blitz',
      'ritmo.blitz',
      'ritmo.rapida',
    ])
  })
})
