import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
import { VitePWA } from 'vite-plugin-pwa'
import { resolve } from 'node:path'

// En desarrollo el cliente y el BFF son orígenes distintos; reenviamos
// /api y /hubs al BFF para que el navegador vea UN solo origen (y el
// handshake WebSocket de SignalR también). En producción sirve el mismo
// origen (nginx) o VITE_BFF_BASE.
const BFF = process.env.VITE_BFF_PROXY ?? 'http://localhost:5062'

export default defineConfig({
  resolve: {
    alias: {
      '@': resolve(import.meta.dirname, 'src'),
    },
  },
  plugins: [
    vue(),
    VitePWA({
      registerType: 'autoUpdate',
      // El SW se genera automáticamente con Workbox
      workbox: {
        // Precachea todos los assets del build
        globPatterns: ['**/*.{js,css,html,svg,png,ico,woff2}'],
        // Rutas que siempre van a la red (API y WebSocket)
        navigateFallback: '/index.html',
        navigateFallbackDenylist: [/^\/api/, /^\/hubs/],
        runtimeCaching: [
          {
            // Fuentes de Google — cache-first 1 año
            urlPattern: /^https:\/\/fonts\.(googleapis|gstatic)\.com\/.*/i,
            handler: 'CacheFirst',
            options: {
              cacheName: 'google-fonts',
              expiration: { maxEntries: 10, maxAgeSeconds: 60 * 60 * 24 * 365 },
              cacheableResponse: { statuses: [0, 200] },
            },
          },
        ],
      },
      // Manifest de la app instalable
      manifest: {
        name: 'Ajedrez Online',
        short_name: 'Ajedrez',
        description: 'Partidas de ajedrez en tiempo real contra jugadores reales.',
        theme_color: '#000000',
        background_color: '#000000',
        display: 'standalone',
        orientation: 'portrait-primary',
        scope: '/',
        start_url: '/',
        lang: 'es',
        icons: [
          {
            src: '/pwa-192x192.png',
            sizes: '192x192',
            type: 'image/png',
            purpose: 'any',
          },
          {
            src: '/pwa-512x512.png',
            sizes: '512x512',
            type: 'image/png',
            purpose: 'any maskable',
          },
        ],
        shortcuts: [
          {
            name: 'Sala de partidas',
            short_name: 'Sala',
            url: '/sala',
            icons: [{ src: '/pwa-192x192.png', sizes: '192x192' }],
          },
        ],
      },
      // Tags inyectados en index.html automáticamente
      includeAssets: ['favicon.svg', 'apple-touch-icon.png'],
      devOptions: {
        // Activa el SW también en dev si lo necesitas para pruebas
        enabled: false,
      },
    }),
  ],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: BFF, changeOrigin: true },
      '/hubs': { target: BFF, changeOrigin: true, ws: true },
    },
  },
})
