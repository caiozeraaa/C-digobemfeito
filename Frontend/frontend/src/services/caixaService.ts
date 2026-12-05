import api from './api'
import type { Caixa, CaixaAtual, MovimentoCaixaRequest } from '../types/Caixa'

export const caixaService = {
  // Os dois perfis
  atual: async (): Promise<CaixaAtual> => (await api.get<CaixaAtual>('/caixas/atual')).data,
  abrir: async (saldoInicial: number): Promise<CaixaAtual> =>
    (await api.post<CaixaAtual>('/caixas/abrir', { saldoInicial })).data,
  sangria: async (req: MovimentoCaixaRequest): Promise<CaixaAtual> =>
    (await api.post<CaixaAtual>('/caixas/atual/sangrias', req)).data,
  suprimento: async (req: MovimentoCaixaRequest): Promise<CaixaAtual> =>
    (await api.post<CaixaAtual>('/caixas/atual/suprimentos', req)).data,
  // Fechamento cego: o operador informa o contado e SÓ DEPOIS recebe esperado e diferença
  fechar: async (valorContado: number): Promise<Caixa> =>
    (await api.post<Caixa>('/caixas/atual/fechar', { valorContado })).data,

  // Só Administrador
  listar: async (de: string, ate: string): Promise<Caixa[]> =>
    (await api.get<Caixa[]>('/caixas', { params: { de, ate } })).data,
  detalhe: async (id: number): Promise<Caixa> => (await api.get<Caixa>(`/caixas/${id}`)).data,
}
