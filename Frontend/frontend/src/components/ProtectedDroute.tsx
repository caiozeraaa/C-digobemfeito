import { type ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'

function ProtectedRoute({ children }: { children: ReactNode }) {
  const { isAuthenticated } = useAuth()

  // Se NÃO estiver autenticado, manda para o login
  if (!isAuthenticated) {
    return <Navigate to="/login" replace />
  }

  // Se ESTIVER autenticado, renderiza o conteúdo protegido
  return <>{children}</>
}

export default ProtectedRoute