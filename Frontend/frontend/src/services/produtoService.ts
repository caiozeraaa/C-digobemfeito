import api from "./api";
import { Produto, NovoProduto } from '../types/produto'

export const produtoSevice = {

    listar : async (): Promise<Produto[]> => {
        const { data } = await api.get('/produto')
        return data
    },

    criar : async (p: NovoProduto): Promise<Produto> => {
        const { data } = await api.post('/produto', p)
        return data
    }
}