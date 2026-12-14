import api from './api'
import { baixarArquivo } from './arquivoService'
import type { Painel, PeriodoPainel } from '../types/Painel'

export const painelService = {
  // todos os indicadores vem prontos da api (so o administrador tem acesso)
  obter: async (periodo: PeriodoPainel): Promise<Painel> => {
    const { data } = await api.get<Painel>('/painel', { params: { periodo } })
    return data
  },

  // remocoes, cancelamentos e estornos do periodo, em .csv
  exportarPerdas: (periodo: PeriodoPainel): Promise<void> =>
    baixarArquivo('/painel/perdas/exportar', { periodo }, `perdas_${periodo}.csv`),
}
