import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import { fileURLToPath, URL } from 'node:url'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      // `@` points at /src, so you can write `@/pages/...` instead of `../../pages/...`
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  server: {
    proxy: {
      // Calls to /api/* are forwarded to the .NET backend during dev — keeps the
      // browser same-origin, so no CORS setup needed locally.
      '/marketSimApi': {
          target: 'https://localhost:7181',
          changeOrigin: true,
          secure: false,
          rewrite: (path) => path.replace(/^\/marketSimApi/, '/api'),
      },
      // SignalR hub connections — needs ws:true so the WebSocket upgrade is proxied too.
      '/hubs': {
          target: 'https://localhost:7181',
          changeOrigin: true,
          secure: false,
          ws: true,
      },
    },
  },
})
