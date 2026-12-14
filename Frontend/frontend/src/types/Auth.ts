// os dois perfis do sistema (iguais aos do backend, em models/perfis.cs)
export type Perfil = 'Administrador' | 'Caixa'

export interface LoginRequest {
  email: string
  senha: string
}

// o que a api devolve no post /api/auth/login e no post /api/auth/2fa/verificar.
// administrador: o login vem com exige2fa = true e sem token; o token so vem na verificacao do codigo.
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

// usuario guardado no navegador depois do login
export type AuthUser = LoginResponse
