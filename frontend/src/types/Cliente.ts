export interface Cliente {
  id: number
  nome: string
  telefone: string // só dígitos (a máscara é aplicada na tela)
  email: string | null
  cpf: string | null
  cep: string | null
  logradouro: string | null
  numero: string | null
  bairro: string | null
  cidade: string | null
  ativo: boolean
}

export type ClienteRequest = Omit<Cliente, 'id' | 'ativo'>
