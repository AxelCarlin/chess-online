import type { ColorPieza, TipoPieza } from './fen'

/**
 * Piezas SVG de la plantilla Nothing (`Ajedrez · Nothing.html`).
 * Conjunto 1 = Nothing Minimal / Figurativo
 * Conjunto 2 = Geométrico
 * Conjunto 3 = Tradicional
 * Conjunto 4 = Puntos / Dot matrix Nothing
 */
const CONJUNTO_1: Record<TipoPieza, string> = {
  p: '<circle cx="22.5" cy="13" r="5"/><path d="M14 35c0-8 3-11 8.5-13 5.5 2 8.5 5 8.5 13z"/><path class="ln" d="M11 38h23"/>',
  r: '<path d="M13 35V15h19v20z"/><path d="M12 15V8h4v3h4V8h5v3h4V8h4v7z"/><path class="ln" d="M10 38h25"/>',
  n: '<path d="M13 35c0-9 3-13 9-18l-4-3 5-7c9 2 15 10 15 28z"/><circle class="dt" cx="25" cy="14" r="1.6"/><path class="ln" d="M10 38h25"/>',
  b: '<path d="M22.5 6c4 3 6 7 3 11h-6c-3-4-1-8 3-11z"/><path d="M14 35c0-8 4-11 8.5-15 4.5 4 8.5 7 8.5 15z"/><path class="ln" d="M20.5 12h4M22.5 10v4"/><path class="ln" d="M11 38h23"/>',
  q: '<path d="M10 35l-2-19 8 8 6.500-14 6.500 14 8-8-2 19z"/><circle class="dt" cx="8" cy="14" r="2"/><circle class="dt" cx="22.5" cy="8" r="2"/><circle class="dt" cx="37" cy="14" r="2"/><path class="ln" d="M9 38h27"/>',
  k: '<path class="ln" d="M22.5 3v8M18.500 7h8"/><path d="M22.5 13c-5 0-9 3-9 8 0 3 2 4 2 6-3 2-4 5-4 8h22c0-3-1-6-4-8 0-2 2-3 2-6 0-5-4-8-9-8z"/><path class="ln" d="M9 38h27"/>',
}

const CONJUNTO_2: Record<TipoPieza, string> = {
  p: '<circle cx="22.5" cy="12" r="4.500"/><rect x="15" y="19" width="15" height="17" rx="7.500"/>',
  r: '<path d="M12 36V14h4v4h4v-4h5v4h4v-4h4v22z"/><rect class="dt" x="19" y="25" width="7" height="4"/>',
  n: '<path d="M12 36L18 12l8-4 9 12-9 4 9 12z"/><circle class="dt" cx="23" cy="15" r="1.600"/>',
  b: '<path d="M22.5 5l9 14-9 17-9-17z"/><circle class="dt" cx="22.5" cy="19" r="2.200"/>',
  q: '<circle cx="22.5" cy="15" r="9"/><path d="M12 36h21l-4-11H16z"/><circle class="dt" cx="22.5" cy="15" r="3"/>',
  k: '<rect x="20.500" y="3" width="4" height="13"/><rect x="16" y="7" width="13" height="4"/><rect x="13" y="17" width="19" height="19"/><rect class="dt" x="19" y="24" width="7" height="3"/>',
}

