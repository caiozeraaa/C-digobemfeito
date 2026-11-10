import api from './api'
import type { Produto, NovoProduto } from '../types/Produto'

export const produtoService = {
  listar: async (): Promise<Produto[]> => {
    const { data } = await api.get('/produtos')
    return data
  },
  
  criar: async (p: NovoProduto): Promise<Produto> => {
    const { data } = await api.post('/produtos', p)
    return data
  },

  excluir: async (id: number): Promise<void> => {
    await api.delete(`/produtos/${id}`)
  },
    
  uploadFoto: async (id: number, arquivo: File) => {
  const formData = new FormData()
  formData.append('arquivo', arquivo) // nome deve bater com o parâmetro C#

  await api.post(`/produtos/${id}/foto`, formData, {
    headers: { 'Content-Type': 'multipart/form-data' }
  })
  }
}