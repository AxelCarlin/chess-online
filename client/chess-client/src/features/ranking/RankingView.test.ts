import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import RankingView from './RankingView.vue'
import * as statsApi from '@/shared/bff/estadisticas'
import type { RankingPaginado } from '@/shared/bff/estadisticas'
import { useI18n } from '@/shared/i18n'
import { createPinia, setActivePinia } from 'pinia'
import { useSesionStore } from '@/shared/stores/sesion'

vi.mock('@/shared/bff/estadisticas')

describe('RankingView', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    useI18n().setLocale('es')
    const sesion = useSesionStore()
    sesion.usuario = { id: 10, nombre: 'Capablanca', correo: 'jose@chess.com' }
  })

  it('renderiza la lista de líderes y resalta al usuario autenticado', async () => {
    const respuesta: RankingPaginado = {
      items: [
        { posicion: 1, idUsuario: 10, puntuacion: 2100, nombreUsuario: 'Capablanca' },
        { posicion: 2, idUsuario: 11, puntuacion: 2050, nombreUsuario: 'Alekhine' },
      ],
      total: 2,
      page: 1,
      pageSize: 20,
      totalPaginas: 1,
    }

    vi.mocked(statsApi.obtenerRanking).mockResolvedValueOnce(respuesta)

    const wrapper = mount(RankingView)
    await flushPromises()

    expect(wrapper.text()).toContain('Capablanca')
    expect(wrapper.text()).toContain('(TÚ)')
    expect(wrapper.text()).toContain('2100')
    expect(wrapper.text()).toContain('Alekhine')
    expect(wrapper.text()).toContain('2050')
    expect(wrapper.text()).toContain('Tu posición actual: #1')
  })

  it('muestra aviso si no hay jugadores registrados', async () => {
    vi.mocked(statsApi.obtenerRanking).mockResolvedValueOnce({
      items: [],
      total: 0,
      page: 1,
      pageSize: 20,
      totalPaginas: 0,
    })

    const wrapper = mount(RankingView)
    await flushPromises()

    expect(wrapper.text()).toContain('No hay jugadores registrados en esta clasificación.')
  })

  it('muestra mensaje de error si falla la petición', async () => {
    vi.mocked(statsApi.obtenerRanking).mockRejectedValueOnce(new Error('Server error'))

    const wrapper = mount(RankingView)
    await flushPromises()

    expect(wrapper.text()).toContain('No se pudo cargar la clasificación.')
  })
})
