import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr'
import type { HubConnection } from '@microsoft/signalr'
import { HUB_URL } from './config'
import { CLAVE_TOKEN } from './http'

/**
 * Transporte SignalR del tablero (`/hubs/chess`). Refleja el contrato del hub
 * (`ChessHub`): el cliente solo envía origen/destino/promoción y recibe el
 * estado autoritativo (FEN, turno, reloj, resultado). No contiene reglas de
 * ajedrez.
 *
 * Nota de nombres: ASP.NET Core **no** recorta el sufijo `Async` de los métodos
 * del hub, así que se invocan como `RealizarMovimientoAsync`, etc. (verificado
 * contra el BFF en ejecución).
 */

export type ColorPartida = 'White' | 'Black'
export type TurnoPartida = 'White' | 'Black'
export type EstadoPartidaCliente = 'Pendiente' | 'EnCurso' | 'Finalizada'
export type ResultadoPartida =
  | 'VictoriaBlancas'
  | 'VictoriaNegras'
  | 'Tablas'
export type MotivoFinalizacion =
  | 'JaqueMate'
  | 'Abandono'
  | 'TiempoAgotado'
  | 'Tablas'

export interface EstadoRelojServidor {
  tiempoBlancoRestante: number
  tiempoNegroRestante: number
  colorActivo: string | null
  fechaServidor: string
}

export interface EstadoPartidaServidor {
  idPartida: number
  codigo: string
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  motivoFinalizacion: MotivoFinalizacion | null
  colorDelUsuario: ColorPartida | null
  turno: TurnoPartida
  fen: string
  halfmoveClock: number
  fullmoveNumber: number
  esJaque: boolean
  terminada: boolean
  movimientosLegales: string[]
  reloj: EstadoRelojServidor | null
}

export interface MovimientoAplicado {
  idPartida: number
  numero: number
  notacion: string
  idUsuario: number
  color: ColorPartida
  fen: string
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  motivoFinalizacion: MotivoFinalizacion | null
  turno: TurnoPartida
  esJaque: boolean
  movimientosLegales: string[]
}

export interface EstadoRelojActualizado {
  idPartida: number
  tiempoBlancoRestante: number
  tiempoNegroRestante: number
  colorActivo: string | null
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  fechaServidor: string
}

export interface RelojAgotado {
  idPartida: number
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  motivoFinalizacion: MotivoFinalizacion | null
  colorPerdedorPorTiempo: ColorPartida
  fen: string
  fechaServidor: string
}

export interface PartidaFinalizadaEvento {
  idPartida: number
  estado: EstadoPartidaCliente
  resultado: ResultadoPartida | null
  motivoFinalizacion: MotivoFinalizacion | null
  colorGanador: ColorPartida | null
  idUsuarioAbandono: number
  fechaServidor: string
}

export interface JugadorDesconectado {
  idPartida: number
  idUsuario: number
  color: ColorPartida
  segundosGracia: number
  fechaServidor: string
}

export interface JugadorReconectado {
  idPartida: number
  idUsuario: number
  color: ColorPartida
  fechaServidor: string
}

export interface SesionRevocada {
  motivo: string
  fechaServidor: string
}

export interface MoverPiezaSolicitud {
  idPartida: number
  origen: string
  destino: string
  promocion?: string | null
}

export interface RespuestaEntradaPartida {
  exito: boolean
  error: string | null
  estado: EstadoPartidaServidor | null
}

export interface RespuestaMovimiento {
  exito: boolean
  error: string | null
  codigoError: string | null
  evento: MovimientoAplicado | null
}

export interface RespuestaAbandono {
  exito: boolean
  error: string | null
  codigoError: string | null
}

/** Estado de la conexión, ya traducido del enum de SignalR para la UI. */
export type EstadoConexion =
  | 'desconectado'
  | 'conectando'
  | 'conectado'
  | 'reconectando'

const REINTENTOS = [0, 1000, 2000, 5000, 10000, 15000]

export class PartidaHub {
  private readonly conexion: HubConnection

  constructor() {
    this.conexion = new HubConnectionBuilder()
      .withUrl(HUB_URL, {
        // Lee el token de cada intento (puede cambiar tras renovarlo).
        accessTokenFactory: () => localStorage.getItem(CLAVE_TOKEN) ?? '',
      })
      .withAutomaticReconnect(REINTENTOS)
      .configureLogging(LogLevel.Warning)
      .build()
  }

  get estado(): EstadoConexion {
    switch (this.conexion.state) {
      case HubConnectionState.Connected:
        return 'conectado'
      case HubConnectionState.Connecting:
        return 'conectando'
      case HubConnectionState.Reconnecting:
        return 'reconectando'
      default:
        return 'desconectado'
    }
  }

  iniciar(): Promise<void> {
    return this.conexion.start()
  }

  detener(): Promise<void> {
    return this.conexion.stop()
  }

  unirseAPartida(idPartida: number): Promise<RespuestaEntradaPartida> {
    return this.conexion.invoke<RespuestaEntradaPartida>(
      'UnirseAPartidaAsync',
      idPartida,
    )
  }

  realizarMovimiento(
    solicitud: MoverPiezaSolicitud,
  ): Promise<RespuestaMovimiento> {
    return this.conexion.invoke<RespuestaMovimiento>(
      'RealizarMovimientoAsync',
      solicitud,
    )
  }

  abandonarPartida(idPartida: number): Promise<RespuestaAbandono> {
    return this.conexion.invoke<RespuestaAbandono>(
      'AbandonarPartidaAsync',
      idPartida,
    )
  }

  alMovimiento(manejador: (evento: MovimientoAplicado) => void): void {
    this.conexion.on('MovimientoAplicado', manejador)
  }

  alReloj(manejador: (evento: EstadoRelojActualizado) => void): void {
    this.conexion.on('EstadoRelojActualizado', manejador)
  }

  alRelojAgotado(manejador: (evento: RelojAgotado) => void): void {
    this.conexion.on('RelojAgotado', manejador)
  }

  alPartidaFinalizada(
    manejador: (evento: PartidaFinalizadaEvento) => void,
  ): void {
    this.conexion.on('PartidaFinalizada', manejador)
  }

  alPartidaAbandonada(
    manejador: (evento: PartidaFinalizadaEvento) => void,
  ): void {
    this.conexion.on('PartidaAbandonada', manejador)
  }

  alJugadorDesconectado(manejador: (evento: JugadorDesconectado) => void): void {
    this.conexion.on('JugadorDesconectado', manejador)
  }

  alJugadorReconectado(manejador: (evento: JugadorReconectado) => void): void {
    this.conexion.on('JugadorReconectado', manejador)
  }

  alSesionRevocada(manejador: (evento: SesionRevocada) => void): void {
    this.conexion.on('SesionRevocada', manejador)
  }

  alReconectar(manejador: () => void): void {
    this.conexion.onreconnected(() => manejador())
  }

  alReconectando(manejador: (error?: Error) => void): void {
    this.conexion.onreconnecting((error) => manejador(error))
  }

  alCerrar(manejador: (error?: Error) => void): void {
    this.conexion.onclose((error) => manejador(error))
  }
}
