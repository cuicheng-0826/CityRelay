import { fileURLToPath, URL } from 'node:url'
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

// 前端开发服务器默认代理到本机后端 WebApi（launchSettings http 配置端口 5237）。
// 后端未改动任何 CORS 配置，全部跨域请求由 Vite 代理转发。
export default defineConfig({
  plugins: [vue()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url))
    }
  },
  build: {
    chunkSizeWarningLimit: 1500,
    rollupOptions: {
      output: {
        manualChunks: {
          vue: ['vue', 'vue-router', 'pinia'],
          element: ['element-plus', '@element-plus/icons-vue']
        }
      }
    }
  },
  server: {
    host: 'localhost',
    port: 5173,
    proxy: {
      '/api': {
        target: process.env.CITYRELAY_API_TARGET ?? 'http://localhost:5237',
        changeOrigin: true
      },
      '/health': {
        target: process.env.CITYRELAY_API_TARGET ?? 'http://localhost:5237',
        changeOrigin: true
      }
    }
  }
})
