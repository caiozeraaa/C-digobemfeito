export interface Produto {
    id: number;
    nome: string;
    preco: number;
    estoque: number;
    ativo: boolean;
    foto?: string   // ✨ NOVO — ? = opcional (pode ser undefined)
}
export type NovoProduto = Omit<Produto, 'id'>