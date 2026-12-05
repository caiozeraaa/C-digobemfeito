import { type ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import type { Perfil } from '../types/Auth'
import AcessoNegadoPage from '../pages/AcessoNegadoPage'

interface Props {
  children: ReactNode
  // Se informado, só esses perfis entram. Sem a lista, basta estar logado.
  perfis?: Perfil[]
}

// "Porteiro" das telas. Isso só melhora a experiência:
// a proteção de verdade está no backend, que devolve 401/403.
function ProtectedRoute({ children, perfis }: Props) {
  const { user } = useAuth()

  if (!user) return <Navigate to="/login" replace />
  if (perfis && !perfis.includes(user.perfil)) return <AcessoNegadoPage />

  return <>{children}</>
}

export default ProtectedRoute
