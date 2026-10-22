import api from './api' // ✅ Corrigido: aponta para a instância do axios configurada no frontend
import type { LoginRequest, LoginResponse } from '../types/Auth' // ✅ Corrigido: uso de import type

export const authService = {
  login: async (req: LoginRequest): Promise<LoginResponse> => {
    const { data } = await api.post('/auth/login', req)
    return data
  }
}