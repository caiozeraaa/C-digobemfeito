import { NavLink } from 'react-router-dom'
import './Sidebar.css'

function Sidebar() {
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
    </aside>
  )
}

export default Sidebar