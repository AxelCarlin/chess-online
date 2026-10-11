import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'

// El transporte se sustituye por completo: aquí se prueba la lógica del store
// (selección, estados, adopción del 409, cancelación), no HTTP.
vi.mock('@/shared/bff/matchmaking', () => ({
  obtenerCatalogos: vi.fn(async () => ({
    tiposPartida: [{ id: 1, descripcion: 'En línea' }],
    modalidadesPartida: [{ id: 1, descripcion: 'Estándar' }],
    configuraciones: [
      // Refleja los 5 controles reales insertados en ConfiguracionPartida (2026-10-10)
      { id: 6829, tiempoInicial: 60,  incremento: 0, idModalidadTiempo: 1, modalidadTiempo: 'Bullet' },
      { id: 6830, tiempoInicial: 180, incremento: 0, idModalidadTiempo: 2, modalidadTiempo: 'Blitz'  },
      { id: 6831, tiempoInicial: 180, incremento: 2, idModalidadTiempo: 2, modalidadTiempo: 'Blitz'  },
      { id: 6832, tiempoInicial: 300, incremento: 3, idModalidadTiempo: 2, modalidadTiempo: 'Blitz'  },
      { id: 248,  tiempoInicial: 600, incremento: 0, idModalidadTiempo: 3, modalidadTiempo: 'Rápida' },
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
    // Primera configuración ahora es Bullet 1+0 (id=6829)
    expect(store.idConfiguracionPartida).toBe(6829)
    expect(store.configuracionElegida?.tiempoInicial).toBe(60)
    expect(store.configuracionElegida?.modalidadTiempo).toBe('Bullet')
  })

  it('el catálogo expone las 5 configuraciones de tiempo', async () => {
    const store = useMatchmakingStore()
    await store.cargarCatalogos()

    expect(store.configuraciones).toHaveLength(5)
    expect(store.configuraciones.map((c) => c.tiempoInicial)).toEqual([60, 180, 180, 300, 600])
  })

  it('solicitar crea una solicitud pendiente', async () => {
    const s = useMatchmakingStore()
    await s.cargarCatalogos()

    await s.solicitar()

    expect(s.pendiente).toBe(true)
    expect(s.solicitud?.idSolicitud).toBe(5)
    expect(bff.solicitarEmparejamiento).toHaveBeenCalledOnce()
  })

  it('solicitar envía el idConfiguracionPartida correcto', async () => {
    const s = useMatchmakingStore()
    await s.cargarCatalogos()
    // Simular que el usuario eligió Rápida 10+0 (id=248)
    s.idConfiguracionPartida = 248

    await s.solicitar()

    expect(bff.solicitarEmparejamiento).toHaveBeenCalledWith({
      idTipoPartida: 1,
      idModalidadPartida: 1,
      idConfiguracionPartida: 248,
    })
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
    // La selección se preserva: sigue apuntando al Bullet 1+0
    expect(store.idConfiguracionPartida).toBe(6829)
  })
})
