<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { Eye, EyeOff } from 'lucide-vue-next'
import { useI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'
import { ErrorBff } from '@/shared/bff/http'
import IdiomaToggle from '@/shared/components/IdiomaToggle.vue'
import TemaToggle from '@/shared/components/TemaToggle.vue'

type Modo = 'entrar' | 'registro'

const { t } = useI18n()
const sesion = useSesionStore()
const ruta = useRoute()
const router = useRouter()

const modo = ref<Modo>('entrar')
const nombre = ref('')
const correo = ref('')
const contrasena = ref('')
const repetirContrasena = ref('')
const verContrasena = ref(false)
const verRepetirContrasena = ref(false)
const enviando = ref(false)
const error = ref('')

const reglaLongitudOk = computed(
  () => contrasena.value.length >= 8 && contrasena.value.length <= 128,
)
const reglaCoincidenOk = computed(
  () => contrasena.value.length > 0 && contrasena.value === repetirContrasena.value,
)

const puedeEnviar = computed(() => {
  if (enviando.value) return false
  const e = correo.value.trim()
  const p = contrasena.value
  if (modo.value === 'entrar') {
    return Boolean(e && p)
  }
  return Boolean(
    nombre.value.trim().length >= 2 && e && reglaLongitudOk.value && reglaCoincidenOk.value,
  )
})

watch(modo, () => {
  error.value = ''
})

async function enviar(): Promise<void> {
  if (!puedeEnviar.value) return
  error.value = ''

  enviando.value = true
  try {
    if (modo.value === 'entrar') {
      await sesion.entrar(correo.value, contrasena.value)
    } else {
      await sesion.registrar(nombre.value, correo.value, contrasena.value)
    }
    const destino = typeof ruta.query.destino === 'string' ? ruta.query.destino : '/'
    await router.replace(destino)
  } catch (e) {
    error.value = e instanceof ErrorBff ? e.message : t('auth.error.generico')
  } finally {
    enviando.value = false
  }
}
</script>

<template>
  <div class="page">
    <div class="box">
      <header>
        <div class="mg" aria-hidden="true">
          <svg viewBox="0 0 45 45">
            <path d="M13 35c0-9 3-13 9-18l-4-3 5-7c9 2 15 10 15 28z" />
          </svg>
        </div>
        <div class="wm">{{ t('app.nombre') }}</div>
        <span class="sp" />
        <IdiomaToggle />
        <TemaToggle />
      </header>

      <h1>{{ t('auth.acceso') }}</h1>
      <p class="lead">{{ t('auth.lead') }}</p>

      <form class="card" novalidate @submit.prevent="enviar">
        <div class="tabs" role="tablist">
          <button
            type="button"
            class="tab"
            role="tab"
            :aria-selected="modo === 'entrar'"
            @click="modo = 'entrar'"
          >
            {{ t('auth.tabs.entrar') }}
          </button>
          <button
            type="button"
            class="tab"
            role="tab"
            :aria-selected="modo === 'registro'"
            @click="modo = 'registro'"
          >
            {{ t('auth.tabs.registro') }}
          </button>
        </div>

        <!-- Nombre (solo registro) -->
        <div v-if="modo === 'registro'" class="f">
          <div class="r">
            <label class="lbl" for="nm">{{ t('auth.nombre') }}</label>
          </div>
          <div class="in">
            <input
              id="nm"
              v-model.trim="nombre"
              type="text"
              autocomplete="name"
              minlength="2"
              maxlength="100"
              required
            />
          </div>
        </div>

        <!-- Correo -->
        <div class="f">
          <div class="r">
            <label class="lbl" for="em">{{ t('auth.correo') }}</label>
          </div>
          <div class="in">
            <input
              id="em"
              v-model.trim="correo"
              type="email"
              autocomplete="username"
              inputmode="email"
              maxlength="150"
              required
            />
          </div>
        </div>

        <!-- Contraseña -->
        <div class="f">
          <div class="r">
            <label class="lbl" for="pw">{{ t('auth.contrasena') }}</label>
          </div>
          <div class="in pw">
            <input
              id="pw"
              v-model="contrasena"
              :type="verContrasena ? 'text' : 'password'"
              :autocomplete="modo === 'registro' ? 'new-password' : 'current-password'"
              minlength="8"
              maxlength="128"
              required
            />
            <button
              type="button"
              class="eye"
              :aria-label="verContrasena ? t('cuenta.ocultar') : t('cuenta.mostrar')"
              :aria-pressed="verContrasena"
              @click="verContrasena = !verContrasena"
            >
              <EyeOff v-if="verContrasena" :size="18" :stroke-width="1.5" />
              <Eye v-else :size="18" :stroke-width="1.5" />
            </button>
          </div>
        </div>

        <!-- Repetir Contraseña (solo registro) -->
        <div v-if="modo === 'registro'" class="f">
          <div class="r">
            <label class="lbl" for="p2">{{ t('cuenta.repetir') }}</label>
          </div>
          <div class="in pw">
            <input
              id="p2"
              v-model="repetirContrasena"
              :type="verRepetirContrasena ? 'text' : 'password'"
              autocomplete="new-password"
              required
            />
            <button
              type="button"
              class="eye"
              :aria-label="verRepetirContrasena ? t('cuenta.ocultar') : t('cuenta.mostrar')"
              :aria-pressed="verRepetirContrasena"
              @click="verRepetirContrasena = !verRepetirContrasena"
            >
              <EyeOff v-if="verRepetirContrasena" :size="18" :stroke-width="1.5" />
              <Eye v-else :size="18" :stroke-width="1.5" />
            </button>
          </div>
        </div>

        <!-- Reglas de contraseña (solo registro) -->
        <ul v-if="modo === 'registro'" class="rules">
          <li :class="{ ok: reglaLongitudOk }">{{ t('cuenta.regla1') }}</li>
          <li :class="{ ok: reglaCoincidenOk }">{{ t('cuenta.regla2') }}</li>
        </ul>

        <!-- Estado / Error -->
        <div
          v-if="error || enviando"
          class="msg"
          :class="{ er: Boolean(error) }"
          role="status"
          aria-live="polite"
        >
          {{
            enviando
              ? modo === 'entrar'
                ? `[${t('auth.entrar')}...]`
                : `[${t('auth.registrar')}...]`
              : error
          }}
        </div>

        <!-- Botón submit -->
        <button class="pb pri" type="submit" :disabled="!puedeEnviar || enviando">
          {{ modo === 'entrar' ? t('auth.entrar') : t('auth.registrar') }}
        </button>
      </form>
    </div>
  </div>
</template>

<style scoped>
.page {
  min-height: 100dvh;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  padding: 24px 20px;
  background: var(--bg);
  color: var(--t1);
  font-family: 'Space Grotesk', system-ui, sans-serif;
  box-sizing: border-box;
}

@media (max-width: 640px) {
  .page {
    padding: 16px 16px 24px;
    justify-content: flex-start;
  }

  header {
    margin-bottom: 20px !important;
  }
}

.box {
  width: min(420px, 100%);
  max-width: 100%;
}

.lbl {
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

header {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 32px;
}

.mg {
  width: 32px;
  height: 32px;
  border: 1px solid var(--t1);
  display: grid;
  place-items: center;
  flex: none;
}

.mg svg {
  width: 20px;
  height: 20px;
  fill: var(--t1);
  stroke: var(--bg);
  stroke-width: 1.5;
  stroke-linejoin: round;
  stroke-linecap: round;
}

.wm {
  font: 800 22px 'Doto', monospace;
  letter-spacing: 0.04em;
  margin-left: 4px;
  color: var(--t1);
}

.sp {
  flex: 1;
}

.pb {
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  height: 40px;
  min-width: 76px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  white-space: nowrap;
  flex: none;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
}

.pb:hover:not(:disabled) {
  background: var(--t1);
  color: var(--bg);
}

.pb:focus-visible,
.tab:focus-visible,
.eye:focus-visible,
a.lk:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}

.pb.pri {
  background: var(--t1);
  color: var(--bg);
  border-color: var(--t1);
  height: 48px;
  width: 100%;
}

.pb.pri:hover:not(:disabled) {
  background: transparent;
  color: var(--t1);
}

.pb.pri:disabled {
  background: transparent;
  color: var(--t3);
  border-color: var(--bd2);
  cursor: not-allowed;
}

h1 {
  font: 800 clamp(28px, 6vw, 40px) / 1.1 'Doto', monospace;
  letter-spacing: 0.02em;
  text-transform: uppercase;
  margin-bottom: 8px;
  color: var(--t1);
}

.lead {
  font: 400 14px 'Space Grotesk', sans-serif;
  color: var(--t2);
  margin-bottom: 24px;
}

.card {
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 20px;
  background: var(--bg);
}

.tabs {
  display: flex;
  gap: 4px;
  padding: 4px;
  border: 1px solid var(--bd);
  border-radius: 999px;
  margin-bottom: 24px;
}

.tab {
  flex: 1;
  height: 40px;
  border: 0;
  border-radius: 999px;
  background: transparent;
  color: var(--t2);
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  cursor: pointer;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
}

.tab:hover {
  color: var(--t1);
}

.tab[aria-selected='true'] {
  background: var(--t1);
  color: var(--bg);
}

.f {
  margin-bottom: 20px;
}

.f .r {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  margin-bottom: 8px;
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
  padding: 0 16px;
  font: 400 16px 'Space Grotesk', sans-serif;
  letter-spacing: 0.02em;
  transition: border-color 0.2s var(--fl);
}

.in.pw input {
  padding-right: 48px;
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
}

.eye:hover {
  background: var(--bd);
  color: var(--t1);
}

a.lk {
  font: 400 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t2);
  text-decoration: underline;
  text-underline-offset: 3px;
}

a.lk:hover {
  color: var(--t1);
}

.rules {
  list-style: none;
  padding: 0;
  display: grid;
  gap: 8px;
  margin: -4px 0 20px;
}

.rules li {
  display: flex;
  align-items: center;
  gap: 10px;
  font: 400 13px 'Space Grotesk', sans-serif;
  color: var(--t3);
}

.rules li::before {
  content: '';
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

.msg {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 20px;
  margin-bottom: 16px;
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t1);
}

.msg.er {
  color: var(--red);
}

.msg.er::before {
  content: '';
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--red);
  flex: none;
}
</style>
