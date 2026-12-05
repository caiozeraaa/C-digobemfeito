import type { Perfil } from '../types/Auth'

// Para onde cada perfil vai depois do login:
// o Administrador abre o painel do dono; o Caixa abre o atendimento.
export function telaInicial(perfil?: Perfil): string {
  return perfil === 'Administrador' ? '/painel' : '/atendimento'
}
