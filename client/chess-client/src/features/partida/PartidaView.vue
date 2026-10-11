<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { useI18n } from '@/shared/i18n'
import { usePartidaStore } from './store'
import type { ConjuntoPiezas } from './piezas'
import { lineasResultado, nombreColor } from './resultado'
import Tablero from './componentes/Tablero.vue'
import PanelEstado from './componentes/PanelEstado.vue'
import PanelMaterial from './componentes/PanelMaterial.vue'
import PanelJugadas from './componentes/PanelJugadas.vue'
import PromocionOverlay from './componentes/PromocionOverlay.vue'

const { t } = useI18n()
const ruta = useRoute()
const store = usePartidaStore()

const id = computed(() => Number(ruta.params.id))

const conjunto = ref<ConjuntoPiezas>(1)
const marcaFlash = ref(0)
const confirmandoAbandono = ref(false)
const confirmandoForzarCierre = ref(false)

let intervaloReloj: ReturnType<typeof setInterval> | null = null
let temporizadorAviso: ReturnType<typeof setTimeout> | null = null

onMounted(() => {
  intervaloReloj = setInterval(() => store.tick(), 250)
  void store.conectar(id.value)
})

onUnmounted(() => {
  if (intervaloReloj) clearInterval(intervaloReloj)
  if (temporizadorAviso) clearTimeout(temporizadorAviso)
  store.desconectar()
})

// Re-dispara la animación de "última jugada" en cada movimiento.
watch(
  () => store.ultimo,
  () => {
    marcaFlash.value += 1
  },
)

// Los avisos de rechazo se desvanecen solos; los de conexión del rival se quedan.
watch(
  () => store.aviso,
  (aviso) => {
    if (temporizadorAviso) clearTimeout(temporizadorAviso)
    if (aviso?.tipo === 'rechazo') {
      temporizadorAviso = setTimeout(() => store.limpiarAviso(), 4000)
    }
  },
)

const textoConexion = computed(() => {
  switch (store.estadoConexion) {
    case 'conectado':
      return t('partida.conectado')
    case 'desconectado':
      return t('partida.desconectado')
    default:
      return t('partida.reconectando')
  }
})

const textoFallo = computed(() => {
  const fallo = store.fallo
  if (!fallo) return ''
  if (fallo.tipo === 'red') return t('partida.errorRed')
  return fallo.mensaje || t('partida.errorRed')
})

function mensajeRechazo(codigo: string | null, mensaje: string): string {
  switch (codigo) {
    case 'TurnoIncorrecto':
      return t('partida.error.turno')
    case 'MovimientoIlegal':
    case 'MovimientoMalFormado':
    case 'CasillaInvalida':
      return t('partida.error.ilegal')
    case 'PartidaTerminada':
    case 'PartidaNoEnCurso':
      return t('partida.error.terminada')
    default:
      return mensaje || t('partida.error.generico')
  }
}

const avisoTexto = computed(() => {
  const aviso = store.aviso
  if (!aviso) return ''
  if (aviso.tipo === 'rivalDesconectado') {
    return t('partida.rivalDesconectado', { segundos: String(aviso.segundos) })
  }
  if (aviso.tipo === 'rivalReconectado') return t('partida.rivalReconectado')
  return mensajeRechazo(aviso.codigo, aviso.mensaje)
})

const tableroRef = ref<InstanceType<typeof Tablero> | null>(null)
const mostrarOverlayFin = ref(true)
const tituloScramble = ref('')
const iconosActivos = ref<Set<number>>(new Set())

const IC_FIN: Record<string, number[]> = {
  win: [10, 16, 22, 18, 14],
  loss: [0, 6, 12, 18, 24, 4, 8, 16, 20],
  draw: [5, 6, 7, 8, 9, 15, 16, 17, 18, 19],
  cancel: [4, 8, 12, 16, 20],
}

const tipoFin = computed<'win' | 'loss' | 'draw' | 'cancel'>(() => {
  if (!store.estado || !store.estado.terminada) return 'draw'
  if (store.estado.resultado === 'Tablas') return 'draw'
  const ganador = store.estado.resultado === 'VictoriaBlancas' ? 'w' : 'b'
  return ganador === store.colorPropio ? 'win' : 'loss'
})

