import api from './api'

export interface Configuracao {
  fichaObrigatoria: boolean
  venderSemEstoque: boolean
  limiteSangria: number        // soma de sangrias por caixa sem precisar do Administrador
  suprimentoExigeSenha: boolean
}

export const configuracaoService = {
  obter: async (): Promise<Configuracao> => {
    const { data } = await api.get<Configuracao>('/configuracoes')
    return data
  },
  // Só Administrador
  salvar: async (config: Configuracao): Promise<Configuracao> => {
    const { data } = await api.put<Configuracao>('/configuracoes', config)
    return data
  },
}
