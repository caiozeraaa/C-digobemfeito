import type { Caixa } from './Caixa'

export interface QuantidadePorNome { nome: string; quantidade: number; valor: number }
export interface ValorPorForma { forma: string; quantidade: number; valor: number }
export interface ValorPorDia { data: string; quantidade: number; valor: number }
export interface EstoqueBaixoItem { id: number; nome: string; estoque: number; estoqueMinimo: number }

export interface PerdaPorOperador {
  operador: string
  itensRemovidosAntes: number
  itensRemovidosDepois: number
  cancelamentos: number
  estornos: number
  valor: number
}

export interface Ocorrencia {
  hora: string
  operador: string
  tipo: 'Item removido' | 'Cancelamento' | 'Estorno'
  descricao: string
  aposReceber: boolean
  motivo: string | null
  autorizadoPor: string | null
  valor: number
}

export interface Painel {
  de: string
  ate: string
  faturamento: number
  quantidadeVendas: number
  ticketMedio: number
  refeicoesPorTipo: QuantidadePorNome[]
  proteinasExtras: number
  bebidasPorTipo: QuantidadePorNome[]
  formasPagamento: ValorPorForma[]
  faturamentoPorDia: ValorPorDia[]
  atendimentosAbertos: number
  estoqueBaixo: EstoqueBaixoItem[]
  perdasHoje: { total: number; porOperador: PerdaPorOperador[]; ocorrencias: Ocorrencia[] }
  situacaoCaixa: Caixa | null // null = nenhum caixa aberto agora
}

export type PeriodoPainel = 'hoje' | '7' | '30'

// Aviso em tempo real (SignalR) enviado pela API quando os números do painel mudam
export interface AvisoPainel {
  tipo: 'VendaPaga' | 'VendaCancelada' | 'VendaEstornada' | 'EstoqueMinimo'
  mensagem: string
}
