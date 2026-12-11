import api from './api'
import { baixarArquivo } from './arquivoService'
import type { Cliente, ClienteRequest } from '../types/Cliente'

export const clienteService = {
  // A busca é feita no servidor (nome, e-mail, telefone ou CPF)
  listar: async (busca?: string, apenasAtivos = false): Promise<Cliente[]> => {
    const { data } = await api.get<Cliente[]>('/clientes', { params: { busca: busca || undefined, apenasAtivos } })
    return data
  },

  // Excel ou CSV com a mesma busca da tela
  exportar: (busca: string, formato: 'csv' | 'xlsx'): Promise<void> =>
    baixarArquivo('/clientes/exportar', { busca: busca || undefined, formato }, `clientes.${formato}`),

  criar: async (c: ClienteRequest): Promise<Cliente> => {
    const { data } = await api.post<Cliente>('/clientes', c)
    return data
  },

  atualizar: async (id: number, c: ClienteRequest): Promise<Cliente> => {
    const { data } = await api.put<Cliente>(`/clientes/${id}`, c)
    return data
  },

  // Não existe excluir: cliente com vendas é desativado
  alterarAtivo: async (id: number, ativo: boolean): Promise<Cliente> => {
    const { data } = await api.patch<Cliente>(`/clientes/${id}/ativo`, { ativo })
    return data
  },
}
