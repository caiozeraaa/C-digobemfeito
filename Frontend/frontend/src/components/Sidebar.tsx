import { NavLink } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import './Sidebar.css'

function Sidebar() {
  // ✅ CORREÇÃO: Chamar o hook para pegar user e logout
  const { user, logout } = useAuth()

  return (
    <aside className="sidebar">
      <div className="sidebar-logo">
        <h2>MinhaApp</h2>
      </div>
      
      <nav className="sidebar-nav">
        <NavLink to="/vendas" className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}>
          <span className="sidebar-link-icon">💰</span>
          Vendas
        </NavLink>
        <NavLink to="/produtos" className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}>
          <span className="sidebar-link-icon">📦</span>
          Produtos
        </NavLink>
        <NavLink to="/clientes" className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}>
          <span className="sidebar-link-icon">👤</span>
          Clientes
        </NavLink>
      </nav>

      {/* ✅ Rodapé da Sidebar com informações do usuário e botão de sair */}
      <div className="sidebar-footer">
        <p className="sidebar-user">👤 {user?.nome || 'Usuário'}</p>
        <button className="btn btn-sair" onClick={logout}>
          🚪 Sair
        </button>
      </div>
    </aside>
  )
}

export default Sidebar