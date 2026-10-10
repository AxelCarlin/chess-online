import { API_BASE } from './config'

/**
 * Clave del JWT en localStorage. El BFF emite el token en el cuerpo del login
 * y espera `Authorization: Bearer <token>`. En H1 la sesión pasa a un store
 * de Pinia, que reutiliza esta misma clave.
 */
export const CLAVE_TOKEN = 'chess.token'

/** Error de la capa BFF: conserva el estado HTTP y el mensaje del servidor. */
export class ErrorBff extends Error {
  estado: number

  constructor(estado: number, mensaje: string) {
    super(mensaje)
    this.name = 'ErrorBff'
    this.estado = estado
  }
}

export interface OpcionesPeticion {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  headers?: Record<string, string>
  signal?: AbortSignal
}

/** El BFF devuelve los errores 4xx/5xx como `{ error: "..." }`. */
interface CuerpoError {
  error?: string
}

async function leerMensajeError(respuesta: Response): Promise<string> {
  try {
    const cuerpo = (await respuesta.json()) as CuerpoError
    if (typeof cuerpo.error === 'string' && cuerpo.error.length > 0) return cuerpo.error
  } catch {
    // Sin cuerpo JSON: cae al statusText.
  }
  return respuesta.statusText || `Error ${respuesta.status}`
}

/**
 * Petición JSON autenticada al BFF. No conoce reglas de negocio: transporta,
 * adjunta el token y traduce errores. Un 401 dispara `chess:sesion-revocada`
 * para que la capa de sesión cierre sesión (H1) sin acoplar el transporte.
 */
export async function apiFetch<T>(
  ruta: string,
  opciones: OpcionesPeticion = {},
): Promise<T> {
  const cabeceras: Record<string, string> = {
    Accept: 'application/json',
    ...opciones.headers,
  }
  if (opciones.body !== undefined) cabeceras['Content-Type'] = 'application/json'

  const token = localStorage.getItem(CLAVE_TOKEN)
  if (token) cabeceras['Authorization'] = `Bearer ${token}`

  const respuesta = await fetch(`${API_BASE}${ruta}`, {
    method: opciones.method ?? 'GET',
    headers: cabeceras,
    body: opciones.body === undefined ? undefined : JSON.stringify(opciones.body),
    signal: opciones.signal,
  })

  // Solo es "sesión revocada" si se envió un token: un 401 del login sin token
  // significa "credenciales incorrectas", no que la sesión dejara de valer.
  if (respuesta.status === 401 && token) {
    window.dispatchEvent(
      new CustomEvent('chess:sesion-revocada', { detail: { motivo: 'no-autorizado' } }),
    )
  }

  if (!respuesta.ok) {
    throw new ErrorBff(respuesta.status, await leerMensajeError(respuesta))
  }

  if (respuesta.status === 204) return undefined as T

  const tipo = respuesta.headers.get('content-type') ?? ''
  if (!tipo.includes('application/json')) return undefined as T

  return (await respuesta.json()) as T
}
