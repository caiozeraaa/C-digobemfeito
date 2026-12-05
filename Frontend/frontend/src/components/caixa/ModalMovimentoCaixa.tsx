import { useState, type FormEvent } from 'react'
import axios from 'axios'
import Modal from '../comum/Modal'
import { mensagemDeErro } from '../../utils/erros'
import { formatarMoeda, lerValor } from '../../utils/formatadores'
import type { CaixaAtual, MovimentoCaixaRequest } from '../../types/Caixa'

interface Props {
  tipo: 'Sangria' | 'Suprimento'
  caixa: CaixaAtual
  aoConfirmar: (dados: MovimentoCaixaRequest) => Promise<void>
  aoFechar: () => void
}

const SUGESTOES = {
  Sangria: ['Excesso de dinheiro na gaveta', 'Pagamento de fornecedor', 'Depósito no banco'],
  Suprimento: ['Reforço de troco', 'Troco em moedas'],
}

// Sangria (retirada) e suprimento (reforço de troco).
// O bloco do Administrador aparece quando a regra exige: suprimento (se a configuração pedir)
// ou sangria que passa do limite somado do caixa. Quem decide de verdade é a API.
function ModalMovimentoCaixa({ tipo, caixa, aoConfirmar, aoFechar }: Props) {
  const [valor, setValor] = useState('')
  const [motivo, setMotivo] = useState('')
  const [email, setEmail] = useState('')
  const [senha, setSenha] = useState('')
  const [erros, setErros] = useState<{ valor?: string; motivo?: string; email?: string; senha?: string }>({})
  const [erroServidor, setErroServidor] = useState<string | null>(null)
  const [forcarAutorizacao, setForcarAutorizacao] = useState(false) // a API pediu (403)
  const [enviando, setEnviando] = useState(false)

  const numero = lerValor(valor)
  const disponivel = Math.max(0, caixa.limiteSangria - caixa.totalSangrias)
  const exigeAutorizacao = forcarAutorizacao || (tipo === 'Suprimento'
    ? caixa.suprimentoExigeSenha
    : !Number.isNaN(numero) && numero > disponivel)

  async function confirmar(e: FormEvent) {
    e.preventDefault()
    if (enviando) return
    const novos: typeof erros = {}
    if (Number.isNaN(numero) || numero <= 0) novos.valor = 'Informe um valor maior que zero (ex.: 150,00).'
    if (motivo.trim().length < 3) novos.motivo = 'Informe o motivo.'
    if (exigeAutorizacao) {
      if (!email.trim()) novos.email = 'Informe o e-mail do Administrador.'
      if (!senha) novos.senha = 'Informe a senha.'
    }
    setErros(novos)
    if (Object.keys(novos).length > 0) return

    setEnviando(true)
    setErroServidor(null)
    try {
      await aoConfirmar({
        valor: numero,
        motivo: motivo.trim(),
        ...(exigeAutorizacao ? { emailAdministrador: email.trim(), senhaAdministrador: senha } : {}),
      })
    } catch (erro) {
      if (axios.isAxiosError(erro) && erro.response?.status === 403) setForcarAutorizacao(true)
      setErroServidor(mensagemDeErro(erro))
      setSenha('')
      setEnviando(false)
    }
  }

  const titulo = tipo === 'Sangria' ? 'Sangria (retirada de dinheiro)' : 'Suprimento (reforço de troco)'
  return (
    <Modal titulo={titulo} aoFechar={aoFechar}>
      <form onSubmit={confirmar} noValidate>
        {tipo === 'Sangria' && (
          <div className="resumo-autorizacao">
            Sem autorização, ainda dá para retirar <strong>{formatarMoeda(disponivel)}</strong> neste caixa
            (limite {formatarMoeda(caixa.limiteSangria)} · já retirado {formatarMoeda(caixa.totalSangrias)}).
          </div>
        )}

        <div className="campo">
          <label htmlFor="movValor">Valor (R$) <span className="obrig">*</span></label>
          <input id="movValor" className="input-dinheiro" inputMode="decimal" autoFocus placeholder="0,00"
            value={valor} onChange={(e) => setValor(e.target.value)} />
          {erros.valor && <div className="erro-campo">{erros.valor}</div>}
        </div>

        <div className="campo">
          <label htmlFor="movMotivo">Motivo <span className="obrig">*</span></label>
          <div className="chips">
            {SUGESTOES[tipo].map((s) => (
              <button key={s} type="button" className={`chip${motivo === s ? ' chip-ativa' : ''}`} onClick={() => setMotivo(s)}>{s}</button>
            ))}
          </div>
          <input id="movMotivo" value={motivo} maxLength={200} placeholder="Descreva o motivo" onChange={(e) => setMotivo(e.target.value)} />
          {erros.motivo && <div className="erro-campo">{erros.motivo}</div>}
        </div>

        {exigeAutorizacao && (
          <div className="bloco-autorizacao">
            <div className="autorizacao-titulo">🔒 Autorização do Administrador exigida</div>
            <div className="linha-2">
              <div className="campo">
                <label htmlFor="movEmail">E-mail do Administrador</label>
                <input id="movEmail" type="email" autoComplete="off" value={email} onChange={(e) => setEmail(e.target.value)} />
                {erros.email && <div className="erro-campo">{erros.email}</div>}
              </div>
              <div className="campo">
                <label htmlFor="movSenha">Senha</label>
                <input id="movSenha" type="password" autoComplete="new-password" value={senha} onChange={(e) => setSenha(e.target.value)} />
                {erros.senha && <div className="erro-campo">{erros.senha}</div>}
              </div>
            </div>
          </div>
        )}

        {erroServidor && <div className="alerta alerta-erro" role="alert">{erroServidor}</div>}

        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Voltar</button>
          <button type="submit" className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Registrando…' : `Registrar ${tipo.toLowerCase()}`}
          </button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalMovimentoCaixa
