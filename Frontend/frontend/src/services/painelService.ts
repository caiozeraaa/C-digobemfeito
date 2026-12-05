import api from './api'
import { baixarArquivo } from './arquivoService'
import type { Painel, PeriodoPainel } from '../types/Painel'

export const painelService = {
  // Todos os indicadores vêm prontos da API (só o Administrador tem acesso)
  obter: async (periodo: PeriodoPainel): Promise<Painel> => {
    const { data } = await api.get<Painel>('/painel', { params: { periodo } })
    return data
  },

  // Remoções, cancelamentos e estornos do período, em .csv
  exportarPerdas: (periodo: PeriodoPainel): Promise<void> =>
    baixarArquivo('/painel/perdas/exportar', { periodo }, `perdas_${periodo}.csv`),
}
