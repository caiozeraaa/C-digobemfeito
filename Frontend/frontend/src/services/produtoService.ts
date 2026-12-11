import api from './api'
import { baixarArquivo } from './arquivoService'
import type { Categoria, Produto, ProdutoRequest } from '../types/Produto'

export const produtoService = {
  // Sem filtros: todos os produtos (ativos e inativos)
  listar: async (filtro?: { categoria?: Categoria; apenasAtivos?: boolean }): Promise<Produto[]> => {
    const { data } = await api.get<Produto[]>('/produtos', { params: filtro })
    return data
  },

  // Excel ou CSV de todos os produtos, com o estoque (só Administrador)
  exportar: (formato: 'csv' | 'xlsx'): Promise<void> =>
    baixarArquivo('/produtos/exportar', { formato }, `produtos.${formato}`),

  criar: async (p: ProdutoRequest): Promise<Produto> => {
    const { data } = await api.post<Produto>('/produtos', p)
    return data
  },

  atualizar: async (id: number, p: ProdutoRequest): Promise<Produto> => {
    const { data } = await api.put<Produto>(`/produtos/${id}`, p)
    return data
  },

  // Não existe excluir: produto com histórico é desativado
  alterarAtivo: async (id: number, ativo: boolean): Promise<Produto> => {
    const { data } = await api.patch<Produto>(`/produtos/${id}/ativo`, { ativo })
    return data
  },

  enviarFoto: async (id: number, arquivo: File): Promise<string> => {
    const formData = new FormData()
    formData.append('arquivo', arquivo) // mesmo nome do parâmetro no ProdutoController
    const { data } = await api.post<{ fotoUrl: string }>(`/produtos/${id}/foto`, formData)
    return data.fotoUrl
  },

  removerFoto: async (id: number): Promise<void> => {
    await api.delete(`/produtos/${id}/foto`)
  },
}
