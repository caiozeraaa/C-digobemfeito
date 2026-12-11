import api from './api'
import { baixarArquivo } from './arquivoService'
import type { Autorizacao, FiltroVendas, FormaPagamento, Venda } from '../types/Venda'

// Cada ação devolve o atendimento atualizado (com o total recalculado pela API).
// Repare que nenhuma função envia preço ou total: só ids, quantidades e o dinheiro recebido.
export const vendaService = {
  listar: async (filtro: FiltroVendas): Promise<Venda[]> => {
    const { data } = await api.get<Venda[]>('/vendas', { params: filtro })
    return data
  },

  // Mesmos filtros da tela, mas sem o limite de 300 linhas: baixa um .csv para o Excel
  // formato 'csv' (padrão) ou 'xlsx' (Excel), com os mesmos filtros da tela
  exportar: (filtro: FiltroVendas, formato: 'csv' | 'xlsx' = 'csv'): Promise<void> =>
    baixarArquivo('/vendas/exportar', { ...filtro, formato }, `vendas_${filtro.de}_a_${filtro.ate}.${formato}`),

  // Resumo do período em PDF (só Administrador; o Caixa recebe 403)
  resumoPdf: (filtro: FiltroVendas): Promise<void> =>
    baixarArquivo('/relatorios/vendas/pdf', { de: filtro.de, ate: filtro.ate }, `resumo_vendas_${filtro.de}_a_${filtro.ate}.pdf`),

  // Comprovante de uma venda em PDF (Caixa e Administrador)
  comprovante: (id: number): Promise<void> =>
    baixarArquivo(`/vendas/${id}/comprovante`, {}, `comprovante_${id}.pdf`),

  detalhe: async (id: number): Promise<Venda> => {
    const { data } = await api.get<Venda>(`/vendas/${id}`)
    return data
  },

  abrir: async (dados: { ficha: number | null; clienteId?: number | null }): Promise<Venda> => {
    const { data } = await api.post<Venda>('/vendas', dados)
    return data
  },

  adicionarRefeicao: async (id: number, produtoId: number, proteinas: number): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/refeicoes`, { produtoId, proteinas })
    return data
  },

  adicionarBebida: async (id: number, produtoId: number, quantidade = 1): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/bebidas`, { produtoId, quantidade })
    return data
  },

  removerItem: async (id: number, itemId: number, autorizacao: Autorizacao): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/itens/${itemId}/remover`, autorizacao)
    return data
  },

  vincularCliente: async (id: number, clienteId: number | null): Promise<Venda> => {
    const { data } = await api.put<Venda>(`/vendas/${id}/cliente`, { clienteId })
    return data
  },

  receber: async (id: number): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/receber`)
    return data
  },

  reabrir: async (id: number): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/reabrir`)
    return data
  },

  pagar: async (id: number, formaPagamento: FormaPagamento, valorRecebido?: number): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/pagar`, { formaPagamento, valorRecebido })
    return data
  },

  cancelar: async (id: number, autorizacao: Autorizacao): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/cancelar`, autorizacao)
    return data
  },

  estornar: async (id: number, autorizacao: Autorizacao & { devolverEstoque: boolean }): Promise<Venda> => {
    const { data } = await api.post<Venda>(`/vendas/${id}/estornar`, autorizacao)
    return data
  },
}
