<!-- ═══════════════════════════════════════════════════════════════
  Sidebar.vue — riel de navegación Nothing Design System
  ═══════════════════════════════════════════════════════════════
  Fiel al HTML de referencia (Perfil · Ajedrez versión mejorada):
  · Encabezado 76px: monograma cuadrado + wordmark Doto
  · Nav con píldora blanca que se desliza al enlace activo (JS→CSS transform)
  · Grupos de sección (Juego / Personal)
  · Pie 76px: monograma usuario + nombre + ELO → botón salir
  · Modo riel (64px) en tablet 641–900px, cajón en móvil ≤ 640px
  ═══════════════════════════════════════════════════════════════ -->
<script setup lang="ts">
import {
  computed,
  nextTick,
  onMounted,
  onUnmounted,
  ref,
  watch,
} from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import type { Component } from 'vue'
import {
  History,
  Home,
  LogOut,
  Shield,
  Trophy,
  UserRound,
} from 'lucide-vue-next'
import { useI18n } from '@/shared/i18n'
import type { ClaveI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'

// ── i18n + sesión ──────────────────────────────────────────────
const { t } = useI18n()
const sesion = useSesionStore()
const ruta = useRoute()
const router = useRouter()

// ── Estado del cajón (solo móvil < 640px) ─────────────────────
const props = defineProps<{ open?: boolean }>()
const emit = defineEmits<{ (e: 'close'): void }>()

// ── Monograma del usuario ──────────────────────────────────────
const mono = computed(() => {
  const n = sesion.usuario?.nombre ?? ''
  const parts = n.trim().split(/\s+/)
  if (parts.length >= 2) return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
  return n.slice(0, 2).toUpperCase() || '?'
})

// ── Navegación ─────────────────────────────────────────────────
interface NavGrupo {
  clave: string
  items: { to: string; clave: ClaveI18n; icono: Component }[]
}

const grupos: NavGrupo[] = [
  {
    clave: 'nav.grupo.juego',
    items: [
      { to: '/', clave: 'nav.sala', icono: Home },
      { to: '/historial', clave: 'nav.historial', icono: History },
      { to: '/ranking', clave: 'nav.ranking', icono: Trophy },
    ],
  },
  {
    clave: 'nav.grupo.personal',
    items: [
      { to: '/perfil', clave: 'nav.perfil', icono: UserRound },
      { to: '/cuenta', clave: 'nav.cuenta', icono: Shield },
    ],
  },
]

// ── Píldora deslizante ─────────────────────────────────────────
// El nav tiene `position:relative`; la píldora es `position:absolute`
// y se desplaza con `transform: translateY(offsetTop)`.
const navRef = ref<HTMLElement | null>(null)
const pillY = ref(0)
const pillVisible = ref(false)

function moverPildora() {
  if (!navRef.value) return
  const enlace = navRef.value.querySelector<HTMLElement>('[aria-current="page"]')
  if (enlace) {
    pillY.value = enlace.offsetTop
    pillVisible.value = true
  } else {
    pillVisible.value = false
  }
}

// Mueve la píldora sin transición en el montaje (igual que el HTML de referencia)
onMounted(async () => {
  await nextTick()
  if (navRef.value) {
    const pill = navRef.value.querySelector<HTMLElement>('.sb__th')
    if (pill) pill.style.transition = 'none'
    moverPildora()
    await nextTick()
    if (pill) pill.style.transition = ''
  }
})

watch(() => ruta?.fullPath, async () => {
  await nextTick()
  moverPildora()
  emit('close')
})

// Recalcula si la ventana cambia de tamaño
function onResize() { moverPildora() }
onMounted(() => window.addEventListener('resize', onResize))
onUnmounted(() => window.removeEventListener('resize', onResize))

// ── Salir ──────────────────────────────────────────────────────
async function salir() {
  await sesion.salir()
  await router.replace({ name: 'login' })
}
</script>

<template>
  <aside
    class="sb"
    :class="{ 'sb--drawer': open }"
    aria-label="Navegación principal"
  >
    <!-- ── Encabezado ─────────────────────────────────────── -->
    <header class="sb__hd">
      <div class="sb__mono sb__mono--app" aria-hidden="true">
        {{ mono }}
      </div>
      <span class="sb__wm">{{ t('app.nombre') }}</span>
    </header>

    <!-- ── Navegación ────────────────────────────────────── -->
    <nav ref="navRef" class="sb__nav" aria-label="Principal">
      <!-- Píldora deslizante -->
      <span
        class="sb__th"
        aria-hidden="true"
        :style="{
          transform: `translateY(${pillY}px)`,
          opacity: pillVisible ? '1' : '0',
        }"
      />

      <template v-for="grupo in grupos" :key="grupo.clave">
        <!-- Etiqueta de grupo -->
        <p class="sb__grp">{{ t(grupo.clave as ClaveI18n) }}</p>

        <!-- Ítems -->
        <RouterLink
          v-for="item in grupo.items"
          :key="item.to"
          :to="item.to"
          class="sb__a"
          :aria-current="ruta?.path === item.to || (item.to !== '/' && Boolean(ruta?.path?.startsWith(item.to))) ? 'page' : undefined"
        >
          <component :is="item.icono" :size="18" :stroke-width="1.5" />
          <span class="sb__lb">{{ t(item.clave) }}</span>
        </RouterLink>
      </template>
    </nav>

    <!-- ── Pie: usuario + salir ──────────────────────────── -->
    <footer class="sb__ft">
      <RouterLink to="/perfil" class="sb__perfil" tabindex="0">
        <div class="sb__mono" aria-hidden="true">{{ mono }}</div>
        <div class="sb__who">
          <span class="sb__who-nombre">{{ sesion.usuario?.nombre?.toUpperCase() }}</span>
          <span class="sb__lab">{{ sesion.usuario?.correo }}</span>
        </div>
      </RouterLink>

      <button
        class="sb__ib"
        type="button"
        :aria-label="t('cuenta.cerrarSesion')"
        :title="t('cuenta.cerrarSesion')"
        @click="salir"
      >
        <LogOut :size="16" :stroke-width="1.5" />
      </button>
    </footer>
  </aside>
</template>

<style scoped>
/*
  Los estilos estructurales viven en sidebar.css (global).
  Aquí sólo sobreescribimos lo específico de este componente
  o añadimos lo que no estaba en el global.
*/

/* El monograma del encabezado usa Doto para la inicial de la app,
   pero Space Mono para las iniciales del usuario (glifos más legibles). */
.sb__mono--app {
  font: 800 14px/1 var(--nd-font-dot);
  letter-spacing: 0.04em;
}
</style>
