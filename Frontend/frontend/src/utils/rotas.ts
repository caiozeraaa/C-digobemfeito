import type { Perfil } from '../types/Auth'

// para onde cada perfil vai depois do login:
// o administrador abre o painel do dono; o caixa abre o atendimento.
export function telaInicial(perfil?: Perfil): string {
  return perfil === 'Administrador' ? '/painel' : '/atendimento'
}
