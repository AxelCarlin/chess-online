import { apiFetch } from './http'
import type {
  ColorPartida,
  EstadoPartidaCliente,
  MotivoFinalizacion,
  ResultadoPartida,
} from './partidaHub'

/**
 * Transporte REST de partidas ya existente en el BFF. En H3 solo se usa el
 * replay para poblar la lista de jugadas al entrar o recargar (el hub devuelve
 * el estado actual, no el historial). No contiene reglas ni recalcula nada.
 */

export interface MovimientoReplay {
  numero: number
  notacion: string
  fen: string
  fechaMovimiento: string
  idUsuario: number
  color: ColorPartida
  tipoMovimiento: string
  casillaOrigen: string
  casillaDestino: string
  promocion: string | null
}

export interface ReplayPartida {
  idPartida: number
  codigo: string
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  motivoFinalizacion: MotivoFinalizacion | null
  fechaInicio: string | null
  fechaFin: string | null
  colorDelUsuario: ColorPartida
  cantidadMovimientos: number
  fenInicial: string | null
  fenFinal: string | null
  movimientos: MovimientoReplay[]
}

export interface ItemHistorialPartida {
  idPartida: number
  codigo: string
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  fechaInicio: string | null
  fechaFin: string | null
  colorDelUsuario: ColorPartida
}

export interface HistorialPartidasPaginado {
  items: ItemHistorialPartida[]
  total: number
  page: number
  pageSize: number
  totalPaginas: number
}

export interface DetallePartida {
  idPartida: number
  codigo: string
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  motivoFinalizacion: MotivoFinalizacion | null
  fechaInicio: string | null
  fechaFin: string | null
  colorDelUsuario: ColorPartida
  cantidadMovimientos: number
  tiempoInicial: number
  incremento: number
  idModalidadTiempo: number
  fenInicial: string | null
  fenFinal: string | null
}

export function obtenerHistorial(
  page = 1,
  pageSize = 20,
  signal?: AbortSignal,
): Promise<HistorialPartidasPaginado> {
  return apiFetch<HistorialPartidasPaginado>(
    `/partidas/historial?page=${page}&pageSize=${pageSize}`,
    { signal },
  )
}

export function obtenerDetalle(
  idPartida: number,
  signal?: AbortSignal,
): Promise<DetallePartida> {
  return apiFetch<DetallePartida>(`/partidas/${idPartida}`, { signal })
}

export function obtenerReplay(
  idPartida: number,
  signal?: AbortSignal,
): Promise<ReplayPartida> {
  return apiFetch<ReplayPartida>(`/partidas/${idPartida}/replay`, { signal })
}

export function forzarCierrePartida(idPartida: number): Promise<{ cerrada: boolean; idPartida: number }> {
  return apiFetch(`/partidas/${idPartida}/force-end`, { method: 'POST' })
}
