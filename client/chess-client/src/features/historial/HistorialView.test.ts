import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import HistorialView from './HistorialView.vue'
import * as partidaApi from '@/shared/bff/partida'
import type { HistorialPartidasPaginado } from '@/shared/bff/partida'

import { useI18n } from '@/shared/i18n'

vi.mock('@/shared/bff/partida')

describe('HistorialView', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    useI18n().setLocale('es')
  })

  it('muestra estado vacío si el jugador no tiene partidas', async () => {
    vi.mocked(partidaApi.obtenerHistorial).mockResolvedValueOnce({
      items: [],
      total: 0,
      page: 1,
      pageSize: 10,
      totalPaginas: 0,
    })

    const wrapper = mount(HistorialView, {
      global: {
        stubs: {
          RouterLink: {
            template: '<a><slot /></a>',
          },
        },
      },
    })

    await flushPromises()

    expect(wrapper.text()).toContain('Aún no has jugado ninguna partida.')
  })

  it('renderiza la lista de partidas con código y resultado', async () => {
    const respuesta: HistorialPartidasPaginado = {
      items: [
        {
          idPartida: 42,
          codigo: 'ALPHA1',
          estado: 'Finalizada',
          resultado: 'VictoriaBlancas',
          fechaInicio: '2026-10-10T12:00:00Z',
          fechaFin: '2026-10-10T12:10:00Z',
          colorDelUsuario: 'White',
        },
      ],
      total: 1,
      page: 1,
      pageSize: 10,
      totalPaginas: 1,
    }

    vi.mocked(partidaApi.obtenerHistorial).mockResolvedValueOnce(respuesta)

    const wrapper = mount(HistorialView, {
      global: {
        stubs: {
          RouterLink: {
            template: '<a><slot /></a>',
          },
        },
      },
    })

    await flushPromises()

    expect(wrapper.text()).toContain('#ALPHA1')
    expect(wrapper.text()).toContain('Victoria')
    expect(wrapper.text()).toContain('BLANCAS')
    expect(wrapper.text()).toContain('Ver repetición')
  })

  it('muestra mensaje de error cuando falla la petición', async () => {
    vi.mocked(partidaApi.obtenerHistorial).mockRejectedValueOnce(new Error('Network error'))

    const wrapper = mount(HistorialView, {
      global: {
        stubs: {
          RouterLink: true,
        },
      },
    })

    await flushPromises()

    expect(wrapper.text()).toContain('No se pudo cargar el historial.')
  })
})
