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

describe('ritmos', () => {
  it('formatea segundos en minutos+incremento', () => {
    expect(formatearRitmo(config({ tiempoInicial: 600, incremento: 0 }))).toBe('10+0')
    expect(formatearRitmo(config({ tiempoInicial: 180, incremento: 2 }))).toBe('3+2')
    expect(formatearRitmo(config({ tiempoInicial: 90, incremento: 1 }))).toBe('1.5+1')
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

  it('resuelve la clave i18n de las modalidades conocidas', () => {
    expect(claveRitmo('Rápida')).toBe('ritmo.rapida')
    expect(claveRitmo('clasica')).toBe('ritmo.clasica')
    expect(claveRitmo('Desconocida')).toBeNull()
  })
})
