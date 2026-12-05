import { useEffect, useState, type FormEvent } from 'react'
import axios from 'axios'
import { Navigate, useNavigate } from 'react-router-dom'
import { authService } from '../services/authService'
import { useAuth } from '../context/AuthContext'
import { useToast } from '../context/ToastContext'
import Icone from '../components/comum/Icone'
import { mensagemDeErro } from '../utils/erros'
import { telaInicial } from '../utils/rotas'
import type { LoginResponse } from '../types/Auth'
import '../styles/login.css'

// Usuários de teste do seed. A caixa com eles só aparece em desenvolvimento
// (import.meta.env.DEV é falso no build de produção).
const credenciaisDemo = [
  { perfil: 'Administrador', email: 'admin@churrascaria.com', classe: 'admin', sigla: 'AS' },
  { perfil: 'Caixa', email: 'caixa@churrascaria.com', classe: 'caixa', sigla: 'BL' },
]

// Minutos que faltam para o código vencer (arredonda para cima, nunca negativo)
const minutosRestantes = (expiraEm: string | null | undefined) =>
  expiraEm ? Math.max(0, Math.ceil((new Date(expiraEm).getTime() - Date.now()) / 60000)) : 0

function LoginPage() {
  const [email, setEmail] = useState('')
  const [senha, setSenha] = useState('')
  const [carregando, setCarregando] = useState(false)
  const [erro, setErro] = useState('')
  // 2FA do Administrador: depois da senha, a tela pede o código que chegou por e-mail
  const [desafio, setDesafio] = useState<LoginResponse | null>(null)
  const [codigo, setCodigo] = useState('')
  const [minutos, setMinutos] = useState(0)

  // Contador "expira em N min" (só enquanto a tela do código está aberta)
  useEffect(() => {
    if (!desafio) return
    const id = window.setInterval(() => setMinutos(minutosRestantes(desafio.expiraEm)), 1000)
    return () => window.clearInterval(id)
  }, [desafio])

  const { user, login } = useAuth()
  const mostrarToast = useToast()
  const navigate = useNavigate()

  // Já logado? Vai direto para a tela inicial do perfil.
  if (user) return <Navigate to={telaInicial(user.perfil)} replace />

  function concluir(resposta: LoginResponse) {
    login(resposta)
    mostrarToast(`Bem-vindo(a), ${resposta.nome}!`)
    navigate(telaInicial(resposta.perfil), { replace: true })
  }

  // 1º passo (e também o "Reenviar código": um login novo gera um código novo e invalida o anterior)
  const enviarCredenciais = async (reenvio = false) => {
    setErro('')
    setCarregando(true)
    try {
      const resposta = await authService.login({ email: email.trim(), senha })
      if (resposta.exige2FA) {
        setDesafio(resposta)
        setMinutos(minutosRestantes(resposta.expiraEm))
        setCodigo('')
        if (reenvio) mostrarToast('Novo código enviado.', 'info')
      } else {
        concluir(resposta)
      }
    } catch (error) {
      setErro(mensagemDeErro(error, 'E-mail ou senha inválidos.'))
    } finally {
      setCarregando(false)
    }
  }

  const entrar = (e: FormEvent) => {
    e.preventDefault()
    if (!email.trim() || !senha) {
      setErro('Informe e-mail e senha.')
      return
    }
    enviarCredenciais()
  }

  // 2º passo do Administrador
  const confirmarCodigo = async (e: FormEvent) => {
    e.preventDefault()
    if (!desafio?.desafioId) return
    if (codigo.length !== 6) {
      setErro('Digite os 6 dígitos do código.')
      return
    }
    setErro('')
    setCarregando(true)
    try {
      concluir(await authService.verificarCodigo(desafio.desafioId, codigo))
    } catch (error) {
      setErro(mensagemDeErro(error, 'Código inválido.'))
      setCodigo('')
      // Tentativas esgotadas ou código já usado: só um login novo resolve
      if (axios.isAxiosError(error) && (error.response?.data as { voltarAoLogin?: boolean } | undefined)?.voltarAoLogin) {
        setDesafio(null)
        setSenha('')
      }
    } finally {
      setCarregando(false)
    }
  }

  const voltar = () => {
    setDesafio(null)
    setCodigo('')
    setErro('')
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
          {desafio ? (
            <>
              <div className="login-topo">
                <h2>Confirmação em 2 etapas 🔐</h2>
                <p>Digite o código enviado ao e-mail <strong>{desafio.emailMascarado}</strong>.</p>
              </div>
              <form noValidate onSubmit={confirmarCodigo}>
                <div className="campo input-codigo">
                  <label htmlFor="lgCodigo">Código de 6 dígitos</label>
                  <input
                    id="lgCodigo"
                    inputMode="numeric"
                    autoComplete="one-time-code"
                    autoFocus
                    placeholder="000000"
                    value={codigo}
                    onChange={(e) => setCodigo(e.target.value.replace(/\D/g, '').slice(0, 6))}
                  />
                </div>
                <div className="suave codigo-info">
                  Validade de 10 minutos · {minutos > 0 ? `expira em ${minutos} min` : 'expirado'} · no máximo 5 tentativas
                </div>

                {erro && <div className="alerta alerta-erro">{erro}</div>}

                <button className="btn btn-primario btn-bloco" type="submit" disabled={carregando}>
                  {carregando ? 'Confirmando…' : 'Confirmar código'}
                </button>
                <div className="linha-2" style={{ marginTop: 12 }}>
                  <button type="button" className="btn btn-contorno" disabled={carregando} onClick={() => enviarCredenciais(true)}>Reenviar código</button>
                  <button type="button" className="btn btn-fantasma" onClick={voltar}>Voltar</button>
                </div>
              </form>
              {import.meta.env.DEV && (
                <div className="demo-box">🔑 Modo demonstração: com o e-mail no modo <strong>Log</strong>, o código aparece no console da API.</div>
              )}
            </>
          ) : (
          <>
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
              <p className="suave" style={{ margin: '10px 0 0', fontSize: 12.5 }}>O Administrador confirma com um código enviado por e-mail (2FA).</p>
            </div>
          )}
          </>
          )}
        </div>
      </div>
    </div>
  )
}

export default LoginPage
