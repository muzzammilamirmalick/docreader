import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [react()],
  server: {
    // During development the API runs separately, so pass /api calls through to it.
    proxy: {
      '/api': 'http://localhost:5080',
    },
  },
  build: {
    // The API serves the built app, so the site and the API share one address in production.
    outDir: '../api/DocReader.Api/wwwroot',
    emptyOutDir: true,
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
  },
})
