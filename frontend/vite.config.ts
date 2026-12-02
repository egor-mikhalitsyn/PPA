import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
export default defineConfig({
  plugins: [react()],
  server: { host: 'localhost', port: Number(process.env.PORTAL_FRONTEND_PORT ?? 5173), strictPort: true, proxy: { '/api': { target: process.env.PORTAL_API_URL ?? 'http://localhost:5080', changeOrigin: true } } },
  preview: { host: 'localhost', port: Number(process.env.PORTAL_FRONTEND_PORT ?? 5173), strictPort: true, proxy: { '/api': { target: process.env.PORTAL_API_URL ?? 'http://localhost:5080', changeOrigin: true } } },
});
