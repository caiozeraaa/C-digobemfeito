import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Porta fixa: o CORS da API libera só http://localhost:5173.
    // Com strictPort, se a 5173 estiver ocupada o Vite avisa em vez de pular para a 5174.
    port: 5173,
    strictPort: true,
  },
})
