import { apiFetch } from './http'

/** Usuario tal como lo devuelve el BFF (`UsuarioDto`). */
export interface Usuario {
  id: number
  nombre: string
  correo: string
}

export interface RespuestaLogin {
  token: string
  /** Expiración del JWT, ISO 8601. */
  expiraEn: string
  usuario: Usuario
}

/** El registro no emite token: solo confirma el usuario creado. */
export interface RespuestaRegistro {
  usuario: Usuario
}

/** `/me` deriva la identidad del token; `nombre`/`correo` pueden faltar. */
export interface RespuestaYo {
  idUsuario: number
  nombre: string | null
  correo: string | null
}

export interface RespuestaCambioContrasena {
  token: string
  expiraEn: string
}

export function registrar(datos: {
  nombre: string
  correo: string
  contrasena: string
}): Promise<RespuestaRegistro> {
  return apiFetch<RespuestaRegistro>('/auth/register', { method: 'POST', body: datos })
}

export function iniciarSesion(datos: {
  correo: string
  contrasena: string
}): Promise<RespuestaLogin> {
  return apiFetch<RespuestaLogin>('/auth/login', { method: 'POST', body: datos })
}

export function yo(): Promise<RespuestaYo> {
  return apiFetch<RespuestaYo>('/auth/me')
}

export function cerrarSesion(): Promise<void> {
  return apiFetch<void>('/auth/logout', { method: 'POST' })
}

export function cerrarTodasLasSesiones(): Promise<void> {
  return apiFetch<void>('/auth/logout-todo', { method: 'POST' })
}

export function cambiarContrasena(datos: {
  contrasenaActual: string
  contrasenaNueva: string
}): Promise<RespuestaCambioContrasena> {
  return apiFetch<RespuestaCambioContrasena>('/auth/cambiar-contrasena', {
    method: 'POST',
    body: datos,
  })
}
