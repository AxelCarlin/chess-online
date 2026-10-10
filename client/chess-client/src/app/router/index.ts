import { createRouter, createWebHistory } from 'vue-router'
import type { RouteRecordRaw } from 'vue-router'
import type { ClaveI18n } from '@/shared/i18n'
import { useSesionStore } from '@/shared/stores/sesion'

// Metadatos tipados de ruta. `titulo` es una clave i18n (no texto), para que
// el topbar se traduzca solo al cambiar de idioma. `publica` marca las rutas
// accesibles sin sesión.
declare module 'vue-router' {
  interface RouteMeta {
    titulo?: ClaveI18n
    publica?: boolean
  }
}

const rutas: RouteRecordRaw[] = [
  {
    path: '/',
    name: 'sala',
    component: () => import('@/features/matchmaking/SalaView.vue'),
    meta: { titulo: 'nav.sala' },
  },
  {
    path: '/partida/:id',
    name: 'partida',
    component: () => import('@/features/partida/PartidaView.vue'),
    meta: { titulo: 'nav.partida' },
  },
  {
    path: '/login',
    name: 'login',
    component: () => import('@/features/auth/LoginView.vue'),
    meta: { titulo: 'nav.entrar', publica: true },
  },
  {
    path: '/cuenta',
    name: 'cuenta',
    component: () => import('@/features/auth/CuentaView.vue'),
    meta: { titulo: 'nav.cuenta' },
  },
  {
    path: '/historial',
    name: 'historial',
    component: () => import('@/features/historial/HistorialView.vue'),
    meta: { titulo: 'nav.historial' },
  },
  {
    path: '/historial/:id',
    name: 'replay',
    component: () => import('@/features/historial/ReplayView.vue'),
    meta: { titulo: 'nav.replay' },
  },
  {
    path: '/perfil',
    name: 'perfil',
    component: () => import('@/features/perfil/PerfilView.vue'),
    meta: { titulo: 'nav.perfil' },
  },
  {
    path: '/ranking',
    name: 'ranking',
    component: () => import('@/features/ranking/RankingView.vue'),
    meta: { titulo: 'nav.ranking' },
  },
  { path: '/:ruta(.*)*', redirect: '/' },
]

export const router = createRouter({
  history: createWebHistory(),
  routes: rutas,
  scrollBehavior: () => ({ top: 0 }),
})

// Guard de sesión: lo no público exige sesión; el login se salta si ya hay
// sesión. `destino` permite volver a la ruta pedida tras iniciar sesión.
router.beforeEach((to) => {
  const sesion = useSesionStore()

  if (!to.meta.publica && !sesion.autenticado) {
    return { name: 'login', query: { destino: to.fullPath } }
  }

  if (to.name === 'login' && sesion.autenticado) {
    return { name: 'sala' }
  }

  return true
})
