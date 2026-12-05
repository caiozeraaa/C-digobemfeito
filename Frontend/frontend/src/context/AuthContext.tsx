import { createContext, useContext, useState, type ReactNode } from 'react'
import type { AuthUser } from '../types/Auth'

interface AuthContextType {
  user: AuthUser | null
  isAuthenticated: boolean
  isAdmin: boolean
  login: (u: AuthUser) => void
  logout: () => void
}

const AuthContext = createContext<AuthContextType | null>(null)

// Lê o usuário salvo. Um login antigo, de antes dos perfis, é descartado
// para a pessoa entrar de novo e receber um token com o perfil.
function lerUsuarioSalvo(): AuthUser | null {
  const salvo = localStorage.getItem('auth')
  if (!salvo) return null
  const usuario = JSON.parse(salvo) as AuthUser
  return usuario.perfil ? usuario : null
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(lerUsuarioSalvo)

  const login = (u: AuthUser) => {
    setUser(u)
    localStorage.setItem('auth', JSON.stringify(u))
  }

  const logout = () => {
    setUser(null)
    localStorage.removeItem('auth')
  }

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: user !== null,
        // Só para esconder menus e botões. Quem garante a segurança é o backend (403).
        isAdmin: user?.perfil === 'Administrador',
        login,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth deve ser usado dentro de AuthProvider')
  return ctx
}
