// Os dois perfis do sistema (iguais aos do backend, em Models/Perfis.cs)
export type Perfil = 'Administrador' | 'Caixa'

export interface LoginRequest {
  email: string
  senha: string
}

// O que a API devolve no POST /api/auth/login
export interface LoginResponse {
  token: string
  id: number
  nome: string
  email: string
  perfil: Perfil
}

// Usuário guardado no navegador depois do login
export type AuthUser = LoginResponse