const tituloFin = computed(() => {
  switch (tipoFin.value) {
    case 'win':
      return `[${t('partida.victoria')}]`
    case 'loss':
      return `[${t('partida.derrota')}]`
    case 'cancel':
      return `[${t('partida.cancelada')}]`
    default:
      return `[${t('partida.tablas')}]`
  }
})

const subtituloFin = computed(() => {
  if (!store.estado || !store.estado.terminada) return ''
  return textoFin.value.join(' · ')
})

watch(
  () => store.estado?.terminada,
  (terminada) => {
    if (terminada) {
      mostrarOverlayFin.value = true
      const k = tipoFin.value
      const txt = tituloFin.value

      // Efecto Nothing Scramble
      let f = 0
      const ch = '█▓▒░#@%&'
      const iv = setInterval(() => {
        f++
        tituloScramble.value = [...txt]
          .map((c, i) => (c === '\n' || c === ' ' || i < f * 0.9 ? c : ch[(Math.random() * ch.length) | 0]))
          .join('')
        if (f * 0.9 > txt.length) {
          clearInterval(iv)
          tituloScramble.value = txt
        }
      }, 45)

      // Animación de la matriz 5x5
      iconosActivos.value = new Set()
      const puntos = IC_FIN[k] ?? []
      puntos.forEach((n, j) => {
        setTimeout(() => {
          iconosActivos.value.add(n)
        }, j * 80)
      })

      // Efecto del tablero (fuegos / caída / escaneo)
      const casillaRey = store.piezas.find((p) => p.tipo === 'k' && p.color === store.colorPropio)?.casilla
      tableroRef.value?.dispararFin(k, casillaRey)
    }
  },
)

const textoFin = computed(() => {
  if (!store.estado || !store.estado.terminada) return []
  return lineasResultado(
    store.estado.motivoFinalizacion,
    store.estado.resultado,
    t,
  )
})

function alternarEstilo(): void {
  conjunto.value = ((conjunto.value % 4) + 1) as ConjuntoPiezas
}

function reintentar(): void {
  void store.conectar(id.value)
}

function confirmarAbandono(): void {
  confirmandoAbandono.value = false
  void store.abandonar()
}

function ejecutarForzarCierre(): void {
  confirmandoForzarCierre.value = false
  void store.forzarCierre()
}
</script>

