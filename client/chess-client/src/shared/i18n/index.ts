import { ref } from 'vue'
import { es } from './locales/es'
import { en } from './locales/en'
import type { ClaveI18n } from './locales/es'

export type { ClaveI18n } from './locales/es'

export type Locale = 'es' | 'en'

const CLAVE = 'chess.locale'

const diccionarios: Record<Locale, Record<ClaveI18n, string>> = { es, en }

function localeInicial(): Locale {
  const guardado = localStorage.getItem(CLAVE)
  if (guardado === 'es' || guardado === 'en') return guardado
  // Primera visita: el idioma del navegador decide; español por defecto.
  return (navigator.language || 'es').toLowerCase().startsWith('es') ? 'es' : 'en'
}

const locale = ref<Locale>(localeInicial())

/**
 * i18n mínimo y tipado (es/en). Sin dependencias: el proyecto tiene dos
 * idiomas y ningún requisito de pluralización/RTL. `t` lee `locale.value`
 * dentro del render, así que es reactivo. Para plural o RTL se migra a
 * `vue-i18n` sin tocar las llamadas.
 */
export function useI18n() {
  function t(clave: ClaveI18n, params?: Record<string, string | number>): string {
    let texto: string = diccionarios[locale.value][clave]
    if (params) {
      for (const [nombre, valor] of Object.entries(params)) {
        texto = texto.replaceAll(`{${nombre}}`, String(valor))
      }
    }
    return texto
  }

  function setLocale(nuevo: Locale): void {
    locale.value = nuevo
    localStorage.setItem(CLAVE, nuevo)
    document.documentElement.lang = nuevo
  }

  function formatearNumero(valor: number, opciones?: Intl.NumberFormatOptions): string {
    return new Intl.NumberFormat(locale.value, opciones).format(valor)
  }

  function formatearFecha(
    fecha: Date | string | number,
    opciones?: Intl.DateTimeFormatOptions,
  ): string {
    const d = fecha instanceof Date ? fecha : new Date(fecha)
    return new Intl.DateTimeFormat(
      locale.value,
      opciones ?? { dateStyle: 'medium', timeStyle: 'short' },
    ).format(d)
  }

  return { locale, t, setLocale, formatearNumero, formatearFecha }
}
