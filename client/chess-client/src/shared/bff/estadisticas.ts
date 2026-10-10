import { apiFetch } from './http'

export interface LogroUsuario {
  id: number
  tipo: string
  descripcion: string | null
  meta: number
  progreso: number
  desbloqueado: boolean
  fechaDesbloqueo: string | null
}

export interface EstadisticasUsuario {
  idUsuario: number
  totalPartidas: number
  partidasGanadas: number
  partidasEmpatadas: number
  partidasPerdidas: number
  puntuacionTotal: number
  ultimaPartida: string | null
  mejorRachaActual: number
  mejorRachaHistorial: number
  logros: LogroUsuario[]
}

export interface ClasificacionUsuario {
  idUsuario: number
  puntuacion: number
  fechaCreacion: string
  fechaModificacion: string | null
  estatus: number
}

export interface ItemRanking {
  posicion: number
  idUsuario: number
  puntuacion: number
  nombreUsuario: string
}

export interface RankingPaginado {
  items: ItemRanking[]
  total: number
  page: number
  pageSize: number
  totalPaginas: number
}

export function obtenerMisEstadisticas(signal?: AbortSignal): Promise<EstadisticasUsuario> {
  return apiFetch<EstadisticasUsuario>('/estadisticas/mias', { signal })
}

export function obtenerMiClasificacion(signal?: AbortSignal): Promise<ClasificacionUsuario> {
  return apiFetch<ClasificacionUsuario>('/clasificacion/mia', { signal })
}

export function obtenerRanking(
  tipo = 'elo',
  page = 1,
  pageSize = 20,
  signal?: AbortSignal,
): Promise<RankingPaginado> {
  return apiFetch<RankingPaginado>(
    `/estadisticas/ranking/${encodeURIComponent(tipo)}?page=${page}&pageSize=${pageSize}`,
    { signal },
  )
}

export function obtenerMisLogros(signal?: AbortSignal): Promise<LogroUsuario[]> {
  return apiFetch<LogroUsuario[]>('/logros', { signal })
}
