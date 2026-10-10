<script setup lang="ts">
import { computed, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'
import { ErrorBff } from '@/shared/bff/http'

const { t } = useI18n()
const sesion = useSesionStore()
const router = useRouter()

const actual = ref('')
const nueva = ref('')
const confirmar = ref('')

const mostrarActual = ref(false)
const mostrarNueva = ref(false)
const mostrarConfirmar = ref(false)

const confirmarTouched = ref(false)
const guardando = ref(false)
const guardadoExito = ref(false)
const errorMensaje = ref('')

const cerrandoSesion = ref(false)
const cerrandoTodo = ref(false)
const confirmandoCerrarTodo = ref(false)

/** Monograma de 2 letras a partir del nombre del usuario */
const mono = computed(() => {
  const n = sesion.usuario?.nombre ?? ''
  const parts = n.trim().split(/\s+/)
  if (parts.length >= 2) return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
  return n.slice(0, 2).toUpperCase() || '?'
})

/** Reglas de validación de contraseña */
const r1Ok = computed(() => nueva.value.length >= 8 && nueva.value.length <= 128)
const r1Bad = computed(() => nueva.value.length > 0 && !r1Ok.value)

const r2Ok = computed(() => nueva.value.length > 0 && nueva.value === confirmar.value)
const r2Bad = computed(
  () => confirmarTouched.value && confirmar.value.length > 0 && nueva.value !== confirmar.value,
)

const r3Ok = computed(
  () => nueva.value.length > 0 && actual.value.length > 0 && nueva.value !== actual.value,
)
const r3Bad = computed(
  () => nueva.value.length > 0 && actual.value.length > 0 && nueva.value === actual.value,
)

const valido = computed(() => Boolean(actual.value && r1Ok.value && r2Ok.value && r3Ok.value))

/** Texto de estado para el formulario de cambiar contraseña */
const estadoTexto = computed(() => {
  if (guardando.value) return t('cuenta.guardando')
  if (guardadoExito.value) return t('cuenta.guardado')
  if (errorMensaje.value) return errorMensaje.value
  return ''
})

function limpiarMensajes(): void {
  errorMensaje.value = ''
  guardadoExito.value = false
}

function onConfirmarInput(): void {
  confirmarTouched.value = true
  limpiarMensajes()
}

async function cambiar(): Promise<void> {
  if (!valido.value || guardando.value) return

  limpiarMensajes()
  guardando.value = true

  try {
    await sesion.cambiarContrasena(actual.value, nueva.value)
    guardadoExito.value = true
    actual.value = ''
    nueva.value = ''
    confirmar.value = ''
    confirmarTouched.value = false
  } catch (e) {
    errorMensaje.value = e instanceof ErrorBff ? e.message : t('auth.error.generico')
  } finally {
    guardando.value = false
  }
}

async function salir(): Promise<void> {
  if (cerrandoSesion.value) return
  cerrandoSesion.value = true
  try {
    await sesion.salir()
    await router.replace({ name: 'login' })
  } finally {
    cerrandoSesion.value = false
  }
}

async function salirDeTodo(): Promise<void> {
  if (cerrandoTodo.value) return
  cerrandoTodo.value = true
  try {
    await sesion.salirDeTodo()
    await router.replace({ name: 'login' })
  } finally {
    cerrandoTodo.value = false
  }
}
</script>

<template>
  <div class="cuenta-main">
    <div class="wrap">
      <h1>{{ t('cuenta.titulo') }}</h1>

      <!-- Sección Identidad -->
      <section :aria-label="t('cuenta.identidad')">
        <div class="sh">
          <h2>{{ t('cuenta.identidad') }}</h2>
        </div>
        <div class="card">
          <div class="id">
            <div class="mg">{{ mono }}</div>
            <div>
              <b>{{ sesion.usuario?.nombre?.toUpperCase() }}</b>
              <span>{{ sesion.usuario?.correo }}</span>
            </div>
          </div>
        </div>
      </section>

      <!-- Sección Cambiar contraseña -->
      <section :aria-label="t('cuenta.cambiarContrasena')">
        <div class="sh">
          <h2>{{ t('cuenta.cambiarContrasena') }}</h2>
        </div>
        <form class="card" novalidate @submit.prevent="cambiar">
          <div class="f">
            <label class="lbl" for="cur">{{ t('cuenta.actual') }}</label>
            <div class="in">
              <input
                id="cur"
                v-model="actual"
                :type="mostrarActual ? 'text' : 'password'"
                autocomplete="current-password"
                @input="limpiarMensajes"
              />
              <button
                type="button"
                class="eye"
                :aria-label="mostrarActual ? t('cuenta.ocultar') : t('cuenta.mostrar')"
                :aria-pressed="mostrarActual"
                @click="mostrarActual = !mostrarActual"
              >
                <svg v-if="!mostrarActual" class="i" viewBox="0 0 24 24">
                  <path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
                <svg v-else class="i" viewBox="0 0 24 24">
                  <path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z" />
                  <circle cx="12" cy="12" r="3" />
                  <path d="M4 4l16 16" />
                </svg>
              </button>
            </div>
          </div>

          <div class="f">
            <label class="lbl" for="nw">{{ t('cuenta.nueva') }}</label>
            <div class="in">
              <input
                id="nw"
                v-model="nueva"
                :type="mostrarNueva ? 'text' : 'password'"
                autocomplete="new-password"
                aria-describedby="rules"
                @input="limpiarMensajes"
              />
              <button
                type="button"
                class="eye"
                :aria-label="mostrarNueva ? t('cuenta.ocultar') : t('cuenta.mostrar')"
                :aria-pressed="mostrarNueva"
                @click="mostrarNueva = !mostrarNueva"
              >
                <svg v-if="!mostrarNueva" class="i" viewBox="0 0 24 24">
                  <path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
                <svg v-else class="i" viewBox="0 0 24 24">
                  <path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z" />
                  <circle cx="12" cy="12" r="3" />
                  <path d="M4 4l16 16" />
                </svg>
              </button>
            </div>
          </div>

          <div class="f">
            <label class="lbl" for="rp">{{ t('cuenta.repetir') }}</label>
            <div class="in">
              <input
                id="rp"
                v-model="confirmar"
                :type="mostrarConfirmar ? 'text' : 'password'"
                autocomplete="new-password"
                aria-describedby="rules"
                @input="onConfirmarInput"
              />
              <button
                type="button"
                class="eye"
                :aria-label="mostrarConfirmar ? t('cuenta.ocultar') : t('cuenta.mostrar')"
                :aria-pressed="mostrarConfirmar"
                @click="mostrarConfirmar = !mostrarConfirmar"
              >
                <svg v-if="!mostrarConfirmar" class="i" viewBox="0 0 24 24">
                  <path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
                <svg v-else class="i" viewBox="0 0 24 24">
                  <path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z" />
                  <circle cx="12" cy="12" r="3" />
                  <path d="M4 4l16 16" />
                </svg>
              </button>
            </div>
          </div>

          <ul id="rules" class="rules">
            <li :class="{ ok: r1Ok, er: r1Bad }">{{ t('cuenta.regla1') }}</li>
            <li :class="{ ok: r2Ok, er: r2Bad }">{{ t('cuenta.regla2') }}</li>
            <li :class="{ ok: r3Ok, er: r3Bad }">{{ t('cuenta.regla3') }}</li>
          </ul>

          <div class="act">
            <button class="pb pri" type="submit" :disabled="!valido || guardando">
              {{ t('cuenta.guardar') }}
            </button>
            <span
              v-if="estadoTexto"
              class="st"
              :class="{ er: !!errorMensaje }"
              role="status"
              aria-live="polite"
            >
              {{ estadoTexto }}
            </span>
          </div>
        </form>
      </section>

      <!-- Sección Sesiones -->
      <section :aria-label="t('cuenta.sesiones')">
        <div class="sh">
          <h2>{{ t('cuenta.sesiones') }}</h2>
        </div>
        <div class="card">
          <div class="rowx">
            <div>
              <b>{{ t('cuenta.esteDispositivo') }}</b>
              <p>{{ t('cuenta.esteDispositivoDesc') }}</p>
            </div>
            <div class="ctl">
              <button class="pb" type="button" :disabled="cerrandoSesion" @click="salir">
                {{ cerrandoSesion ? t('cuenta.cerrando') : t('cuenta.cerrarSesion') }}
              </button>
            </div>
          </div>

          <div class="rowx">
            <div>
              <b>{{ t('cuenta.todosDispositivos') }}</b>
              <p>{{ t('cuenta.todosDispositivosDesc') }}</p>
            </div>
            <div class="ctl">
              <template v-if="!confirmandoCerrarTodo">
                <button
                  class="pb"
                  type="button"
                  :disabled="cerrandoTodo"
                  @click="confirmandoCerrarTodo = true"
                >
                  {{ cerrandoTodo ? t('cuenta.cerrando') : t('cuenta.cerrarEnTodos') }}
                </button>
              </template>
              <template v-else>
                <button
                  class="pb"
                  type="button"
                  :disabled="cerrandoTodo"
                  @click="confirmandoCerrarTodo = false"
                >
                  {{ t('cuenta.cancelar') }}
                </button>
                <button
                  class="pb pri"
                  type="button"
                  :disabled="cerrandoTodo"
                  @click="salirDeTodo"
                >
                  {{ cerrandoTodo ? t('cuenta.cerrando') : t('cuenta.confirmarAccion') }}
                </button>
              </template>
            </div>
          </div>
        </div>
      </section>
    </div>
  </div>
</template>

<style scoped>
.cuenta-main,
.wrap {
  display: block;
  height: auto;
  overflow: visible;
}

.cuenta-main {
  width: 100%;
  max-width: 992px;
  padding: 40px 32px 64px;
}

.wrap {
  max-width: 640px;
}

.wrap > section,
.card,
form {
  flex: none;
  height: auto;
  min-height: auto;
}

h1 {
  font: 800 clamp(28px, 4vw, 40px) / 1.1 'Doto', monospace;
  letter-spacing: 0.02em;
  text-transform: uppercase;
  margin-bottom: var(--sec, 32px);
}

section {
  display: block;
  margin-bottom: var(--sec, 32px);
  height: auto;
}

.sh {
  padding-bottom: 12px;
  margin-bottom: 16px;
  border-bottom: 1px solid var(--bd);
}

.sh h2 {
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.card {
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 20px;
  height: auto;
  min-height: auto;
}

.id {
  display: flex;
  gap: 16px;
  align-items: center;
  height: auto;
}

.id .mg {
  width: 56px;
  height: 56px;
  font-size: 20px;
  border: 1px solid var(--t1);
  display: grid;
  place-items: center;
  font-family: 'Doto', monospace;
  font-weight: 800;
  flex: none;
}

.id b {
  display: block;
  font: 700 18px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  margin-bottom: 4px;
}

.id span {
  font: 400 13px 'Space Grotesk', sans-serif;
  color: var(--t2);
}

.f {
  margin-bottom: 20px;
}

.f label {
  display: block;
  margin-bottom: 8px;
}

.lbl {
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

.in {
  position: relative;
}

.in input {
  width: 100%;
  height: 44px;
  border-radius: 12px;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  padding: 0 48px 0 16px;
  font: 400 14px 'Space Grotesk', sans-serif;
  letter-spacing: 0.04em;
  transition: border-color 0.2s var(--fl);
}

.in input:hover {
  border-color: var(--t3);
}

.in input:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

.in input:-webkit-autofill,
.in input:-webkit-autofill:focus {
  -webkit-text-fill-color: var(--t1);
  box-shadow: 0 0 0 1000px var(--bg) inset;
  caret-color: var(--t1);
  transition: background-color 99999s;
}

.eye {
  position: absolute;
  right: 4px;
  top: 4px;
  width: 36px;
  height: 36px;
  border-radius: 50%;
  border: 0;
  background: transparent;
  color: var(--t2);
  display: grid;
  place-items: center;
  cursor: pointer;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
}

.eye:hover {
  background: var(--bd);
  color: var(--t1);
}

.eye:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: -2px;
}

svg.i {
  width: 18px;
  height: 18px;
  fill: none;
  stroke: currentColor;
  stroke-width: 1.5;
  stroke-linecap: round;
  stroke-linejoin: round;
  flex: none;
}

.rules {
  list-style: none;
  padding: 0;
  display: grid;
  gap: 8px;
  margin: 4px 0 24px;
}

.rules li {
  display: flex;
  align-items: center;
  gap: 10px;
  font: 400 13px 'Space Grotesk', sans-serif;
  color: var(--t3);
}

.rules li::before {
  content: "";
  width: 8px;
  height: 8px;
  border-radius: 50%;
  box-shadow: inset 0 0 0 1px var(--bd2);
  flex: none;
}

.rules li.ok {
  color: var(--t1);
}

.rules li.ok::before {
  background: var(--t1);
  box-shadow: none;
}

.rules li.er {
  color: var(--t3);
}

.rules li.er::before {
  background: var(--red);
  box-shadow: none;
}

.act {
  display: flex;
  align-items: center;
  gap: 16px;
}

.pb {
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  height: 40px;
  padding: 0 20px;
  border-radius: 999px;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  white-space: nowrap;
  flex: none;
  min-width: max-content;
  box-sizing: border-box;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
}

.pb:hover:not(:disabled) {
  background: var(--t1);
  color: var(--bg);
}

.pb:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

.pb:disabled {
  color: var(--t3);
  border-color: var(--bd2);
  cursor: not-allowed;
}

.pb.pri {
  background: var(--t1);
  color: var(--bg);
  border-color: var(--t1);
}

.pb.pri:hover:not(:disabled) {
  background: transparent;
  color: var(--t1);
}

.pb.pri:disabled {
  background: transparent;
  color: var(--t3);
  border: 1px solid var(--bd2);
  cursor: not-allowed;
}

.st {
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t2);
}

.st.er {
  color: var(--red);
}

.rowx {
  display: flex;
  align-items: center;
  gap: 20px;
  padding: 20px 0;
  border-top: 1px solid var(--bd);
  height: auto;
}

.rowx:first-child {
  border-top: 0;
  padding-top: 0;
}

.rowx:last-child {
  padding-bottom: 0;
}

.rowx > div:first-child {
  flex: 1;
  min-width: 0;
}

.rowx b {
  display: block;
  font: 700 12px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 4px;
}

.rowx p {
  font: 400 13px / 1.4 'Space Grotesk', sans-serif;
  color: var(--t2);
}

.rowx .ctl {
  margin-left: auto;
  display: flex;
  align-items: center;
  gap: 8px;
  flex: none;
  flex-shrink: 0;
}

@media (max-width: 640px) {
  .cuenta-main {
    padding-left: 20px;
    padding-right: 20px;
  }

  .rowx {
    flex-direction: column;
    align-items: flex-start;
  }

  .rowx .ctl {
    margin-left: 0;
  }
}
</style>
