import axios from 'axios'

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL || 'http://localhost:5085/api',
})

// 1️⃣ INTERCEPTOR DE REQUISIÇÃO: Adiciona o token em TODAS as chamadas
api.interceptors.request.use((config) => {
  const auth = localStorage.getItem('auth')
  if (auth) {
    const { token } = JSON.parse(auth)
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

// 2️⃣ INTERCEPTOR DE RESPOSTA: Lida com token expirado ou inválido (401)
// ✅ CORRIGIDO (Fase 3): ignora 401 vindo de /auth/login para não bloquear a tela de login
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (
      error.response?.status === 401 &&
      !error.config?.url?.includes('/auth/login')
    ) {
      localStorage.removeItem('auth')
      window.location.href = '/login'
    }
    return Promise.reject(error)
  }
)

export default api