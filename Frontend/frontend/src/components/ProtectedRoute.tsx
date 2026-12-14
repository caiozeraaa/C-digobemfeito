import { type ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import type { Perfil } from '../types/Auth'
import AcessoNegadoPage from '../pages/AcessoNegadoPage'

interface Props {
  children: ReactNode
  // se informado, so esses perfis entram. sem a lista, basta estar logado.
  perfis?: Perfil[]
}

// "porteiro" das telas. isso so melhora a experiencia:
// a protecao de verdade esta no backend, que devolve 401/403.
function ProtectedRoute({ children, perfis }: Props) {
  const { user } = useAuth()

  if (!user) return <Navigate to="/login" replace />
  if (perfis && !perfis.includes(user.perfil)) return <AcessoNegadoPage />

  return <>{children}</>
}

export default ProtectedRoute