const CONJUNTO_3: Record<TipoPieza, string> = {
  p: '<rect x="11" y="35" width="23" height="4" rx="1"/><rect x="14" y="31" width="17" height="4" rx="1"/><path d="M16 31c0-6 2-9 4-11h5c2 2 4 5 4 11z"/><rect x="17" y="18" width="11" height="3" rx="1.5"/><circle cx="22.5" cy="13" r="5.5"/>',
  r: '<rect x="10" y="35" width="25" height="4" rx="1"/><path d="M14 35l1.5-18h14L31 35z"/><path d="M12 17V8h4v3h4V8h5v3h4V8h4v9z"/>',
  n: '<path d="M12 38C12 31 13 29 16 26C12 26 10 27 7 26C5 25 6 22 8 20C11 17 13 15 14 12L15 8L19 10C21 8 24 8 27 10C33 14 37 22 37 30L37 38Z"/><rect x="10" y="37" width="28" height="3" rx="1"/><path class="ln" d="M27 12C31 17 33 24 33 33"/><circle class="dt" cx="15" cy="17" r="1.3"/><circle class="dt" cx="8.5" cy="22.5" r=".8"/>',
  b: '<rect x="11" y="35" width="23" height="4" rx="1"/><path d="M15 35c0-6 3-9 7.5-14 4.5 5 7.5 8 7.5 14z"/><ellipse cx="22.5" cy="14" rx="5" ry="7"/><circle cx="22.5" cy="6" r="2"/><path class="ln" d="M25 10l-5 7"/>',
  q: '<rect x="10" y="35" width="25" height="4" rx="1"/><path d="M12 35L9 17l5.5 9L16 12l4 12 2.5-15 2.5 15 4-12 1.5 14 5.5-9L33 35z"/><circle cx="9" cy="17" r="2"/><circle cx="16" cy="12" r="2"/><circle cx="22.5" cy="9" r="2"/><circle cx="29" cy="12" r="2"/><circle cx="36" cy="17" r="2"/>',
  k: '<rect x="10" y="35" width="25" height="4" rx="1"/><path d="M22.5 13c-6 0-9.5 3-9.5 8 0 3 1.5 4.5 2 6-3 1.5-4.5 4.5-4.5 8h24c0-3.5-1.5-6.5-4.5-8 .5-1.5 2-3 2-6 0-5-3.500-8-9.500-8z"/><rect x="21" y="3" width="3" height="10" rx="1"/><rect x="18" y="6" width="9" height="3" rx="1"/><path class="ln" d="M16 28h13"/>',
}

const G4: Record<TipoPieza, string[]> = {
  p: ['...###...', '...###...', '....#....', '...###...', '..#####..', '...###...', '..#####..', '.#######.', '.#######.'],
  r: ['#.#.#.#.#', '#########', '.#######.', '..#####..', '..#####..', '..#####..', '.#######.', '#########', '#########'],
  n: ['...##....', '..#####..', '.####.##.', '########.', '####..###', '.##...###', '.....####', '....#####', '..#######'],
  b: ['....#....', '...###...', '..#####..', '..##.##..', '...###...', '....#....', '...###...', '..#####..', '.#######.'],
  q: ['#...#...#', '##..#..##', '###.#.###', '.#######.', '..#####..', '...###...', '..#####..', '.#######.', '#########'],
  k: ['....#....', '...###...', '....#....', '..#####..', '.#######.', '..#####..', '...###...', '.#######.', '#########'],
}

const CONJUNTO_4: Record<TipoPieza, string> = Object.fromEntries(
  Object.entries(G4).map(([t, rows]) => [
    t,
    rows
      .map((row, i) =>
        [...row]
          .map((ch, c) =>
            ch === '#'
              ? `<circle cx="${4.5 + c * 4.5}" cy="${4.5 + i * 4.5}" r="1.9"/>`
              : '',
          )
          .join(''),
      )
      .join(''),
  ]),
) as Record<TipoPieza, string>

export type ConjuntoPiezas = 1 | 2 | 3 | 4

export function svgPieza(
  tipo: TipoPieza,
  color: ColorPieza,
  conjunto: ConjuntoPiezas = 1,
): string {
  let forma = CONJUNTO_1[tipo]
  if (conjunto === 2) forma = CONJUNTO_2[tipo]
  else if (conjunto === 3) forma = CONJUNTO_3[tipo]
  else if (conjunto === 4) forma = CONJUNTO_4[tipo]

  const claseD4 = conjunto === 4 ? ' d4' : ''
  return `<svg class="pc ${color}${claseD4}" viewBox="0 0 45 45" aria-hidden="true">${forma}</svg>`
}
