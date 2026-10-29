import { useState, useEffect } from 'react' // ✅ Adicionado useEffect
import { useNavigate } from 'react-router-dom'
import { authService } from '../services/authService'
import { useAuth } from '../context/AuthContext'
import type { LoginRequest } from '../types/Auth'
import './LoginPage.css'

function LoginPage() {
  const [email, setEmail] = useState('')
  const [senha, setSenha] = useState('')
  const [loading, setLoading] = useState(false)
  const [erro, setErro] = useState('')
  
  // ✅ Adicionado isAuthenticated
  const { login, isAuthenticated } = useAuth()
  const navigate = useNavigate()

  // ✅ NOVO: Se já estiver logado, manda para vendas imediatamente
  useEffect(() => {
    if (isAuthenticated) {
      navigate('/vendas', { replace: true })
    }
  }, [isAuthenticated, navigate])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setErro('')
    setLoading(true)

    try {
      const dados: LoginRequest = { email, senha }
      const response = await authService.login(dados)
      
      login({ token: response.token, nome: response.nome, email: response.email })
      navigate('/vendas', { replace: true })
    } catch (error: any) {
      setErro(error.response?.data?.message || 'Falha ao realizar login. Verifique suas credenciais.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="login-container">
      <form className="form-card login-card" onSubmit={handleSubmit}>
        <h2 className="form-title" style={{ justifyContent: 'center' }}>
          <span className="form-title-icon">🔐</span>
          Acesso ao Sistema
        </h2>

        {erro && <div className="mensagem mensagem-erro" style={{ marginBottom: '1rem' }}>{erro}</div>}

        <div className="campo">
          <label htmlFor="email">E-mail</label>
          <input
            id="email"
            type="email"
            value={email}
            onChange={e => setEmail(e.target.value)}
            placeholder="admin@teste.com"
            required
            disabled={loading}
          />
        </div>

        <div className="campo">
          <label htmlFor="senha">Senha</label>
          <input
            id="senha"
            type="password"
            value={senha}
            onChange={e => setSenha(e.target.value)}
            placeholder="••••••"
            required
            disabled={loading}
          />
        </div>

        <button
          type="submit"
          className={`btn btn-primario ${loading ? 'btn-loading' : ''}`}
          disabled={loading}
          style={{ width: '100%', marginTop: '1rem' }}
        >
          {loading ? 'Entrando...' : 'Entrar'}
        </button>
      </form>
    </div>
  )
}

export default LoginPage