import api from './api'
import type { CriarVendaDTO, VendaCriada, VendaDetalhada } from '../types/Venda'

export const vendaService = {
  realizarVenda: async (dados: CriarVendaDTO): Promise<VendaCriada> => {
    const { data } = await api.post('/venda', dados)
    return data
  },

  listarVendas: async (): Promise<VendaDetalhada[]> => {
    const { data } = await api.get('/venda')
    return data
  },

  editarVenda: async (id: number, dados: CriarVendaDTO): Promise<VendaCriada> => {
    const { data } = await api.put(`/venda/${id}`, dados)
    return data
  },

  excluirVenda: async (id: number): Promise<void> => {
    await api.delete(`/venda/${id}`)
  }
}