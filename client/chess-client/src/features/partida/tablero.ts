import { parsearFen } from './fen'
import type { ColorPieza, TipoPieza } from './fen'

/**
 * Pieza con identidad estable para animar el tablero. El FEN del servidor
 * define la posición; esta capa solo asigna un `id` persistente a cada pieza
 * para que un movimiento se vea como un deslizamiento y no como un borrado +
 * creación. No valida legalidad: la posición ya viene resuelta por el servidor.
 */
export interface PiezaTablero {
  id: number
  tipo: TipoPieza
  color: ColorPieza
  casilla: string
}

export interface UltimoMovimiento {
  origen: string
  destino: string
  promocion?: TipoPieza
}

const UCI = /^[a-h][1-8][a-h][1-8][qrbn]?$/

/**
 * Interpreta una jugada en UCI ("e2e4", "e1g1", "e7e8q"). Es el formato que
 * publica el servidor en `MovimientoDto.Notacion` y en los eventos del hub.
 * Devuelve `null` si no tiene la forma esperada.
 */
export function parsearUci(uci: string): UltimoMovimiento | null {
  if (!UCI.test(uci)) return null
  const promocion = uci.length === 5 ? (uci[4] as TipoPieza) : undefined
  return { origen: uci.slice(0, 2), destino: uci.slice(2, 4), promocion }
}

/**
 * Reconcilia las piezas anteriores con la nueva posición del FEN conservando
 * los `id`. Prioriza: (1) piezas que no se movieron, (2) la pieza que va del
 * origen al destino del último movimiento (incluida la promoción), (3) cualquier
 * pieza libre del mismo tipo y color (p. ej. la torre en un enroque). Las piezas
 * que sobran se descartan (capturas). Es la única lógica "de tablero" del
 * cliente y es puramente visual.
 */
export function reconciliarPiezas(
  anteriores: readonly PiezaTablero[],
  fen: string,
  ultimo: UltimoMovimiento | null,
): PiezaTablero[] {
  const objetivo = new Map<string, { tipo: TipoPieza; color: ColorPieza }>()
  for (const pieza of parsearFen(fen).piezas) {
    objetivo.set(pieza.casilla, { tipo: pieza.tipo, color: pieza.color })
  }

  const usadas = new Set<number>()
  const asignadas = new Set<string>()
  const resultado: PiezaTablero[] = []

  // 1) Sin movimiento: la misma pieza en la misma casilla conserva su id.
  for (const pieza of anteriores) {
    const destino = objetivo.get(pieza.casilla)
    if (
      destino &&
      !asignadas.has(pieza.casilla) &&
      destino.tipo === pieza.tipo &&
      destino.color === pieza.color
    ) {
      resultado.push({ ...pieza })
      usadas.add(pieza.id)
      asignadas.add(pieza.casilla)
    }
  }

  // 2) La pieza del último movimiento viaja del origen al destino. El tipo lo
  //    fija el FEN, así que la promoción (peón → dama, etc.) se refleja.
  if (ultimo) {
    const destino = objetivo.get(ultimo.destino)
    const origen = anteriores.find((p) => p.casilla === ultimo.origen && !usadas.has(p.id))
    if (destino && origen && !asignadas.has(ultimo.destino)) {
      resultado.push({
        id: origen.id,
        tipo: destino.tipo,
        color: destino.color,
        casilla: ultimo.destino,
      })
      usadas.add(origen.id)
      asignadas.add(ultimo.destino)
    }
  }

  // 3) Resto: reutiliza una pieza libre del mismo tipo y color (enroque) o crea
  //    una nueva con id provisional 0 que se numera al final.
  for (const [casilla, destino] of objetivo) {
    if (asignadas.has(casilla)) continue
    const libre = anteriores.find(
      (p) => !usadas.has(p.id) && p.tipo === destino.tipo && p.color === destino.color,
    )
    if (libre) {
      resultado.push({ id: libre.id, tipo: destino.tipo, color: destino.color, casilla })
      usadas.add(libre.id)
    } else {
      resultado.push({ id: 0, tipo: destino.tipo, color: destino.color, casilla })
    }
    asignadas.add(casilla)
  }

  let siguiente = anteriores.reduce((maximo, pieza) => Math.max(maximo, pieza.id), 0)
  for (const pieza of resultado) {
    if (pieza.id === 0) pieza.id = ++siguiente
  }
  return resultado
}
