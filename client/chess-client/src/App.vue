<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'
import type { Component } from 'vue'
import { History, Home, LogOut, Menu, Shield, Trophy, UserRound } from 'lucide-vue-next'
import { useI18n } from '@/shared/i18n'
import type { ClaveI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'
import IdiomaToggle from '@/shared/components/IdiomaToggle.vue'
import TemaToggle from '@/shared/components/TemaToggle.vue'

const { t } = useI18n()
const ruta = useRoute()
const router = useRouter()
const sesion = useSesionStore()

const menuAbierto = ref(false)

watch(
  () => ruta?.fullPath,
  () => {
    menuAbierto.value = false
  },
)

// Navegación de la zona autenticada. Los hitos siguientes añaden ítems a
// medida que existen sus rutas; no hay entrada sin destino real.
const enlaces: { to: string; clave: ClaveI18n; icono: Component }[] = [
  { to: '/', clave: 'nav.sala', icono: Home },
  { to: '/historial', clave: 'nav.historial', icono: History },
  { to: '/ranking', clave: 'nav.ranking', icono: Trophy },
  { to: '/perfil', clave: 'nav.perfil', icono: UserRound },
  { to: '/cuenta', clave: 'nav.cuenta', icono: Shield },
]

const titulo = computed(() => (ruta?.meta?.titulo ? t(ruta.meta.titulo) : t('app.nombre')))

async function salir(): Promise<void> {
  await sesion.salir()
  await router.replace({ name: 'login' })
}
</script>

<template>
  <div v-if="sesion.autenticado" class="app-shell">
    <aside
      class="sb"
      :class="{ 'sb--drawer': menuAbierto }"
      aria-label="Navegación principal"
    >
      <header class="sb__hd">
        <span class="sb__mono" aria-hidden="true">♞</span>
        <span class="sb__wm">{{ t('app.nombre') }}</span>
      </header>

      <nav class="sb__nav" aria-label="Principal">
        <RouterLink
          v-for="e in enlaces"
          :key="e.to"
          :to="e.to"
          class="sb__a"
          @click="menuAbierto = false"
        >
          <component :is="e.icono" :size="18" :stroke-width="1.5" />
          <span class="sb__lb">{{ t(e.clave) }}</span>
        </RouterLink>
      </nav>

      <div class="sb__pies">
        <IdiomaToggle />
        <TemaToggle />
        <button class="btn btn--fantasma btn--sm" type="button" @click="salir">
          <LogOut :size="14" :stroke-width="1.5" />
          {{ t('cuenta.cerrarSesion') }}
        </button>
      </div>
    </aside>

    <div v-if="menuAbierto" class="scrim" @click="menuAbierto = false" />

    <div class="app-content">
      <div class="app-topbar">
        <button
          class="btn-icon"
          type="button"
          aria-label="Abrir menú"
          :aria-expanded="menuAbierto"
          @click="menuAbierto = !menuAbierto"
        >
          <Menu :size="18" :stroke-width="1.5" />
        </button>
        <span class="app-topbar__title">{{ titulo }}</span>
      </div>
      <main class="app-main">
        <RouterView />
      </main>
    </div>
  </div>

  <!-- Sin sesión: pantalla completa (login/registro), sin shell. -->
  <RouterView v-else />
</template>
