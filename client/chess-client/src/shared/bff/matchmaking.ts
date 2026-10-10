import { apiFetch, ErrorBff } from './http'

/**
 * Transporte del emparejamiento. Refleja el contrato de `/api/matchmaking`:
 * catálogos, solicitar, cancelar y consultar estado. No contiene reglas de
 * cruce: el servidor decide compatibilidad, color y creación de la partida.
 */

export type EstadoSolicitud = 'Pendiente' | 'Emparejada' | 'Cancelada'

/**
 * Color con que juega el usuario. El BFF serializa el enum `Color` de dominio
 * tal cual (`White`/`Black`), no traducido.
 */
export type ColorPieza = 'White' | 'Black'

export interface OpcionCatalogo {
  id: number
  descripcion: string
}

export interface ConfiguracionOpcion {
  id: number
  tiempoInicial: number
  incremento: number
  idModalidadTiempo: number
  modalidadTiempo: string
}

export interface CatalogosMatchmaking {
  tiposPartida: OpcionCatalogo[]
  modalidadesPartida: OpcionCatalogo[]
  configuraciones: ConfiguracionOpcion[]
}

export interface SolicitudEstado {
  idSolicitud: number
  estado: EstadoSolicitud
  fechaSolicitud: string
  fechaAtencion: string | null
  idPartida: number | null
}

export interface EmparejamientoEncontrado {
  idPartida: number
  idOponente: number
  color: ColorPieza
}

export interface RespuestaSolicitud {
  solicitud: SolicitudEstado
  emparejamiento: EmparejamientoEncontrado | null
}

export interface ParametrosSolicitud {
  idTipoPartida: number
  idModalidadPartida: number
  idConfiguracionPartida: number
}

export function obtenerCatalogos(signal?: AbortSignal): Promise<CatalogosMatchmaking> {
  return apiFetch<CatalogosMatchmaking>('/api/matchmaking/catalogos', { signal })
}

export function solicitarEmparejamiento(
  parametros: ParametrosSolicitud,
): Promise<RespuestaSolicitud> {
  return apiFetch<RespuestaSolicitud>('/api/matchmaking/request', {
    method: 'POST',
    body: parametros,
  })
}

export function cancelarSolicitud(idSolicitud: number): Promise<void> {
  return apiFetch<void>('/api/matchmaking/cancel', {
    method: 'POST',
    body: { idSolicitud },
  })
}

/**
 * Estado actual del usuario autenticado. El BFF responde `404` cuando el
 * usuario no tiene ninguna solicitud registrada; aquí eso se traduce a `null`
 * para no tratarlo como error.
 */
export async function consultarMiSolicitud(signal?: AbortSignal): Promise<SolicitudEstado | null> {
  try {
    const respuesta = await apiFetch<{ solicitud: SolicitudEstado }>(
      '/api/matchmaking/status',
      { signal },
    )
    return respuesta.solicitud
  } catch (error) {
    if (error instanceof ErrorBff && error.estado === 404) return null
    throw error
  }
}
