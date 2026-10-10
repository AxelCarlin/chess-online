import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import PerfilView from './PerfilView.vue'
import * as statsApi from '@/shared/bff/estadisticas'
import type { EstadisticasUsuario } from '@/shared/bff/estadisticas'
import { useI18n } from '@/shared/i18n'
import { createPinia, setActivePinia } from 'pinia'
import { useSesionStore } from '@/shared/stores/sesion'

vi.mock('@/shared/bff/estadisticas')

describe('PerfilView', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
    useI18n().setLocale('es')
    const sesion = useSesionStore()
    sesion.usuario = { id: 7, nombre: 'Kasparov', correo: 'garry@chess.com' }
  })

  it('renderiza el Elo, estadísticas y rachas del jugador', async () => {
    const respuesta: EstadisticasUsuario = {
      idUsuario: 7,
      totalPartidas: 20,
      partidasGanadas: 15,
      partidasEmpatadas: 3,
      partidasPerdidas: 2,
      puntuacionTotal: 1850,
      ultimaPartida: '2026-10-10T12:00:00Z',
      mejorRachaActual: 5,
      mejorRachaHistorial: 8,
      logros: [
        {
          id: 1,
          tipo: 'Primera Victoria',
          descripcion: 'Gana tu primera partida en línea',
          meta: 1,
          progreso: 1,
          desbloqueado: true,
          fechaDesbloqueo: '2026-10-10T12:05:00Z',
        },
      ],
    }

    vi.mocked(statsApi.obtenerMisEstadisticas).mockResolvedValueOnce(respuesta)

    const wrapper = mount(PerfilView)
    await flushPromises()

    expect(wrapper.text()).toContain('Kasparov')
    expect(wrapper.text()).toContain('1850')
    expect(wrapper.text()).toContain('20') // total
    expect(wrapper.text()).toContain('15') // ganadas
    expect(wrapper.text()).toContain('75%') // win rate
    expect(wrapper.text()).toContain('Primera Victoria')
    expect(wrapper.text()).toContain('1 de 1 desbloqueados')
  })

  it('muestra mensaje de error si falla la carga', async () => {
    vi.mocked(statsApi.obtenerMisEstadisticas).mockRejectedValueOnce(new Error('API fail'))

    const wrapper = mount(PerfilView)
    await flushPromises()

    expect(wrapper.text()).toContain('No se pudieron cargar las estadísticas.')
  })
})
