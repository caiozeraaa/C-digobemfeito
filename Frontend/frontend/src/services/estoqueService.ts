import api from './api'
import type { MovimentacaoEstoque, MovimentarEstoqueRequest } from '../types/Estoque'

// Só Administrador
export const estoqueService = {
  historico: async (filtro: { produtoId?: number; de?: string; ate?: string }): Promise<MovimentacaoEstoque[]> =>
    (await api.get<MovimentacaoEstoque[]>('/estoque/movimentacoes', { params: filtro })).data,
  movimentar: async (req: MovimentarEstoqueRequest): Promise<MovimentacaoEstoque> =>
    (await api.post<MovimentacaoEstoque>('/estoque/movimentacoes', req)).data,
}
