import type { ConfiguracionOpcion } from '@/shared/bff/matchmaking'
import type { ClaveI18n } from '@/shared/i18n'

export interface GrupoRitmo {
  modalidad: string
  configuraciones: ConfiguracionOpcion[]
}

/** Agrupa las configuraciones por modalidad de tiempo (para el `<optgroup>`). */
export function agruparPorModalidad(configuraciones: ConfiguracionOpcion[]): GrupoRitmo[] {
  const mapa = new Map<string, ConfiguracionOpcion[]>()
  for (const configuracion of configuraciones) {
    const lista = mapa.get(configuracion.modalidadTiempo) ?? []
    lista.push(configuracion)
    mapa.set(configuracion.modalidadTiempo, lista)
  }
  return [...mapa.entries()].map(([modalidad, opciones]) => ({
    modalidad,
    configuraciones: opciones,
  }))
}

/** "600+0" → "10+0"; tiempos que no son minutos enteros llevan un decimal. */
export function formatearRitmo(configuracion: ConfiguracionOpcion): string {
  const minutos =
    configuracion.tiempoInicial % 60 === 0
      ? configuracion.tiempoInicial / 60
      : Number((configuracion.tiempoInicial / 60).toFixed(1))
  return `${minutos}+${configuracion.incremento}`
}

/**
 * Clave i18n para las modalidades de tiempo conocidas, de modo que ese dato del
 * catálogo (que llega en español desde el BFF) también responda a [ES/EN]. Si
 * la modalidad no es conocida se devuelve `null` y se usa la descripción tal cual.
 */
export function claveRitmo(descripcion: string): ClaveI18n | null {
  switch (descripcion.trim().toLowerCase()) {
    case 'bullet':
      return 'ritmo.bullet'
    case 'blitz':
      return 'ritmo.blitz'
    case 'rápida':
    case 'rapida':
      return 'ritmo.rapida'
    case 'clásica':
    case 'clasica':
      return 'ritmo.clasica'
    default:
      return null
  }
}
