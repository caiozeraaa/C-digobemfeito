import { useNavigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'
import { telaInicial } from '../utils/rotas'

function AcessoNegadoPage() {
  const { user } = useAuth()
  const navigate = useNavigate()

  return (
    <div className="tela centro">
      <div className="cartao acesso-cartao">
        <span style={{ fontSize: 44 }} aria-hidden="true">🔒</span>
        <h2 style={{ margin: 0 }}>Acesso negado</h2>
        <p className="suave" style={{ margin: 0 }}>
          Seu perfil ({user?.perfil}) não tem permissão para esta área.
        </p>
        <button className="btn btn-primario" onClick={() => navigate(telaInicial(user?.perfil))}>
          Ir para o início
        </button>
      </div>
    </div>
  )
}

export default AcessoNegadoPage
