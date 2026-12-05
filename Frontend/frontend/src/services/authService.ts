import api from './api' // ✅ Corrigido: aponta para a instância do axios configurada no frontend
import type { LoginRequest, LoginResponse } from '../types/Auth' // ✅ Corrigido: uso de import type

export const authService = {
  login: async (req: LoginRequest): Promise<LoginResponse> => {
    const { data } = await api.post('/auth/login', req)
    return data
  },

  // 2º passo do Administrador: troca o código do e-mail pelo token
  verificarCodigo: async (desafioId: number, codigo: string): Promise<LoginResponse> => {
    const { data } = await api.post<LoginResponse>('/auth/2fa/verificar', { desafioId, codigo })
    return data
  },
}