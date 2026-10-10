import { computed, ref, shallowRef } from 'vue'
import { defineStore } from 'pinia'
import { ErrorBff } from '@/shared/bff/http'
import { PartidaHub } from '@/shared/bff/partidaHub'
import type {
  ColorPartida,
  EstadoConexion,
  EstadoPartidaServidor,
  EstadoRelojActualizado,
  JugadorDesconectado,
  MovimientoAplicado,
  PartidaFinalizadaEvento,
  RelojAgotado,
} from '@/shared/bff/partidaHub'
import { obtenerReplay, forzarCierrePartida } from '@/shared/bff/partida'
import { reconciliarPiezas, parsearUci } from './tablero'
import type { PiezaTablero, UltimoMovimiento } from './tablero'
import { calcularReloj } from './reloj'
import type { ColorPieza, TipoPieza } from './fen'
import { calcularMaterial } from './material'

/** Fallo del flujo, tipado para que la vista lo traduzca sin conocer HTTP. */
export type FalloPartida =
  | { tipo: 'red' }
  | { tipo: 'servidor'; mensaje: string }

/** Aviso efímero mostrado en el panel; la vista decide el texto i18n. */
export type AvisoPartida =
  | { tipo: 'rivalDesconectado'; segundos: number }
  | { tipo: 'rivalReconectado' }
  | { tipo: 'rechazo'; codigo: string | null; mensaje: string }

export interface JugadaListada {
  numero: number
  notacion: string
}

export interface DestinoLegal {
  casilla: string
  uci: string
  captura: boolean
  promocion: boolean
}

export type PiezaPromocion = Extract<TipoPieza, 'q' | 'r' | 'b' | 'n'>

export function colorDeCliente(color: ColorPartida): ColorPieza {
  return color === 'White' ? 'w' : 'b'
}

/**
 * Estado de la partida en vivo. El servidor es **autoritativo**: este store
 * guarda el FEN, turno, reloj, legales y resultado que envía el hub y los
 * proyecta para el render. No calcula legalidad, FEN, reloj ni resultado; solo
 * interpola el reloj visualmente y reconcilia identidades de pieza para animar.
 *
 * La conexión SignalR no es reactiva (`conexion` es una variable de cierre): un
 * HubConnection proxificado por Vue deja de funcionar.
 */
