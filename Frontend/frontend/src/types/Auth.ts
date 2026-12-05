// Os dois perfis do sistema (iguais aos do backend, em Models/Perfis.cs)
export type Perfil = 'Administrador' | 'Caixa'

export interface LoginRequest {
  email: string
  senha: string
}

// O que a API devolve no POST /api/auth/login e no POST /api/auth/2fa/verificar.
// Administrador: o login vem com exige2FA = true e SEM token; o token só vem na verificação do código.
export interface LoginResponse {
  token: string
  id: number
  nome: string
  email: string
  perfil: Perfil
  exige2FA?: boolean
  desafioId?: number | null
  expiraEm?: string | null
  emailMascarado?: string | null
}

// Usuário guardado no navegador depois do login
export type AuthUser = LoginResponse
