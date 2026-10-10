<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { RouterView, useRoute } from 'vue-router'
import { Menu } from 'lucide-vue-next'
import { useI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'
import Sidebar from '@/shared/components/Sidebar.vue'
import IdiomaToggle from '@/shared/components/IdiomaToggle.vue'
import TemaToggle from '@/shared/components/TemaToggle.vue'

const { t } = useI18n()
const ruta = useRoute()
const sesion = useSesionStore()

const menuAbierto = ref(false)

watch(
  () => ruta?.fullPath,
  () => { menuAbierto.value = false },
)

const titulo = computed(() =>
  ruta?.meta?.titulo ? t(ruta.meta.titulo) : t('app.nombre'),
)
</script>

<template>
  <div v-if="sesion.autenticado" class="app-shell">
    <!-- Sidebar (contiene nav, píldora deslizante, pie con usuario) -->
    <Sidebar :open="menuAbierto" @close="menuAbierto = false" />

    <!-- Scrim (solo visible en móvil con cajón abierto) -->
    <div v-if="menuAbierto" class="scrim" @click="menuAbierto = false" />

    <!-- Contenido principal -->
    <div class="app-content">
      <div class="top">
        <!-- Botón menú (solo móvil) -->
        <button
          class="btn-icon top-btn-menu"
          type="button"
          aria-label="Abrir menú"
          :aria-expanded="menuAbierto"
          @click="menuAbierto = !menuAbierto"
        >
          <Menu :size="18" :stroke-width="1.5" />
        </button>

        <span class="lbl">[{{ titulo }}]</span>
        <span class="sp" />

        <!-- Controles de tema e idioma en la barra superior -->
        <TemaToggle />
        <IdiomaToggle />
      </div>

      <main class="app-main">
        <RouterView />
      </main>
    </div>
  </div>

  <!-- Sin sesión: pantalla completa (login/registro), sin shell. -->
  <RouterView v-else />
</template>

<style scoped>
/* ── Top bar (replica el .top del HTML de referencia) ──────── */
.top {
  height: var(--shell-top, 76px);
  flex: none;
  border-bottom: 1px solid var(--bd);
  display: flex;
  align-items: center;
  padding: 0 32px;
  gap: 12px;
  background: var(--bg);
  position: sticky;
  top: 0;
  z-index: 10;
}

.sp {
  flex: 1;
}

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}

/* Botón de menú: oculto en desktop, visible < 640px */
.top-btn-menu {
  display: none;
}

@media (max-width: 640px) {
  .top-btn-menu {
    display: grid;
  }

  .top {
    padding: 0 20px;
  }
}
</style>
