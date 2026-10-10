// Parseo de FEN **solo para presentación**. El cliente no calcula reglas ni
// genera jugadas: esto únicamente traduce la cadena que envía el servidor a
// piezas colocables en el tablero. La única fuente de posición es el FEN del
// servidor; no se mantiene una segunda representación con reglas.

export type TipoPieza = 'p' | 'n' | 'b' | 'r' | 'q' | 'k'
export type ColorPieza = 'w' | 'b'

export interface PiezaEnCasilla {
  casilla: string
  tipo: TipoPieza
  color: ColorPieza
}

export interface PosicionFen {
  piezas: PiezaEnCasilla[]
  turno: ColorPieza
  enroques: string
  alPaso: string | null
  mediosMovimientos: number
  numeroJugada: number
}

const COLUMNAS = 'abcdefgh'
const TIPOS: readonly TipoPieza[] = ['p', 'n', 'b', 'r', 'q', 'k']

/**
 * Convierte la parte del tablero de un FEN en piezas con casilla. Tolera
 * entradas incompletas (devuelve lo que pueda leer) para no romper el render
 * ante un FEN inesperado.
 */
export function parsearFen(fen: string): PosicionFen {
  const partes = fen.trim().split(/\s+/)
  const disposicion = partes[0] ?? ''
  const piezas: PiezaEnCasilla[] = []

  const filas = disposicion.split('/')
  for (let fila = 0; fila < filas.length && fila < 8; fila++) {
    let columna = 0
    for (const caracter of filas[fila]) {
      if (caracter >= '1' && caracter <= '9') {
        columna += Number(caracter)
        continue
      }
      const tipo = caracter.toLowerCase() as TipoPieza
      if (!TIPOS.includes(tipo) || columna > 7) continue
      piezas.push({
        casilla: `${COLUMNAS[columna]}${8 - fila}`,
        tipo,
        color: caracter === caracter.toUpperCase() ? 'w' : 'b',
      })
      columna++
    }
  }

  const alPaso = partes[3]
  return {
    piezas,
    turno: partes[1] === 'b' ? 'b' : 'w',
    enroques: partes[2] ?? '-',
    alPaso: alPaso && alPaso !== '-' ? alPaso : null,
    mediosMovimientos: Number(partes[4] ?? '0') || 0,
    numeroJugada: Number(partes[5] ?? '1') || 1,
  }
}
