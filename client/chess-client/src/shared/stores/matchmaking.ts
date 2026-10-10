import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { ErrorBff } from '@/shared/bff/http'
import {
  cancelarSolicitud,
  consultarMiSolicitud,
  obtenerCatalogos,
  solicitarEmparejamiento,
} from '@/shared/bff/matchmaking'
import type {
  CatalogosMatchmaking,
  ConfiguracionOpcion,
  EmparejamientoEncontrado,
  SolicitudEstado,
} from '@/shared/bff/matchmaking'

/** Fallo del flujo, tipado para que la vista lo traduzca sin conocer HTTP. */
export type FalloMatchmaking = { tipo: 'red' } | { tipo: 'servidor'; mensaje: string }

/**
 * Estado del emparejamiento del usuario. Guarda catálogos, selección y la
 * solicitud en curso. El sondeo (polling) y la navegación al emparejar los
 * orquesta la vista: el store solo ejecuta acciones puntuales.
 */
export const useMatchmakingStore = defineStore('matchmaking', () => {
  const catalogos = ref<CatalogosMatchmaking | null>(null)
  const cargandoCatalogos = ref(false)

  // Selección del usuario; se siembra con la primera opción del catálogo.
  const idTipoPartida = ref<number | null>(null)
  const idModalidadPartida = ref<number | null>(null)
  const idConfiguracionPartida = ref<number | null>(null)

  const solicitud = ref<SolicitudEstado | null>(null)
  const emparejamiento = ref<EmparejamientoEncontrado | null>(null)
  const enviando = ref(false)
  const fallo = ref<FalloMatchmaking | null>(null)

  const tiposPartida = computed(() => catalogos.value?.tiposPartida ?? [])
  const modalidadesPartida = computed(() => catalogos.value?.modalidadesPartida ?? [])
  const configuraciones = computed(() => catalogos.value?.configuraciones ?? [])

  const pendiente = computed(() => solicitud.value?.estado === 'Pendiente')

  /** Partida a la que navegar cuando el cruce se resolvió. */
  const idPartidaEncontrada = computed(() =>
    solicitud.value?.estado === 'Emparejada' ? solicitud.value.idPartida : null,
  )

  const configuracionElegida = computed<ConfiguracionOpcion | null>(
    () => configuraciones.value.find((c) => c.id === idConfiguracionPartida.value) ?? null,
  )

  function sembrarSeleccion(): void {
    if (!catalogos.value) return
    if (idTipoPartida.value === null) idTipoPartida.value = tiposPartida.value[0]?.id ?? null
    if (idModalidadPartida.value === null) {
      idModalidadPartida.value = modalidadesPartida.value[0]?.id ?? null
    }
    if (idConfiguracionPartida.value === null) {
      idConfiguracionPartida.value = configuraciones.value[0]?.id ?? null
    }
  }

  async function cargarCatalogos(): Promise<void> {
    if (catalogos.value) {
      sembrarSeleccion()
      return
    }
    cargandoCatalogos.value = true
    fallo.value = null
    try {
      catalogos.value = await obtenerCatalogos()
      sembrarSeleccion()
    } catch (error) {
      fallo.value = aFallo(error)
    } finally {
      cargandoCatalogos.value = false
    }
  }

  /** Consulta el estado actual; útil al entrar a la sala y en cada sondeo. */
  async function refrescar(signal?: AbortSignal): Promise<void> {
    try {
      solicitud.value = await consultarMiSolicitud(signal)
      fallo.value = null
    } catch (error) {
      fallo.value = aFallo(error)
    }
  }

  async function solicitar(): Promise<void> {
    if (
      idTipoPartida.value === null ||
      idModalidadPartida.value === null ||
      idConfiguracionPartida.value === null
    ) {
      return
    }
    enviando.value = true
    fallo.value = null
    try {
      const respuesta = await solicitarEmparejamiento({
        idTipoPartida: idTipoPartida.value,
        idModalidadPartida: idModalidadPartida.value,
        idConfiguracionPartida: idConfiguracionPartida.value,
      })
      solicitud.value = respuesta.solicitud
      emparejamiento.value = respuesta.emparejamiento
    } catch (error) {
      // Ya había una solicitud pendiente: no es un fallo real, se adopta.
      if (error instanceof ErrorBff && error.estado === 409) {
        await refrescar()
      } else {
        fallo.value = aFallo(error)
      }
    } finally {
      enviando.value = false
    }
  }

  async function cancelar(): Promise<void> {
    if (!solicitud.value) return
    fallo.value = null
    try {
      await cancelarSolicitud(solicitud.value.idSolicitud)
      solicitud.value = null
      emparejamiento.value = null
    } catch (error) {
      fallo.value = aFallo(error)
    }
  }

  function limpiar(): void {
    solicitud.value = null
    emparejamiento.value = null
    enviando.value = false
    fallo.value = null
  }

  function aFallo(error: unknown): FalloMatchmaking {
    return error instanceof ErrorBff
      ? { tipo: 'servidor', mensaje: error.message }
      : { tipo: 'red' }
  }

  return {
    catalogos,
    cargandoCatalogos,
    idTipoPartida,
    idModalidadPartida,
    idConfiguracionPartida,
    solicitud,
    emparejamiento,
    enviando,
    fallo,
    tiposPartida,
    modalidadesPartida,
    configuraciones,
    pendiente,
    idPartidaEncontrada,
    configuracionElegida,
    cargarCatalogos,
    refrescar,
    solicitar,
    cancelar,
    limpiar,
  }
})
