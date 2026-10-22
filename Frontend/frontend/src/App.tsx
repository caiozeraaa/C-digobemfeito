import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom'
import { AuthProvider, useAuth } from './context/AuthContext'
import Sidebar from './components/Sidebar'
import ProtectedRoute from './components/ProtectedDroute'
import LoginPage from './pages/LoginPage'
import ProdutosPage from './pages/ProdutosPage'
import ClientesPage from './pages/ClientesPage'
import VendasPage from './pages/VendasPage' // ✅ ADICIONADO: Import da página de Vendas
import './App.css' // ✅ ADICIONADO: Volta o CSS que define app-layout e app-main

function Layout() {
  const { isAuthenticated } = useAuth()

  return (
    // ✅ SUBSTITUÍDO: inline styles pelas classes do App.css
    <div className="app-layout">
      {/* Sidebar só aparece se estiver autenticado */}
      {isAuthenticated && <Sidebar />}
      
      <main className="app-main">
        <Routes>
          {/* Rota pública de login */}
          <Route path="/login" element={<LoginPage />} />
          
          {/* Redireciona a raiz para Vendas (mude para "/produtos" se preferir) */}
          <Route path="/" element={<Navigate to="/vendas" replace />} />
          
          {/* Rotas protegidas */}
          <Route path="/vendas" element={
            <ProtectedRoute><VendasPage /></ProtectedRoute>
          } />
          
          <Route path="/produtos" element={
            <ProtectedRoute><ProdutosPage /></ProtectedRoute>
          } />
          
          <Route path="/clientes" element={
            <ProtectedRoute><ClientesPage /></ProtectedRoute>
          } />
        </Routes>
      </main>
    </div>
  )
}

function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Layout />
      </AuthProvider>
    </BrowserRouter>
  )
}

export default App