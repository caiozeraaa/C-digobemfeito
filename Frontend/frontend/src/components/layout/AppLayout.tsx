import { Outlet } from 'react-router-dom'
import MenuLateral from './MenuLateral'

// Moldura das telas internas: menu à esquerda e a tela atual (Outlet) à direita.
function AppLayout() {
  return (
    <div className="app">
      <MenuLateral />
      <div className="conteudo">
        <Outlet />
      </div>
    </div>
  )
}

export default AppLayout
