import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom'
import { AuthProvider, useAuth } from './context/AuthContext'
import { ToastProvider } from './context/ToastContext'
import AppLayout from './components/layout/AppLayout'
import ProtectedRoute from './components/ProtectedRoute'
import LoginPage from './pages/LoginPage'
import PainelPage from './pages/PainelPage'
import AtendimentoPage from './pages/AtendimentoPage'
import ProdutosPage from './pages/ProdutosPage'
import ClientesPage from './pages/ClientesPage'
import VendasPage from './pages/VendasPage'
import CaixaPage from './pages/CaixaPage'
import EstoquePage from './pages/EstoquePage'
import ConfiguracoesPage from './pages/ConfiguracoesPage'
import { telaInicial } from './utils/rotas'

// "/" leva cada perfil para a sua tela inicial
function Inicio() {
  const { user } = useAuth()
  return <Navigate to={user ? telaInicial(user.perfil) : '/login'} replace />
}

function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <ToastProvider>
          <Routes>
            <Route path="/login" element={<LoginPage />} />

            {/* Telas internas: exigem login e usam o menu lateral */}
            <Route element={<ProtectedRoute><AppLayout /></ProtectedRoute>}>
              <Route path="/painel" element={<ProtectedRoute perfis={['Administrador']}><PainelPage /></ProtectedRoute>} />
              <Route path="/atendimento" element={<AtendimentoPage />} />
              <Route path="/vendas" element={<VendasPage />} />
              <Route path="/clientes" element={<ClientesPage />} />
              <Route path="/produtos" element={<ProtectedRoute perfis={['Administrador']}><ProdutosPage /></ProtectedRoute>} />
              <Route path="/caixa" element={<CaixaPage />} />
              <Route path="/estoque" element={<ProtectedRoute perfis={['Administrador']}><EstoquePage /></ProtectedRoute>} />
              <Route path="/configuracoes" element={<ProtectedRoute perfis={['Administrador']}><ConfiguracoesPage /></ProtectedRoute>} />
            </Route>

            <Route path="*" element={<Inicio />} />
          </Routes>
        </ToastProvider>
      </AuthProvider>
    </BrowserRouter>
  )
}

export default App
