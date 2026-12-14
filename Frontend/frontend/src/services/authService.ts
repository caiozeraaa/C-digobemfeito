import api from './api' // ✅ corrigido: aponta para a instancia do axios configurada no frontend
import type { LoginRequest, LoginResponse } from '../types/Auth' // ✅ corrigido: uso de import type

export const authService = {
  login: async (req: LoginRequest): Promise<LoginResponse> => {
    const { data } = await api.post('/auth/login', req)
    return data
  },

  // 2o passo do administrador: troca o codigo do e-mail pelo token
  verificarCodigo: async (desafioId: number, codigo: string): Promise<LoginResponse> => {
    const { data } = await api.post<LoginResponse>('/auth/2fa/verificar', { desafioId, codigo })
    return data
  },
}