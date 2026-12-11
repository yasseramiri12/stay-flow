import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'

function normalizeBase(raw: string): string {
  const trimmed = raw.trim()
  if (!trimmed || trimmed === '/') return '/'
  const withLeading = trimmed.startsWith('/') ? trimmed : `/${trimmed}`
  return withLeading.endsWith('/') ? withLeading : `${withLeading}/`
}

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const apiTarget = env.VITE_DEV_API_TARGET || 'http://localhost:5041'
  const base = normalizeBase(env.VITE_BASE_PATH || (mode === 'production' ? '/stayflow/' : '/'))

  return {
    plugins: [react()],
    base,
    build: {
      outDir: '../HotelReservation.Web/wwwroot/app',
      emptyOutDir: true
    },
    server: {
      host: '0.0.0.0',
      port: 3000,
      proxy: {
        '/api': {
          target: apiTarget,
          changeOrigin: true,
          secure: false
        },
        '/stayflow/api': {
          target: apiTarget,
          changeOrigin: true,
          secure: false,
          rewrite: path => path.replace(/^\/stayflow/, '')
        }
      }
    }
  }
})
