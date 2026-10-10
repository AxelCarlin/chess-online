import { describe, expect, it } from 'vitest'
import {
  construirSecuenciaReplay,
  FEN_INICIAL,
  indiceAnterior,
  indiceSiguiente,
} from './replay'
import type { ReplayPartida } from '@/shared/bff/partida'

describe('construirSecuenciaReplay', () => {
  it('genera secuencia con solo posición inicial cuando no hay jugadas', () => {
    const replay: ReplayPartida = {
      idPartida: 1,
      codigo: 'PARTIDA-1',
      estado: 'Finalizada',
      resultado: 'Tablas',
      motivoFinalizacion: 'Tablas',
      fechaInicio: '2026-10-10T00:00:00Z',
      fechaFin: '2026-10-10T00:05:00Z',
      colorDelUsuario: 'White',
      cantidadMovimientos: 0,
      fenInicial: null,
      fenFinal: null,
      movimientos: [],
    }

    const secuencia = construirSecuenciaReplay(replay)
    expect(secuencia.total).toBe(1)
    expect(secuencia.pasos).toHaveLength(1)
    expect(secuencia.pasos[0].indice).toBe(0)
    expect(secuencia.pasos[0].fen).toBe(FEN_INICIAL)
    expect(secuencia.pasos[0].ultimo).toBeNull()
  })

  it('genera pasos ordenados para cada movimiento con origen y destino', () => {
    const fen1 = 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1'
    const fen2 = 'rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR w KQkq e6 0 2'
    const replay: ReplayPartida = {
      idPartida: 2,
      codigo: 'PARTIDA-2',
      estado: 'Finalizada',
      resultado: 'VictoriaBlancas',
      motivoFinalizacion: 'JaqueMate',
      fechaInicio: '2026-10-10T00:00:00Z',
      fechaFin: '2026-10-10T00:10:00Z',
      colorDelUsuario: 'White',
      cantidadMovimientos: 2,
      fenInicial: FEN_INICIAL,
      fenFinal: fen2,
      movimientos: [
        {
          numero: 1,
          notacion: 'e4',
          fen: fen1,
          fechaMovimiento: '2026-10-10T00:01:00Z',
          idUsuario: 10,
          color: 'White',
          tipoMovimiento: 'Normal',
          casillaOrigen: 'e2',
          casillaDestino: 'e4',
          promocion: null,
        },
        {
          numero: 2,
          notacion: 'e5',
          fen: fen2,
          fechaMovimiento: '2026-10-10T00:02:00Z',
          idUsuario: 20,
          color: 'Black',
          tipoMovimiento: 'Normal',
          casillaOrigen: 'e7',
          casillaDestino: 'e5',
          promocion: null,
        },
      ],
    }

    const secuencia = construirSecuenciaReplay(replay)
    expect(secuencia.total).toBe(3)
    expect(secuencia.pasos[1].fen).toBe(fen1)
    expect(secuencia.pasos[1].ultimo).toEqual({ origen: 'e2', destino: 'e4', promocion: undefined })
    expect(secuencia.pasos[2].fen).toBe(fen2)
    expect(secuencia.pasos[2].ultimo).toEqual({ origen: 'e7', destino: 'e5', promocion: undefined })
  })

  it('soporta navegación de límites (anterior/siguiente)', () => {
    expect(indiceAnterior(0)).toBe(0)
    expect(indiceAnterior(2)).toBe(1)
    expect(indiceSiguiente(0, 3)).toBe(1)
    expect(indiceSiguiente(2, 3)).toBe(2)
  })

  it('respeta fenInicial personalizado y mapea promociones', () => {
    const fenPersonalizado = '4k3/P7/8/8/8/8/8/4K3 w - - 0 1'
    const fenFinal = '4k3/8/8/8/8/8/8/4K2Q b - - 0 1'
    const replay: ReplayPartida = {
      idPartida: 3,
      codigo: 'PARTIDA-3',
      estado: 'Finalizada',
      resultado: 'VictoriaBlancas',
      motivoFinalizacion: 'JaqueMate',
      fechaInicio: null,
      fechaFin: null,
      colorDelUsuario: 'White',
      cantidadMovimientos: 1,
      fenInicial: fenPersonalizado,
      fenFinal,
      movimientos: [
        {
          numero: 1,
          notacion: 'a8=Q',
          fen: fenFinal,
          fechaMovimiento: '2026-10-10T00:01:00Z',
          idUsuario: 10,
          color: 'White',
          tipoMovimiento: 'Promocion',
          casillaOrigen: 'a7',
          casillaDestino: 'a8',
          promocion: 'Q',
        },
      ],
    }

    const secuencia = construirSecuenciaReplay(replay)
    expect(secuencia.pasos[0].fen).toBe(fenPersonalizado)
    expect(secuencia.pasos[1].ultimo).toEqual({
      origen: 'a7',
      destino: 'a8',
      promocion: 'q',
    })
  })
})
