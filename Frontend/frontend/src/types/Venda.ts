// Interface para o POST (o que enviamos)
export interface CriarVendaDTO {
  clienteId: number
  produtoId: number
  quantidade: number
}

// Interface para o POST (o que recebemos de volta)
export interface VendaCriada {
  id: number
  clienteId: number
  produtoId: number
  quantidade: number
  precoUnitario: number
  valorTotal: number
  dataVenda: string
}

// Interface para o GET (lista detalhada com nomes)
export interface VendaDetalhada {
  id: number
  clienteNome: string
  produtoNome: string
  quantidade: number
  precoUnitario: number
  valorTotal: number
  dataVenda: string
}