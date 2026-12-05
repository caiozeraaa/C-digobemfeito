// Espelham os DTOs de Models/CaixaDtos.cs (a API devolve em camelCase)

export interface MovimentoCaixa {
  id: number
  tipo: 'Sangria' | 'Suprimento'
  valor: number
  motivo: string
  usuario: string | null
  autorizadoPor: string | null
  criadoEm: string
}

// Linha do fechamento cego: o que aconteceu, SEM valores
export interface LancamentoCego {
  tipo: 'Venda' | 'Estorno'
  numero: string
  hora: string
  status: string
  formaPagamento: string | null
}

// O que o operador vê do caixa aberto (nada que revele o total esperado da gaveta)
export interface CaixaAtual {
  aberto: boolean
  id: number | null
  dataOperacional: string | null
  abertoPor: string | null
  abertoEm: string | null
  saldoInicial: number | null
  totalSangrias: number
  limiteSangria: number
  suprimentoExigeSenha: boolean
  atendimentosAbertos: number
  movimentos: MovimentoCaixa[]
  lancamentos: LancamentoCego[]
}

export interface ComposicaoEsperado {
  saldoInicial: number
  vendasDinheiro: number
  suprimentos: number
  sangrias: number
  estornosDinheiro: number
  esperado: number
}

// Caixa com valores: resultado do fechamento e histórico (Administrador)
export interface Caixa {
  id: number
  dataOperacional: string
  status: 'Aberto' | 'Fechado'
  saldoInicial: number
  abertoPor: string | null
  abertoEm: string
  fechadoPor: string | null
  fechadoEm: string | null
  valorContado: number | null
  valorEsperado: number | null
  diferenca: number | null
  composicao: ComposicaoEsperado
  vendasPagas: number
  faturamentoTotal: number
  movimentos: MovimentoCaixa[]
}

export interface MovimentoCaixaRequest {
  valor: number
  motivo: string
  emailAdministrador?: string
  senhaAdministrador?: string
}
