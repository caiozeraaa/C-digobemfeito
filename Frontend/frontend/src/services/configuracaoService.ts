import api from './api'

export interface Configuracao {
  fichaObrigatoria: boolean
  venderSemEstoque: boolean
}

export const configuracaoService = {
  obter: async (): Promise<Configuracao> => {
    const { data } = await api.get<Configuracao>('/configuracoes')
    return data
  },
}
