import { NavLink } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import './Sidebar.css'

function Sidebar() {
  const { user, logout } = useAuth()

  return (
    <aside className="sidebar">
      <div className="sidebar-logo">
        <h2>MinhaApp</h2>
      </div>
      
      <nav className="sidebar-nav">
        <NavLink 
          to="/dashboard" 
          className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}
        >
          <span className="sidebar-link-icon">📊</span>
          Dashboard
        </NavLink>
        <NavLink 
          to="/vendas" 
          className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}
        >
          <span className="sidebar-link-icon">💰</span>
          Vendas
        </NavLink>
        <NavLink 
          to="/produtos" 
          className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}
        >
          <span className="sidebar-link-icon">📦</span>
          Produtos
        </NavLink>
        <NavLink 
          to="/clientes" 
          className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}
        >
          <span className="sidebar-link-icon">👤</span>
          Clientes
        </NavLink>
      </nav>

      <div className="sidebar-footer">
        <div className="sidebar-user-info">
          <div className="sidebar-user-avatar">
            {user?.nome?.charAt(0).toUpperCase() || 'U'}
          </div>
          <div className="sidebar-user-text">
            <p className="sidebar-user-name">{user?.nome || 'Usuário'}</p>
            <p className="sidebar-user-role">Administrador</p>
          </div>
        </div>
        
        <button className="btn-sair" onClick={logout}>
          <span>🚪</span>
          <span>Sair do Sistema</span>
        </button>
      </div>
    </aside>
  )
}

export default Sidebar