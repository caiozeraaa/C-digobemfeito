import api from './api'
import type { Caixa, CaixaAtual, MovimentoCaixaRequest } from '../types/Caixa'

export const caixaService = {
  // os dois perfis
  atual: async (): Promise<CaixaAtual> => (await api.get<CaixaAtual>('/caixas/atual')).data,
  abrir: async (saldoInicial: number): Promise<CaixaAtual> =>
    (await api.post<CaixaAtual>('/caixas/abrir', { saldoInicial })).data,
  sangria: async (req: MovimentoCaixaRequest): Promise<CaixaAtual> =>
    (await api.post<CaixaAtual>('/caixas/atual/sangrias', req)).data,
  suprimento: async (req: MovimentoCaixaRequest): Promise<CaixaAtual> =>
    (await api.post<CaixaAtual>('/caixas/atual/suprimentos', req)).data,
  // fechamento cego: o operador informa o contado e so depois recebe esperado e diferenca
  fechar: async (valorContado: number): Promise<Caixa> =>
    (await api.post<Caixa>('/caixas/atual/fechar', { valorContado })).data,

  // so administrador
  listar: async (de: string, ate: string): Promise<Caixa[]> =>
    (await api.get<Caixa[]>('/caixas', { params: { de, ate } })).data,
  detalhe: async (id: number): Promise<Caixa> => (await api.get<Caixa>(`/caixas/${id}`)).data,
}
