import type { EstadoRelojServidor } from '@/shared/bff/partidaHub'
import type { ColorPieza } from './fen'

/**
 * Reloj interpolado para pintar. El servidor manda los tiempos restantes y el
 * `FechaServidor` del instante en que los calculó; el color activo descuenta el
 * tiempo transcurrido en local. Es **solo visual**: la autoridad y la decisión de
 * "se agotó el tiempo" son del servidor (evento `RelojAgotado`).
 */
export interface RelojVivo {
  blanco: number
  negro: number
  activo: ColorPieza | null
}

export function calcularReloj(
  reloj: EstadoRelojServidor,
  ahoraMs: number,
): RelojVivo {
  const ancla = Date.parse(reloj.fechaServidor)
  const transcurrido = Number.isFinite(ancla)
    ? Math.max(0, (ahoraMs - ancla) / 1000)
    : 0
  const activo: ColorPieza | null =
    reloj.colorActivo === 'White' ? 'w' : reloj.colorActivo === 'Black' ? 'b' : null

  return {
    blanco: Math.max(0, reloj.tiempoBlancoRestante - (activo === 'w' ? transcurrido : 0)),
    negro: Math.max(0, reloj.tiempoNegroRestante - (activo === 'b' ? transcurrido : 0)),
    activo,
  }
}

/** "MM:SS"; a partir de una hora, "H:MM:SS". */
export function formatearTiempo(segundos: number): string {
  const total = Math.max(0, Math.ceil(segundos))
  const horas = Math.floor(total / 3600)
  const minutos = Math.floor((total % 3600) / 60)
  const restantes = total % 60
  const dosDigitos = (n: number): string => String(n).padStart(2, '0')
  if (horas > 0) return `${horas}:${dosDigitos(minutos)}:${dosDigitos(restantes)}`
  return `${dosDigitos(minutos)}:${dosDigitos(restantes)}`
}
