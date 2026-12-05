export type TipoMovimentacao = 'Entrada' | 'Saida' | 'Ajuste' | 'Venda' | 'Devolucao'
export type TipoManual = 'Entrada' | 'Saida' | 'Ajuste'

export const ROTULO_MOVIMENTACAO: Record<TipoMovimentacao, string> = {
  Entrada: 'Entrada', Saida: 'Saída', Ajuste: 'Ajuste', Venda: 'Venda', Devolucao: 'Devolução',
}

export interface MovimentacaoEstoque {
  id: number
  produtoId: number
  produto: string
  tipo: TipoMovimentacao
  quantidade: number // com sinal: + entrou, − saiu
  estoqueDepois: number
  motivo: string | null
  usuario: string | null
  venda: string | null // "#012 de 05/12" nas automáticas
  criadoEm: string
}

// Entrada/Saída: quantas unidades. Ajuste: o estoque CONTADO (a API calcula a diferença).
export interface MovimentarEstoqueRequest {
  produtoId: number
  tipo: TipoManual
  quantidade: number
  motivo: string
}
