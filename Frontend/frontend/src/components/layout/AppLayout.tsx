import { Outlet } from 'react-router-dom'
import MenuLateral from './MenuLateral'

// moldura das telas internas: menu a esquerda e a tela atual (outlet) a direita.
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
