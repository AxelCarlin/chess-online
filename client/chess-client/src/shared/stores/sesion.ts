import { defineStore } from 'pinia'
import { computed, ref } from 'vue'
import { CLAVE_TOKEN } from '@/shared/bff/http'
import * as auth from '@/shared/bff/auth'
import type { Usuario } from '@/shared/bff/auth'
import { useMatchmakingStore } from './matchmaking'
import { usePartidaStore } from '@/features/partida/store'

const CLAVE_USUARIO = 'chess.usuario'

function leerUsuarioGuardado(): Usuario | null {
  const bruto = localStorage.getItem(CLAVE_USUARIO)
  if (!bruto) return null
  try {
    const u = JSON.parse(bruto) as Partial<Usuario>
    if (typeof u.id === 'number' && typeof u.nombre === 'string' && typeof u.correo === 'string') {
      return { id: u.id, nombre: u.nombre, correo: u.correo }
    }
  } catch {
    // JSON corrupto: se ignora y se recarga desde /me.
  }
  return null
}

/**
 * Sesión del usuario. Guarda el JWT (contrato del BFF) y el usuario en
 * localStorage para sobrevivir recargas. Es la única autoridad sobre "hay
 * sesión": el guard del router y la UI leen `autenticado` de aquí.
 */
export const useSesionStore = defineStore('sesion', () => {
  const token = ref<string | null>(localStorage.getItem(CLAVE_TOKEN))
  const usuario = ref<Usuario | null>(leerUsuarioGuardado())

  const autenticado = computed(() => token.value !== null)

  function fijarToken(nuevo: string | null): void {
    token.value = nuevo
    if (nuevo) localStorage.setItem(CLAVE_TOKEN, nuevo)
    else localStorage.removeItem(CLAVE_TOKEN)
  }

  function fijarUsuario(nuevo: Usuario | null): void {
    usuario.value = nuevo
    if (nuevo) localStorage.setItem(CLAVE_USUARIO, JSON.stringify(nuevo))
    else localStorage.removeItem(CLAVE_USUARIO)
  }

  function cerrarLocal(): void {
    fijarToken(null)
    fijarUsuario(null)
    try {
      useMatchmakingStore().limpiar()
      usePartidaStore().reiniciar()
    } catch {
      // Ignorar si los stores aún no se inicializaron
    }
  }

  // El transporte avisa de un 401 en una petición CON token: la sesión dejó de
  // valer (expiró o fue revocada). Se cierra sin esperar confirmación del BFF.
  window.addEventListener('chess:sesion-revocada', () => cerrarLocal())

  async function entrar(correo: string, contrasena: string): Promise<void> {
    const r = await auth.iniciarSesion({ correo, contrasena })
    fijarToken(r.token)
    fijarUsuario(r.usuario)
  }

  async function registrar(
    nombre: string,
    correo: string,
    contrasena: string,
  ): Promise<void> {
    await auth.registrar({ nombre, correo, contrasena })
    // El registro no emite token: se inicia sesión con las mismas credenciales
    // para no obligar al usuario a escribirlas dos veces.
    await entrar(correo, contrasena)
  }

  async function cargarPerfil(): Promise<void> {
    try {
      const datos = await auth.yo()
      fijarUsuario({
        id: datos.idUsuario,
        nombre: datos.nombre ?? '',
        correo: datos.correo ?? '',
      })
    } catch {
      // Sin red se conserva el usuario cacheado; un 401 ya limpió la sesión.
    }
  }

  async function salir(): Promise<void> {
    try {
      await auth.cerrarSesion()
    } catch {
      // Aunque falle el BFF, la sesión local se cierra igual.
    }
    cerrarLocal()
  }

  async function salirDeTodo(): Promise<void> {
    try {
      await auth.cerrarTodasLasSesiones()
    } catch {
      // idem
    }
    cerrarLocal()
  }

  async function cambiarContrasena(actual: string, nueva: string): Promise<void> {
    const r = await auth.cambiarContrasena({
      contrasenaActual: actual,
      contrasenaNueva: nueva,
    })
    // El servidor revoca todas las sesiones y emite un token nuevo para este
    // dispositivo: reemplazarlo evita que la próxima petición dé 401.
    fijarToken(r.token)
  }

  return {
    token,
    usuario,
    autenticado,
    entrar,
    registrar,
    cargarPerfil,
    salir,
    salirDeTodo,
    cambiarContrasena,
  }
})
