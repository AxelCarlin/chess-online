import type { ColorPieza, TipoPieza } from './fen'

/**
 * Piezas SVG de la plantilla Nothing (`ajedrez-nothing.html`), portadas tal cual.
 * Conjunto 1 = figurativo; conjunto 2 = geométrico. Son cadenas estáticas de
 * confianza: se inyectan con `v-html` en el `<div class="pc-el">`, igual que el
 * `innerHTML` de la maqueta.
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

export type ConjuntoPiezas = 1 | 2

export function svgPieza(
  tipo: TipoPieza,
  color: ColorPieza,
  conjunto: ConjuntoPiezas = 1,
): string {
  const forma = (conjunto === 2 ? CONJUNTO_2 : CONJUNTO_1)[tipo]
  return `<svg class="pc ${color}" viewBox="0 0 45 45" aria-hidden="true">${forma}</svg>`
}
