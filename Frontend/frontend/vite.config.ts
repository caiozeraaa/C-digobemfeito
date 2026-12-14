import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // porta fixa: o cors da api libera so http://localhost:5173.
    // com strictport, se a 5173 estiver ocupada o vite avisa em vez de pular para a 5174.
    port: 5173,
    strictPort: true,
  },
})
