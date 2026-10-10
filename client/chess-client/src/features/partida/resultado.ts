import type { MotivoFinalizacion, ResultadoPartida } from '@/shared/bff/partidaHub'
import type { ClaveI18n } from '@/shared/i18n'
import type { ColorPieza } from './fen'

/** Firma de `t` de `useI18n`, para pasar el traductor a helpers puros. */
export type Traductor = (
  clave: ClaveI18n,
  params?: Record<string, string | number>,
) => string

export function nombreColor(color: ColorPieza, t: Traductor): string {
  return color === 'w' ? t('partida.blancas') : t('partida.negras')
}

/**
 * Líneas de resultado para el panel y el overlay de fin: primero el motivo
 * ("JAQUE MATE", "TIEMPO", "ABANDONO", "TABLAS") y, si hay ganador, "GANAN X".
 */
export function lineasResultado(
  motivo: MotivoFinalizacion | null,
  resultado: ResultadoPartida | null,
  t: Traductor,
): string[] {
  let titulo: string
  switch (motivo) {
    case 'JaqueMate':
      titulo = t('partida.jaqueMate')
      break
    case 'TiempoAgotado':
      titulo = t('partida.tiempoAgotado')
      break
    case 'Abandono':
      titulo = t('partida.abandonoTitulo')
      break
    default:
      titulo = t('partida.tablas')
      break
  }

  if (resultado === null || resultado === 'Tablas') return [titulo]
  const ganador: ColorPieza = resultado === 'VictoriaBlancas' ? 'w' : 'b'
  return [titulo, t('partida.ganan', { color: nombreColor(ganador, t) })]
}
