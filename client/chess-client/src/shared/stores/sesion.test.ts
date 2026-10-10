import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'

// El transporte BFF se sustituye por completo: estos tests verifican la
// lógica de sesión (persistencia, cierre por 401, cambio de token), no HTTP.
vi.mock('@/shared/bff/auth', () => ({
  iniciarSesion: vi.fn(async () => ({
    token: 't1',
    expiraEn: '2030-01-01T00:00:00Z',
    usuario: { id: 1, nombre: 'Ana', correo: 'ana@example.com' },
  })),
  registrar: vi.fn(async () => ({
    usuario: { id: 1, nombre: 'Ana', correo: 'ana@example.com' },
  })),
  yo: vi.fn(async () => ({
    idUsuario: 1,
    nombre: 'Ana Actualizada',
    correo: 'ana@example.com',
  })),
  cerrarSesion: vi.fn(async () => undefined),
  cerrarTodasLasSesiones: vi.fn(async () => undefined),
  cambiarContrasena: vi.fn(async () => ({
    token: 't2',
    expiraEn: '2030-01-01T00:00:00Z',
  })),
}))

import * as auth from '@/shared/bff/auth'
import { useSesionStore } from './sesion'

describe('sesion', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    localStorage.clear()
    vi.clearAllMocks()
  })

  it('entrar guarda token y usuario (persistidos)', async () => {
    const s = useSesionStore()
    await s.entrar('ana@example.com', 'contrasena1')

    expect(s.autenticado).toBe(true)
    expect(s.usuario?.nombre).toBe('Ana')
    expect(localStorage.getItem('chess.token')).toBe('t1')
    const guardado = JSON.parse(localStorage.getItem('chess.usuario') ?? '{}') as {
      correo?: string
    }
    expect(guardado.correo).toBe('ana@example.com')
  })

  it('registrar crea la cuenta y encadena el login', async () => {
    const s = useSesionStore()
    await s.registrar('Ana', 'ana@example.com', 'contrasena1')

    expect(auth.registrar).toHaveBeenCalledOnce()
    expect(auth.iniciarSesion).toHaveBeenCalledOnce()
    expect(s.autenticado).toBe(true)
  })

  it('cargarPerfil refresca el usuario desde /me', async () => {
    const s = useSesionStore()
    await s.entrar('ana@example.com', 'contrasena1')
    await s.cargarPerfil()

    expect(s.usuario?.nombre).toBe('Ana Actualizada')
  })

  it('un evento de sesión revocada cierra la sesión local', async () => {
    const s = useSesionStore()
    await s.entrar('ana@example.com', 'contrasena1')

    window.dispatchEvent(new CustomEvent('chess:sesion-revocada'))

    expect(s.autenticado).toBe(false)
    expect(localStorage.getItem('chess.token')).toBeNull()
  })

  it('salir cierra la sesión local aunque el BFF falle', async () => {
    vi.mocked(auth.cerrarSesion).mockRejectedValueOnce(new Error('sin red'))

    const s = useSesionStore()
    await s.entrar('ana@example.com', 'contrasena1')
    await s.salir()

    expect(s.autenticado).toBe(false)
    expect(localStorage.getItem('chess.token')).toBeNull()
  })

  it('cambiarContrasena reemplaza el token por el nuevo', async () => {
    const s = useSesionStore()
    await s.entrar('ana@example.com', 'contrasena1')
    await s.cambiarContrasena('contrasena1', 'contrasena2')

    expect(s.token).toBe('t2')
    expect(localStorage.getItem('chess.token')).toBe('t2')
  })
})
