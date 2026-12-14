// categorias como o backend guarda (texto sem acento)
export type Categoria = 'Refeicao' | 'Proteina' | 'Bebida'

export interface Produto {
  id: number
  nome: string
  categoria: Categoria
  preco: number
  proteinasIncluidas: number | null // so refeicao
  estoque: number | null            // so bebida
  estoqueMinimo: number | null      // so bebida
  ativo: boolean
  fotoUrl: string | null            // ex.: /uploads/produtos/abc.png (null = sem foto)
}

// o que o front envia para criar/editar (sem id, ativo e foto)
export interface ProdutoRequest {
  nome: string
  categoria: Categoria
  preco: number
  proteinasIncluidas: number | null
  estoque: number | null
  estoqueMinimo: number | null
}
