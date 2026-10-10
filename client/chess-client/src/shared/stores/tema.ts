import { defineStore } from 'pinia'
import { ref } from 'vue'

export type Tema = 'oscuro' | 'claro'

const CLAVE = 'chess.tema'

function temaInicial(): Tema {
  const guardado = localStorage.getItem(CLAVE)
  if (guardado === 'oscuro' || guardado === 'claro') return guardado
  // Primer arranque: sigue la preferencia del sistema. Oscuro OLED por defecto.
  return window.matchMedia('(prefers-color-scheme: light)').matches ? 'claro' : 'oscuro'
}

/**
 * Tema visual (oscuro OLED / claro "manual técnico"). Se aplica con
 * `data-theme` en <html>, el mismo contrato que el sistema Nothing del
 * proyecto de referencia: los tokens `--nd-*` cambian de valor.
 */
export const useTemaStore = defineStore('tema', () => {
  const tema = ref<Tema>(temaInicial())

  function aplicar(): void {
    const raiz = document.documentElement
    if (tema.value === 'claro') raiz.dataset.theme = 'light'
    else delete raiz.dataset.theme
    raiz.style.colorScheme = tema.value === 'claro' ? 'light' : 'dark'
  }

  function alternar(): void {
    tema.value = tema.value === 'oscuro' ? 'claro' : 'oscuro'
    localStorage.setItem(CLAVE, tema.value)
    aplicar()
  }

  return { tema, aplicar, alternar }
})