export const usePartidaStore = defineStore('partida', () => {
  let conexion: PartidaHub | null = null

  const idPartida = ref<number | null>(null)
  const estado = ref<EstadoPartidaServidor | null>(null)
  const piezas = shallowRef<PiezaTablero[]>([])
  const jugadas = ref<JugadaListada[]>([])
  const legales = ref<string[]>([])
  const reloj = ref<EstadoPartidaServidor['reloj']>(null)
  const seleccion = ref<string | null>(null)
  const ultimo = ref<UltimoMovimiento | null>(null)
  const promocionPendiente = ref<{ origen: string; destino: string } | null>(null)
  const orientacion = ref<ColorPieza>('w')
  const ahoraMs = ref(Date.now())

  const estadoConexion = ref<EstadoConexion>('desconectado')
  const cargando = ref(false)
  const abandonando = ref(false)
  const forzando = ref(false)
  const fallo = ref<FalloPartida | null>(null)
  const aviso = ref<AvisoPartida | null>(null)

  // ── Proyecciones para el render ────────────────────────────────────────

  const mapaPiezas = computed(() => {
    const mapa = new Map<string, PiezaTablero>()
    for (const pieza of piezas.value) mapa.set(pieza.casilla, pieza)
    return mapa
  })

  const colorDelUsuario = computed<ColorPartida | null>(
    () => estado.value?.colorDelUsuario ?? null,
  )
  const colorPropio = computed<ColorPieza | null>(() =>
    colorDelUsuario.value ? colorDeCliente(colorDelUsuario.value) : null,
  )
  const turno = computed<ColorPieza>(() =>
    estado.value ? colorDeCliente(estado.value.turno) : 'w',
  )
  const terminada = computed(() => estado.value?.terminada ?? false)
  const esJaque = computed(() => estado.value?.esJaque ?? false)
  const esMiTurno = computed(
    () =>
      !terminada.value &&
      colorPropio.value !== null &&
      turno.value === colorPropio.value,
  )

  const relojVivo = computed(() =>
    reloj.value ? calcularReloj(reloj.value, ahoraMs.value) : null,
  )

  const material = computed(() =>
    estado.value ? calcularMaterial(estado.value.fen) : null,
  )

  const reyEnJaque = computed<string | null>(() => {
    if (!esJaque.value) return null
    const rey = piezas.value.find(
      (pieza) => pieza.tipo === 'k' && pieza.color === turno.value,
    )
    return rey?.casilla ?? null
  })

  const destinosSeleccion = computed<DestinoLegal[]>(() => {
    const origen = seleccion.value
    if (!origen) return []
    const piezaOrigen = mapaPiezas.value.get(origen)
    return legales.value
      .filter((uci) => uci.startsWith(origen))
      .map((uci) => {
        const casilla = uci.slice(2, 4)
        const ocupada = mapaPiezas.value.has(casilla)
        // Al paso: peón que cambia de columna hacia una casilla vacía.
        const alPaso =
          piezaOrigen?.tipo === 'p' &&
          origen[0] !== casilla[0] &&
          !ocupada
        return {
          casilla,
          uci,
          captura: ocupada || alPaso,
          promocion: uci.length === 5,
        }
      })
  })

  // ── Utilidades internas ────────────────────────────────────────────────

  function reiniciar(): void {
    estado.value = null
    piezas.value = []
    jugadas.value = []
    legales.value = []
    reloj.value = null
    seleccion.value = null
    ultimo.value = null
    promocionPendiente.value = null
    fallo.value = null
    aviso.value = null
    abandonando.value = false
  }

  function registrarJugada(numero: number, notacion: string): void {
    const lista = jugadas.value
    const indice = lista.findIndex((jugada) => jugada.numero === numero)
    if (indice >= 0) {
      lista[indice] = { numero, notacion }
      return
    }
    lista.push({ numero, notacion })
    lista.sort((a, b) => a.numero - b.numero)
  }

  function aplicarEstado(servidor: EstadoPartidaServidor): void {
    estado.value = servidor
    legales.value = servidor.movimientosLegales
    reloj.value = servidor.reloj
    piezas.value = reconciliarPiezas(piezas.value, servidor.fen, ultimo.value)
    if (servidor.terminada) {
      seleccion.value = null
      promocionPendiente.value = null
    }
  }

  function aplicarMovimiento(evento: MovimientoAplicado): void {
    const anterior = estado.value
    estado.value = {
      idPartida: evento.idPartida,
      codigo: anterior?.codigo ?? '',
      estado: evento.estado,
      resultado: evento.resultado,
      motivoFinalizacion: evento.motivoFinalizacion,
      colorDelUsuario: anterior?.colorDelUsuario ?? null,
      turno: evento.turno,
      fen: evento.fen,
      halfmoveClock: anterior?.halfmoveClock ?? 0,
      fullmoveNumber: anterior?.fullmoveNumber ?? 1,
      esJaque: evento.esJaque,
      terminada: evento.estado === 'Finalizada',
      movimientosLegales: evento.movimientosLegales,
      reloj: anterior?.reloj ?? null,
    }
    legales.value = evento.movimientosLegales
    ultimo.value = parsearUci(evento.notacion)
    piezas.value = reconciliarPiezas(piezas.value, evento.fen, ultimo.value)
    registrarJugada(evento.numero, evento.notacion)
    seleccion.value = null
    promocionPendiente.value = null
    aviso.value = null
  }

  function aplicarRelojAgotado(evento: RelojAgotado): void {
    const anterior = estado.value
    if (!anterior) return
    estado.value = {
      ...anterior,
      estado: evento.estado,
      resultado: evento.resultado,
      motivoFinalizacion: evento.motivoFinalizacion,
      fen: evento.fen,
      terminada: true,
    }
    reloj.value = reloj.value ? { ...reloj.value, colorActivo: null } : reloj.value
    piezas.value = reconciliarPiezas(piezas.value, evento.fen, ultimo.value)
    seleccion.value = null
    promocionPendiente.value = null
  }

  function aplicarFinalizada(evento: PartidaFinalizadaEvento): void {
    const anterior = estado.value
    if (!anterior) return
    estado.value = {
      ...anterior,
      estado: evento.estado,
      resultado: evento.resultado,
      motivoFinalizacion: evento.motivoFinalizacion,
      terminada: true,
    }
    reloj.value = reloj.value ? { ...reloj.value, colorActivo: null } : reloj.value
    seleccion.value = null
    promocionPendiente.value = null
  }

  function actualizarReloj(evento: EstadoRelojActualizado): void {
    reloj.value = {
      tiempoBlancoRestante: evento.tiempoBlancoRestante,
      tiempoNegroRestante: evento.tiempoNegroRestante,
      colorActivo: evento.colorActivo,
      fechaServidor: evento.fechaServidor,
    }
  }

  function avisarDesconexion(evento: JugadorDesconectado): void {
    aviso.value = { tipo: 'rivalDesconectado', segundos: evento.segundosGracia }
  }

  async function cargarReplay(id: number): Promise<void> {
    try {
      const replay = await obtenerReplay(id)
      for (const movimiento of replay.movimientos) {
        if (!jugadas.value.some((jugada) => jugada.numero === movimiento.numero)) {
          registrarJugada(movimiento.numero, movimiento.notacion)
        }
      }
      if (!ultimo.value && replay.movimientos.length > 0) {
        ultimo.value = parsearUci(
          replay.movimientos[replay.movimientos.length - 1].notacion,
        )
      }
    } catch {
      // La lista de jugadas es complementaria: si falla, la partida sigue viva.
    }
  }

  async function resincronizar(): Promise<void> {
    if (!conexion || idPartida.value === null) return
    try {
      const respuesta = await conexion.unirseAPartida(idPartida.value)
      if (respuesta.exito && respuesta.estado) aplicarEstado(respuesta.estado)
    } catch {
      // La reconexión automática de SignalR seguira reintentando.
    }
  }

  function registrarManejadores(hub: PartidaHub): void {
    conexion = null // el hub real se asigna tras crear la instancia
    conexion = hub
    hub.alMovimiento(aplicarMovimiento)
    conexion.alReloj(actualizarReloj)
    conexion.alRelojAgotado(aplicarRelojAgotado)
    conexion.alPartidaFinalizada(aplicarFinalizada)
    conexion.alPartidaAbandonada(aplicarFinalizada)
    conexion.alJugadorDesconectado(avisarDesconexion)
    conexion.alJugadorReconectado(() => {
      aviso.value = { tipo: 'rivalReconectado' }
    })
    conexion.alSesionRevocada(() => {
      window.dispatchEvent(new Event('chess:sesion-revocada'))
    })
    conexion.alReconectando(() => {
      estadoConexion.value = 'reconectando'
    })
    conexion.alReconectar(() => {
      estadoConexion.value = 'conectado'
      void resincronizar()
    })
    conexion.alCerrar(() => {
      estadoConexion.value = 'desconectado'
    })
  }

  // ── Acciones públicas ──────────────────────────────────────────────────

  async function conectar(id: number): Promise<void> {
    desconectar()
    idPartida.value = id
    reiniciar()
    cargando.value = true
    estadoConexion.value = 'conectando'

    const hub = new PartidaHub()
    conexion = hub
    registrarManejadores(hub)

    try {
      await hub.iniciar()
      estadoConexion.value = 'conectado'
      const respuesta = await hub.unirseAPartida(id)
      if (!respuesta.exito || !respuesta.estado) {
        fallo.value = { tipo: 'servidor', mensaje: respuesta.error ?? '' }
        cargando.value = false
        return
      }
      ultimo.value = null
      aplicarEstado(respuesta.estado)
      orientacion.value = colorDeCliente(respuesta.estado.colorDelUsuario ?? 'White')
      cargando.value = false
      void cargarReplay(id)
    } catch {
      estadoConexion.value = 'desconectado'
      fallo.value = { tipo: 'red' }
      cargando.value = false
    }
  }

  function desconectar(): void {
    if (conexion) {
      void conexion.detener()
      conexion = null
    }
    estadoConexion.value = 'desconectado'
  }

  function tick(): void {
    ahoraMs.value = Date.now()
  }

  function girar(): void {
    orientacion.value = orientacion.value === 'w' ? 'b' : 'w'
  }

  function seleccionar(casilla: string): void {
    if (terminada.value || !esMiTurno.value) {
      seleccion.value = null
      return
    }

    const pieza = mapaPiezas.value.get(casilla)
    if (pieza && pieza.color === colorPropio.value) {
      seleccion.value = seleccion.value === casilla ? null : casilla
      return
    }

    const origen = seleccion.value
    const destino = destinosSeleccion.value.find((item) => item.casilla === casilla)
    if (origen && destino) {
      if (destino.promocion) {
        promocionPendiente.value = { origen, destino: casilla }
        return
      }
      void mover(origen, casilla)
      return
    }
    seleccion.value = null
  }

  function elegirPromocion(tipo: PiezaPromocion): void {
    const pendiente = promocionPendiente.value
    if (!pendiente) return
    promocionPendiente.value = null
    void mover(pendiente.origen, pendiente.destino, tipo)
  }

  function cancelarPromocion(): void {
    promocionPendiente.value = null
    seleccion.value = null
  }

  async function mover(
    origen: string,
    destino: string,
    promocion?: PiezaPromocion,
  ): Promise<void> {
    const hub = conexion
    const id = idPartida.value
    if (!hub || id === null) return
    seleccion.value = null
    try {
      const respuesta = await hub.realizarMovimiento({
        idPartida: id,
        origen,
        destino,
        promocion: promocion ?? null,
      })
      if (!respuesta.exito) {
        aviso.value = {
          tipo: 'rechazo',
          codigo: respuesta.codigoError,
          mensaje: respuesta.error ?? '',
        }
        return
      }
      if (respuesta.evento) aplicarMovimiento(respuesta.evento)
    } catch {
      aviso.value = { tipo: 'rechazo', codigo: null, mensaje: '' }
    }
  }

  function limpiarAviso(): void {
    aviso.value = null
  }

  async function abandonar(): Promise<void> {
    const hub = conexion
    const id = idPartida.value
    if (!hub || id === null || abandonando.value) return
    abandonando.value = true
    try {
      const respuesta = await hub.abandonarPartida(id)
      if (!respuesta.exito) {
        aviso.value = {
          tipo: 'rechazo',
          codigo: respuesta.codigoError,
          mensaje: respuesta.error ?? '',
        }
      }
    } catch {
      aviso.value = { tipo: 'rechazo', codigo: null, mensaje: '' }
    } finally {
      abandonando.value = false
    }
  }

  async function forzarCierre(): Promise<void> {
    const id = idPartida.value
    if (id === null || forzando.value) return
    forzando.value = true
    try {
      await forzarCierrePartida(id)
      if (estado.value) {
        estado.value = {
          ...estado.value,
          terminada: true,
          estado: 'Finalizada',
          resultado: 'Tablas',
          motivoFinalizacion: 'Tablas',
        }
      }
    } catch (err: unknown) {
      const msg = err instanceof ErrorBff ? err.message : ''
      aviso.value = { tipo: 'rechazo', codigo: null, mensaje: msg }
    } finally {
      forzando.value = false
    }
  }

  return {
    // estado
    idPartida,
    estado,
    piezas,
    jugadas,
    legales,
    reloj,
    seleccion,
    ultimo,
    promocionPendiente,
    orientacion,
    estadoConexion,
    cargando,
    abandonando,
    forzando,
    fallo,
    aviso,
    // derivados
    colorDelUsuario,
    colorPropio,
    turno,
    terminada,
    esJaque,
    esMiTurno,
    relojVivo,
    material,
    reyEnJaque,
    destinosSeleccion,
    // acciones
    conectar,
    desconectar,
    reiniciar,
    tick,
    girar,
    seleccionar,
    elegirPromocion,
    cancelarPromocion,
    abandonar,
    forzarCierre,
    limpiarAviso,
  }
})
