import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'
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
  plugins: [vue()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: BFF, changeOrigin: true },
      '/hubs': { target: BFF, changeOrigin: true, ws: true },
    },
  },
})
