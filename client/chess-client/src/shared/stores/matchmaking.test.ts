import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'

// El transporte se sustituye por completo: aquí se prueba la lógica del store
// (selección, estados, adopción del 409, cancelación), no HTTP.
vi.mock('@/shared/bff/matchmaking', () => ({
  obtenerCatalogos: vi.fn(async () => ({
    tiposPartida: [{ id: 1, descripcion: 'En línea' }],
    modalidadesPartida: [{ id: 1, descripcion: 'Estándar' }],
    configuraciones: [
      {
        id: 248,
        tiempoInicial: 600,
        incremento: 0,
        idModalidadTiempo: 1,
        modalidadTiempo: 'Bullet',
      },
    ],
  })),
  solicitarEmparejamiento: vi.fn(async () => ({
    solicitud: {
      idSolicitud: 5,
      estado: 'Pendiente',
      fechaSolicitud: '2026-01-01T00:00:00',
      fechaAtencion: null,
      idPartida: null,
    },
    emparejamiento: null,
  })),
  cancelarSolicitud: vi.fn(async () => undefined),
  consultarMiSolicitud: vi.fn(async () => null),
}))

import * as bff from '@/shared/bff/matchmaking'
import { ErrorBff } from '@/shared/bff/http'
import { useMatchmakingStore } from './matchmaking'

describe('matchmaking store', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
  })

  it('cargarCatalogos siembra la selección con la primera opción', async () => {
    const store = useMatchmakingStore()

    await store.cargarCatalogos()

    expect(store.idTipoPartida).toBe(1)
    expect(store.idModalidadPartida).toBe(1)
    expect(store.idConfiguracionPartida).toBe(248)
    expect(store.configuracionElegida?.tiempoInicial).toBe(600)
  })

  it('solicitar crea una solicitud pendiente', async () => {
    const s = useMatchmakingStore()
    await s.cargarCatalogos()

    await s.solicitar()

    expect(s.pendiente).toBe(true)
    expect(s.solicitud?.idSolicitud).toBe(5)
    expect(bff.solicitarEmparejamiento).toHaveBeenCalledOnce()
  })

  it('solicitar con 409 adopta la solicitud existente sin marcar fallo', async () => {
    vi.mocked(bff.solicitarEmparejamiento).mockRejectedValueOnce(new ErrorBff(409, 'duplicada'))
    vi.mocked(bff.consultarMiSolicitud).mockResolvedValueOnce({
      idSolicitud: 9,
      estado: 'Pendiente',
      fechaSolicitud: '2026-01-01T00:00:00',
      fechaAtencion: null,
      idPartida: null,
    })

    const store = useMatchmakingStore()
    await store.cargarCatalogos()
    await store.solicitar()

    expect(store.solicitud?.idSolicitud).toBe(9)
    expect(store.fallo).toBeNull()
  })

  it('cancelar limpia la solicitud', async () => {
    const store = useMatchmakingStore()
    await store.cargarCatalogos()
    await store.solicitar()

    await store.cancelar()

    expect(store.solicitud).toBeNull()
    expect(bff.cancelarSolicitud).toHaveBeenCalledWith(5)
  })

  it('un fallo de red se marca sin borrar la selección', async () => {
    vi.mocked(bff.solicitarEmparejamiento).mockRejectedValueOnce(new TypeError('failed'))

    const store = useMatchmakingStore()
    await store.cargarCatalogos()
    await store.solicitar()

    expect(store.fallo).toEqual({ tipo: 'red' })
    expect(store.idConfiguracionPartida).toBe(248)
  })
})
