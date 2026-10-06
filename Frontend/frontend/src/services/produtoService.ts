import api from "./api";
import type { Produto, NovoProduto } from '../types/Produto'

export const produtoService = {

    listar : async (): Promise<Produto[]> => {
        const { data } = await api.get('/produtos')
        return data
    },

    criar : async (p: NovoProduto): Promise<Produto> => {
        const { data } = await api.post('/produtos', p)
        return data
    },

    excluir : async (id: number): Promise<void> => {
        await api.delete(`/produtos/${id}`)
    }
}
