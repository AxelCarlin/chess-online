<script setup lang="ts">
import { ref } from 'vue'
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
const guardando = ref(false)
const ok = ref('')
const error = ref('')

async function cambiar(): Promise<void> {
  ok.value = ''
  error.value = ''

  if (nueva.value !== confirmar.value) {
    error.value = t('cuenta.noCoinciden')
    return
  }

  guardando.value = true
  try {
    await sesion.cambiarContrasena(actual.value, nueva.value)
    ok.value = t('cuenta.okCambio')
    actual.value = ''
    nueva.value = ''
    confirmar.value = ''
  } catch (e) {
    error.value = e instanceof ErrorBff ? e.message : t('auth.error.generico')
  } finally {
    guardando.value = false
  }
}

async function salir(): Promise<void> {
  await sesion.salir()
  await router.replace({ name: 'login' })
}

async function salirDeTodo(): Promise<void> {
  await sesion.salirDeTodo()
  await router.replace({ name: 'login' })
}
</script>

<template>
  <section class="vista">
    <header class="vista__cab">
      <p class="label">{{ t('cuenta.etiqueta') }}</p>
      <h1 class="titulo">{{ t('cuenta.titulo') }}</h1>
      <p class="vista__desc">{{ sesion.usuario?.nombre }} · {{ sesion.usuario?.correo }}</p>
    </header>

    <form class="form-screen" @submit.prevent="cambiar">
      <p class="label">{{ t('cuenta.cambiar') }}</p>

      <div class="field">
        <label for="c-actual">{{ t('cuenta.actual') }}</label>
        <input
          id="c-actual"
          v-model="actual"
          type="password"
          autocomplete="current-password"
          required
        />
      </div>

      <div class="field">
        <label for="c-nueva">{{ t('cuenta.nueva') }}</label>
        <input
          id="c-nueva"
          v-model="nueva"
          type="password"
          autocomplete="new-password"
          minlength="8"
          maxlength="128"
          required
        />
      </div>

      <div class="field">
        <label for="c-confirmar">{{ t('cuenta.confirmar') }}</label>
        <input
          id="c-confirmar"
          v-model="confirmar"
          type="password"
          autocomplete="new-password"
          minlength="8"
          maxlength="128"
          required
        />
      </div>

      <p v-if="error" class="form-error" role="alert">{{ error }}</p>
      <p v-if="ok" class="form-ok" role="status">{{ ok }}</p>

      <div class="form-actions">
        <button class="btn btn--primario" type="submit" :disabled="guardando">
          {{ guardando ? t('ui.cargando') : t('cuenta.guardar') }}
        </button>
      </div>
    </form>

    <div class="vista__cab">
      <p class="label">{{ t('cuenta.sesiones') }}</p>
      <p class="vista__desc">{{ t('cuenta.cerrarTodoAviso') }}</p>
      <div class="form-actions">
        <button class="btn btn--fantasma" type="button" @click="salir">
          {{ t('cuenta.cerrarSesion') }}
        </button>
        <button class="btn btn--acento" type="button" @click="salirDeTodo">
          {{ t('cuenta.cerrarTodo') }}
        </button>
      </div>
    </div>
  </section>
</template>
