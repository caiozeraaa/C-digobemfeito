export type StatusVenda = 'Aberta' | 'Apresentada' | 'Paga' | 'Cancelada' | 'Estornada'
export type FormaPagamento = 'Dinheiro' | 'Pix' | 'Debito' | 'Credito'

export const FORMAS_PAGAMENTO: { forma: FormaPagamento; rotulo: string; icone: string }[] = [
  { forma: 'Dinheiro', rotulo: 'Dinheiro', icone: '💵' },
  { forma: 'Pix', rotulo: 'Pix', icone: '🔷' },
  { forma: 'Debito', rotulo: 'Débito', icone: '💳' },
  { forma: 'Credito', rotulo: 'Crédito', icone: '💳' },
]

export const rotuloForma = (f: string | null | undefined) =>
  FORMAS_PAGAMENTO.find((x) => x.forma === f)?.rotulo ?? '—'

export interface ItemVenda {
  id: number
  produtoId: number
  itemPaiId: number | null // a proteína extra aponta para a refeição
  categoria: 'Refeicao' | 'Proteina' | 'Bebida'
  nome: string
  precoUnitario: number
  quantidade: number
  proteinas: number | null
  subtotal: number
  lancadoEm: string
  lancadoPor: string | null
  removido: boolean
  removidoEm: string | null
  removidoPor: string | null
  autorizadoPor: string | null
  motivoRemocao: string | null
  removidoAposReceber: boolean
}

export interface Estorno {
  valor: number
  motivo: string
  devolveuEstoque: boolean
  solicitadoPor: string | null
  autorizadoPor: string | null
  criadoEm: string
}

// Tudo que envolve dinheiro (total, troco) vem calculado pela API
export interface Venda {
  id: number
  numero: number
  numeroFormatado: string // "#001"
  dataOperacional: string
  ficha: number | null
  clienteId: number | null
  clienteNome: string | null // null = Balcão
  status: StatusVenda
  total: number
  formaPagamento: FormaPagamento | null
  valorRecebido: number | null
  troco: number | null
  abertaEm: string
  apresentadaEm: string | null
  pagaEm: string | null
  operador: string | null
  canceladaEm: string | null
  motivoCancelamento: string | null
  canceladaPor: string | null
  cancelamentoAutorizadoPor: string | null
  quantidadeItens: number
  itens: ItemVenda[]
  estorno: Estorno | null
}

// Motivo e, quando a regra exige, e-mail e senha do Administrador
export interface Autorizacao {
  motivo?: string
  emailAdministrador?: string
  senhaAdministrador?: string
}

export interface FiltroVendas {
  de?: string  // "2026-12-05"
  ate?: string
  status?: StatusVenda
  forma?: FormaPagamento
  busca?: string
  apenasAbertas?: boolean
}