<template>
  <section class="partida">
    <div v-if="store.cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="label">{{ t('partida.cargando') }}</p>
    </div>

    <div v-else-if="store.fallo" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="label">{{ textoFallo }}</p>
      <button class="btn btn--fantasma" type="button" @click="reintentar">
        {{ t('partida.reintentar') }}
      </button>
      <RouterLink class="btn btn--fantasma" :to="{ name: 'sala' }">
        {{ t('partida.volver') }}
      </RouterLink>
    </div>

    <template v-else-if="store.estado">
      <header class="partida__cab">
        <div>
          <p class="label">{{ t('partida.etiqueta') }} · #{{ store.estado.codigo }}</p>
          <h1 class="titulo">{{ t('partida.titulo') }}</h1>
        </div>
        <div class="partida__meta">
          <span
            class="estado-conexion mono"
            :class="`estado-conexion--${store.estadoConexion}`"
          >
            {{ textoConexion }}
          </span>
          <span v-if="store.colorPropio" class="mono partida__color">
            {{ t('partida.juegasCon', { color: nombreColor(store.colorPropio, t) }) }}
          </span>
        </div>
      </header>

      <div v-if="avisoTexto" class="panel-alerta panel-alerta--aviso" role="status">
        <span class="status-dot status-dot--acento" />
        <p class="label">{{ avisoTexto }}</p>
      </div>

      <div class="partida__cuerpo">
        <div class="boardwrap">
          <Tablero
            ref="tableroRef"
            :piezas="store.piezas"
            :orientacion="store.orientacion"
            :seleccion="store.seleccion"
            :destinos="store.destinosSeleccion"
            :ultimo="store.ultimo"
            :rey-en-jaque="store.reyEnJaque"
            :conjunto="conjunto"
            :marca-flash="marcaFlash"
            @seleccionar="store.seleccionar"
          >
            <!-- Overlay de Fin de Partida Nothing -->
            <div v-if="store.terminada && mostrarOverlayFin" class="over on">
              <div class="ov" role="status">
                <div class="mxo" aria-hidden="true">
                  <i
                    v-for="idx in 25"
                    :key="idx"
                    :class="{
                      on: iconosActivos.has(idx - 1),
                      rd: tipoFin === 'loss' && iconosActivos.has(idx - 1),
                    }"
                  />
                </div>
                <div class="over__txt">{{ tituloScramble || tituloFin }}</div>
                <div class="ovs">{{ subtituloFin }}</div>
                <div class="btns-over">
                  <RouterLink class="btn btn--primario" :to="{ name: 'sala' }">
                    {{ t('partida.nuevaPartida') }}
                  </RouterLink>
                  <button
                    class="btn btn--fantasma"
                    type="button"
                    @click="mostrarOverlayFin = false"
                  >
                    {{ t('partida.verTablero') }}
                  </button>
                </div>
              </div>
            </div>

            <PromocionOverlay
              v-if="store.promocionPendiente && store.colorPropio"
              :color="store.colorPropio"
              :conjunto="conjunto"
              @elegir="store.elegirPromocion"
              @cancelar="store.cancelarPromocion"
            />
          </Tablero>
        </div>

        <aside class="panel">
          <PanelEstado
            :turno="store.turno"
            :es-mi-turno="store.esMiTurno"
            :es-jaque="store.esJaque"
            :terminada="store.terminada"
            :resultado="store.estado.resultado"
            :motivo="store.estado.motivoFinalizacion"
            :reloj-vivo="store.relojVivo"
          />

          <PanelMaterial
            v-if="store.material"
            :material="store.material"
            :conjunto="conjunto"
          />

          <PanelJugadas :jugadas="store.jugadas" />

          <div class="btns">
            <button class="btn" type="button" @click="store.girar()">
              {{ t('partida.girar') }}
            </button>
            <button class="btn" type="button" @click="alternarEstilo">
              {{ t('partida.estilo', { n: conjunto }) }}
            </button>
            <button
              v-if="!store.terminada"
              class="btn btn--peligro"
              type="button"
              :disabled="store.abandonando"
              @click="confirmandoAbandono = true"
            >
              {{ t('partida.abandonar') }}
            </button>
            <button
              v-if="!store.terminada"
              class="btn btn--fantasma"
              type="button"
              :disabled="store.forzando"
              @click="confirmandoForzarCierre = true"
            >
              {{ t('partida.forzarCierre') }}
            </button>
            <button
              v-if="store.terminada && !mostrarOverlayFin"
              class="btn btn--fantasma"
              type="button"
              @click="mostrarOverlayFin = true"
            >
              {{ t('partida.verResultado') }}
            </button>
            <RouterLink
              v-if="store.terminada"
              class="btn btn--primario"
              :to="{ name: 'sala' }"
            >
              {{ t('partida.nuevaPartida') }}
            </RouterLink>
          </div>

          <div v-if="confirmandoAbandono" class="confirmar" role="alertdialog">
            <p class="mono">{{ t('partida.abandonarTitulo') }}</p>
            <div class="btns">
              <button
                class="btn btn--peligro"
                type="button"
                :disabled="store.abandonando"
                @click="confirmarAbandono"
              >
                {{ t('partida.abandonarSi') }}
              </button>
              <button
                class="btn btn--fantasma"
                type="button"
                @click="confirmandoAbandono = false"
              >
                {{ t('partida.abandonarNo') }}
              </button>
            </div>
          </div>

          <div v-if="confirmandoForzarCierre" class="confirmar" role="alertdialog">
            <p class="mono">{{ t('partida.forzarCierreTitulo') }}</p>
            <p class="vista__desc" style="font-size: 11px; margin-bottom: 12px; color: var(--t3)">
              {{ t('partida.forzarCierreTip') }}
            </p>
            <div class="btns">
              <button
                class="btn btn--peligro"
                type="button"
                :disabled="store.forzando"
                @click="ejecutarForzarCierre"
              >
                {{ t('partida.forzarCierreSi') }}
              </button>
              <button
                class="btn btn--fantasma"
                type="button"
                @click="confirmandoForzarCierre = false"
              >
                {{ t('partida.abandonarNo') }}
              </button>
            </div>
          </div>
        </aside>
      </div>
    </template>

    <div v-else class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="label">{{ t('partida.desconectado') }}</p>
      <button class="btn btn--fantasma" type="button" @click="reintentar">
        {{ t('partida.reintentar') }}
      </button>
    </div>
  </section>
</template>
