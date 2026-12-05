import api from './api'
import type { Painel, PeriodoPainel } from '../types/Painel'

export const painelService = {
  // Todos os indicadores vêm prontos da API (só o Administrador tem acesso)
  obter: async (periodo: PeriodoPainel): Promise<Painel> => {
    const { data } = await api.get<Painel>('/painel', { params: { periodo } })
    return data
  },
}
