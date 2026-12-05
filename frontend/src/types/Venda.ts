// O que enviamos no POST/PUT
export interface CriarVendaDTO {
  clienteId: number
  produtoId: number
  quantidade: number
}

// O que recebemos do POST (com IDs numéricos)
export interface VendaCriada {
  id: number
  clienteId: number
  produtoId: number
  quantidade: number
  precoUnitario: number
  valorTotal: number
  dataVenda: string
}

// O que recebemos do GET (lista detalhada com nomes E IDs)
export interface VendaDetalhada {
  id: number
  clienteId: number      // ✅ ADICIONADO (permite editar)
  clienteNome: string
  produtoId: number      // ✅ ADICIONADO (permite editar)
  produtoNome: string
  quantidade: number
  precoUnitario: number
  valorTotal: number
  dataVenda: string
}