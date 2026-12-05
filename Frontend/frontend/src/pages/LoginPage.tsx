import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { authService } from '../services/authService'
import { useAuth } from '../context/AuthContext'
import { useToast } from '../context/ToastContext'
import Icone from '../components/comum/Icone'
import { mensagemDeErro } from '../utils/erros'
import { telaInicial } from '../utils/rotas'
import '../styles/login.css'

// Usuários de teste do seed. A caixa com eles só aparece em desenvolvimento
// (import.meta.env.DEV é falso no build de produção).
const credenciaisDemo = [
  { perfil: 'Administrador', email: 'admin@churrascaria.com', classe: 'admin', sigla: 'AS' },
  { perfil: 'Caixa', email: 'caixa@churrascaria.com', classe: 'caixa', sigla: 'BL' },
]

function LoginPage() {
  const [email, setEmail] = useState('')
  const [senha, setSenha] = useState('')
  const [carregando, setCarregando] = useState(false)
  const [erro, setErro] = useState('')

  const { user, login } = useAuth()
  const mostrarToast = useToast()
  const navigate = useNavigate()

  // Já logado? Vai direto para a tela inicial do perfil.
  if (user) return <Navigate to={telaInicial(user.perfil)} replace />

  const entrar = async (e: FormEvent) => {
    e.preventDefault()
    if (!email.trim() || !senha) {
      setErro('Informe e-mail e senha.')
      return
    }
    setErro('')
    setCarregando(true)
    try {
      const resposta = await authService.login({ email: email.trim(), senha })
      login(resposta)
      mostrarToast(`Bem-vindo(a), ${resposta.nome}!`)
      navigate(telaInicial(resposta.perfil), { replace: true })
    } catch (error) {
      setErro(mensagemDeErro(error, 'E-mail ou senha inválidos.'))
    } finally {
      setCarregando(false)
    }
  }

  return (
    <div className="login-pagina">
      <div className="login-shell">
        <div className="login-brand">
          {/* brasas animadas (só decoração) */}
          <i /><i /><i /><i /><i /><i />
          <div className="brand-logo"><Icone nome="chama" tamanho={34} /></div>
          <h1>Sabor <em>e</em> Brasa</h1>
          <p className="brand-sub">
            Atendimento ágil, caixa sem erro e o painel do dono atualizando ao vivo — tudo com o calor da brasa.
          </p>
          <ul className="brand-lista">
            <li><Icone nome="check" tamanho={18} />Comandas em poucos toques</li>
            <li><Icone nome="check" tamanho={18} />Autorizações e perdas sob controle</li>
            <li><Icone nome="check" tamanho={18} />Indicadores em tempo real</li>
          </ul>
          <span className="brand-versao">Sistema de gestão para churrascaria</span>
        </div>

        <div className="login-cartao">
          <div className="login-topo">
            <h2>Bem-vindo(a)! 👋</h2>
            <p>Entre para começar o expediente.</p>
          </div>

          <form noValidate onSubmit={entrar}>
            <div className="campo">
              <label htmlFor="lgEmail">E-mail</label>
              <input
                id="lgEmail"
                type="email"
                autoComplete="username"
                autoFocus
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="voce@churrascaria.com"
              />
            </div>
            <div className="campo">
              <label htmlFor="lgSenha">Senha</label>
              <input
                id="lgSenha"
                type="password"
                autoComplete="current-password"
                value={senha}
                onChange={(e) => setSenha(e.target.value)}
                placeholder="••••••"
              />
            </div>

            {erro && <div className="alerta alerta-erro">{erro}</div>}

            <button className="btn btn-primario btn-bloco" type="submit" disabled={carregando}>
              {carregando ? 'Entrando…' : 'Entrar'}
            </button>
          </form>

          {import.meta.env.DEV && (
            <div className="demo-box">
              <strong>🔑 Modo demonstração</strong> <span className="suave">— clique para preencher</span>
              <div className="creds">
                {credenciaisDemo.map((c) => (
                  <button
                    key={c.email}
                    type="button"
                    className="cred-card"
                    onClick={() => { setEmail(c.email); setSenha('123456') }}
                  >
                    <span className={`cred-av ${c.classe}`}>{c.sigla}</span>
                    <span className="cred-info">
                      <strong>{c.perfil}</strong>
                      <span>{c.email} · 123456</span>
                    </span>
                    <span className="cred-seta">→</span>
                  </button>
                ))}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  )
}

export default LoginPage
