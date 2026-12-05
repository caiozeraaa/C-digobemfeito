import { NavLink, useNavigate } from 'react-router-dom'
import { useAuth } from '../../context/AuthContext'
import Icone, { type NomeIcone } from '../comum/Icone'

interface ItemMenu { caminho: string; rotulo: string; icone: NomeIcone; soAdmin?: boolean }

// Itens do menu. Os marcados com soAdmin só aparecem para o Administrador.
const itens: ItemMenu[] = [
  { caminho: '/painel', rotulo: 'Painel', icone: 'painel', soAdmin: true },
  { caminho: '/atendimento', rotulo: 'Atendimento', icone: 'atendimento' },
  { caminho: '/caixa', rotulo: 'Caixa', icone: 'caixa' },
  { caminho: '/vendas', rotulo: 'Vendas', icone: 'vendas' },
  { caminho: '/clientes', rotulo: 'Clientes', icone: 'clientes' },
  { caminho: '/produtos', rotulo: 'Produtos', icone: 'produtos', soAdmin: true },
  { caminho: '/estoque', rotulo: 'Estoque', icone: 'estoque', soAdmin: true },
  { caminho: '/configuracoes', rotulo: 'Configurações', icone: 'configuracoes', soAdmin: true },
]

// "Ana Souza" -> "AS"
function iniciais(nome: string) {
  return nome.trim().split(/\s+/).slice(0, 2).map((p) => p[0].toUpperCase()).join('')
}

function MenuLateral() {
  const { user, isAdmin, logout } = useAuth()
  const navigate = useNavigate()

  const sair = () => {
    logout()
    navigate('/login', { replace: true })
  }

  return (
    <aside className="menu">
      <div className="menu-logo">
        <span className="logo-tile"><Icone nome="chama" tamanho={22} /></span>
        <div>
          <strong>Sabor e Brasa</strong>
          <span>Sistema de gestão</span>
        </div>
      </div>

      <nav className="menu-nav">
        {itens
          .filter((item) => !item.soAdmin || isAdmin)
          .map((item) => (
            <NavLink
              key={item.caminho}
              to={item.caminho}
              className={({ isActive }) => `menu-item${isActive ? ' ativo' : ''}`}
            >
              <Icone nome={item.icone} tamanho={19} />
              {item.rotulo}
            </NavLink>
          ))}
      </nav>

      <div className="menu-rodape">
        <div className="menu-user">
          <span className="avatar">{iniciais(user?.nome ?? '?')}</span>
          <div className="menu-usuario">
            <strong>{user?.nome}</strong>
            <span>{user?.perfil}</span>
          </div>
        </div>
        <button className="menu-item" onClick={sair}>
          <Icone nome="sair" tamanho={19} />
          Sair
        </button>
      </div>
    </aside>
  )
}

export default MenuLateral
