import { useState, type FormEvent, type ReactNode } from 'react'
import Modal from '../comum/Modal'
import { mensagemDeErro } from '../../utils/erros'
import type { Autorizacao } from '../../types/Venda'

interface Props {
  titulo: string
  resumo: ReactNode
  // true: motivo obrigatório + e-mail e senha do Administrador (conferidos pela API)
  exigeAutorizacao: boolean
  sugestoes?: string[]
  extra?: ReactNode // ex.: a opção "devolver bebidas ao estoque" do estorno
  textoConfirmar?: string
  aoConfirmar: (dados: Autorizacao) => Promise<void>
  aoFechar: () => void
}

// Usado para remover item, cancelar atendimento e estornar venda.
// A senha digitada vai junto com a ação, na mesma requisição, e não fica guardada em lugar nenhum.
function ModalMotivo({ titulo, resumo, exigeAutorizacao, sugestoes = ['Erro de lançamento', 'Cliente desistiu', 'Cortesia'], extra, textoConfirmar = 'Confirmar', aoConfirmar, aoFechar }: Props) {
  const [motivo, setMotivo] = useState('')
  const [email, setEmail] = useState('')
  const [senha, setSenha] = useState('')
  const [erros, setErros] = useState<{ motivo?: string; email?: string; senha?: string }>({})
  const [erroServidor, setErroServidor] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function confirmar(e: FormEvent) {
    e.preventDefault()
    if (enviando) return
    const novos: typeof erros = {}
    if (exigeAutorizacao) {
      if (!motivo.trim()) novos.motivo = 'Informe o motivo.'
      if (!email.trim()) novos.email = 'Informe o e-mail do Administrador.'
      if (!senha) novos.senha = 'Informe a senha.'
    }
    setErros(novos)
    if (Object.keys(novos).length > 0) return

    setEnviando(true)
    setErroServidor(null)
    try {
      await aoConfirmar({
        motivo: motivo.trim() || undefined,
        ...(exigeAutorizacao ? { emailAdministrador: email.trim(), senhaAdministrador: senha } : {}),
      })
      // deu certo: quem abriu o modal fecha ele
    } catch (erro) {
      setErroServidor(mensagemDeErro(erro))
      setSenha('') // senha recusada: limpa para digitar de novo
      setEnviando(false)
    }
  }

  return (
    <Modal titulo={titulo} aoFechar={aoFechar}>
      <form onSubmit={confirmar} noValidate>
        <div className="resumo-autorizacao">{resumo}</div>

        <div className="campo">
          <label htmlFor="motivo">
            Motivo {exigeAutorizacao ? <span className="obrig">*</span> : <span className="suave">(opcional)</span>}
          </label>
          <div className="chips">
            {sugestoes.map((s) => (
              <button key={s} type="button" className={`chip${motivo === s ? ' chip-ativa' : ''}`} onClick={() => setMotivo(s)}>{s}</button>
            ))}
          </div>
          <input id="motivo" value={motivo} maxLength={200} autoFocus placeholder="Descreva o motivo" onChange={(e) => setMotivo(e.target.value)} />
          {erros.motivo && <div className="erro-campo">{erros.motivo}</div>}
        </div>

        {extra}

        {exigeAutorizacao && (
          <div className="bloco-autorizacao">
            <div className="autorizacao-titulo">🔒 Autorização do Administrador exigida</div>
            <div className="linha-2">
              <div className="campo">
                <label htmlFor="autEmail">E-mail do Administrador</label>
                <input id="autEmail" type="email" autoComplete="off" value={email} onChange={(e) => setEmail(e.target.value)} />
                {erros.email && <div className="erro-campo">{erros.email}</div>}
              </div>
              <div className="campo">
                <label htmlFor="autSenha">Senha</label>
                <input id="autSenha" type="password" autoComplete="new-password" value={senha} onChange={(e) => setSenha(e.target.value)} />
                {erros.senha && <div className="erro-campo">{erros.senha}</div>}
              </div>
            </div>
          </div>
        )}

        {erroServidor && <div className="alerta alerta-erro" role="alert">{erroServidor}</div>}

        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Voltar</button>
          <button type="submit" className="btn btn-perigo" disabled={enviando}>{enviando ? 'Confirmando…' : textoConfirmar}</button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalMotivo
