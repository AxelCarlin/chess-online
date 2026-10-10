<script setup lang="ts">
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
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
const enviando = ref(false)
const error = ref('')

async function enviar(): Promise<void> {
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
  <div class="auth">
    <div class="auth__top">
      <div class="auth__marca">
        <span class="auth__mono" aria-hidden="true">♞</span>
        <span class="auth__wm">{{ t('app.nombre') }}</span>
      </div>
      <div class="auth__tools">
        <IdiomaToggle />
        <TemaToggle />
      </div>
    </div>

    <div class="glass-card auth__card">
      <div class="auth-tabs" role="tablist">
        <button
          type="button"
          role="tab"
          :class="{ active: modo === 'entrar' }"
          :aria-selected="modo === 'entrar'"
          @click="modo = 'entrar'"
        >
          {{ t('auth.tabs.entrar') }}
        </button>
        <button
          type="button"
          role="tab"
          :class="{ active: modo === 'registro' }"
          :aria-selected="modo === 'registro'"
          @click="modo = 'registro'"
        >
          {{ t('auth.tabs.registro') }}
        </button>
      </div>

      <form class="form-screen" @submit.prevent="enviar">
        <div v-if="modo === 'registro'" class="field">
          <label for="a-nombre">{{ t('auth.nombre') }}</label>
          <input
            id="a-nombre"
            v-model.trim="nombre"
            autocomplete="name"
            minlength="2"
            maxlength="100"
            required
          />
        </div>

        <div class="field">
          <label for="a-correo">{{ t('auth.correo') }}</label>
          <input
            id="a-correo"
            v-model.trim="correo"
            type="email"
            autocomplete="email"
            maxlength="150"
            required
          />
        </div>

        <div class="field">
          <label for="a-pass">{{ t('auth.contrasena') }}</label>
          <input
            id="a-pass"
            v-model="contrasena"
            type="password"
            :autocomplete="modo === 'registro' ? 'new-password' : 'current-password'"
            minlength="8"
            maxlength="128"
            required
          />
        </div>

        <p v-if="error" class="form-error" role="alert">{{ error }}</p>

        <div class="form-actions">
          <button class="btn btn--primario" type="submit" :disabled="enviando">
            {{
              enviando
                ? t('ui.cargando')
                : modo === 'entrar'
                  ? t('auth.entrar')
                  : t('auth.registrar')
            }}
          </button>
        </div>
      </form>
    </div>
  </div>
</template>
