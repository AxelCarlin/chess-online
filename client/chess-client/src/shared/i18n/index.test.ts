import { describe, expect, it } from 'vitest'
import { es } from './locales/es'
import { en } from './locales/en'
import { useI18n } from './index'

describe('i18n', () => {
  it('es y en exponen exactamente el mismo conjunto de claves', () => {
    expect(Object.keys(en).sort()).toEqual(Object.keys(es).sort())
  })

  it('traduce y conmuta de idioma', () => {
    const { t, locale, setLocale } = useI18n()

    setLocale('es')
    expect(t('nav.sala')).toBe('sala')

    setLocale('en')
    expect(locale.value).toBe('en')
    expect(t('nav.sala')).toBe('lobby')

    // Deja el idioma de partida para no afectar a otros archivos.
    setLocale('es')
  })

  it('interpola parámetros con llaves', () => {
    const { t, setLocale } = useI18n()

    setLocale('es')
    expect(t('sala.bienvenida', { nombre: 'Ana' })).toBe('hola, Ana')

    setLocale('en')
    expect(t('sala.bienvenida', { nombre: 'Ana' })).toBe('hi, Ana')

    setLocale('es')
  })
})
