import { useState, type FormEvent } from 'react'
import Modal from '../comum/Modal'
import ResumoCaixa from './ResumoCaixa'
import { mensagemDeErro } from '../../utils/erros'
import { lerValor } from '../../utils/formatadores'
import { caixaService } from '../../services/caixaService'
import type { Caixa, CaixaAtual } from '../../types/Caixa'

interface Props {
  caixa: CaixaAtual
  aoFechar: () => void
  aoConcluir: () => void // caixa fechado: a tela recarrega
}

// Fechamento CEGO (regra 28): o operador conta a gaveta e digita o valor ANTES de ver o esperado.
// Esperado e diferença só aparecem na resposta da API, depois que o caixa já está fechado.
function ModalFecharCaixa({ caixa, aoFechar, aoConcluir }: Props) {
  const [contado, setContado] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  const [resultado, setResultado] = useState<Caixa | null>(null)

  async function confirmar(e: FormEvent) {
    e.preventDefault()
    if (enviando) return
    const valor = lerValor(contado)
    if (Number.isNaN(valor) || valor < 0) { setErro('Informe quanto há em dinheiro na gaveta (ex.: 350,00).'); return }
    setEnviando(true)
    setErro(null)
    try {
      setResultado(await caixaService.fechar(valor))
    } catch (err) {
      setErro(mensagemDeErro(err))
      setEnviando(false)
    }
  }

  if (resultado) {
    return (
      <Modal titulo="Caixa fechado ✅" subtitulo="Resultado da conferência" aoFechar={aoConcluir}>
        <ResumoCaixa caixa={resultado} />
        <div className="modal-botoes">
          <button type="button" className="btn btn-primario" onClick={aoConcluir}>Concluir</button>
        </div>
      </Modal>
    )
  }

  const bloqueado = caixa.atendimentosAbertos > 0
  return (
    <Modal titulo="Fechar caixa" subtitulo="Conte o dinheiro da gaveta e informe o total" aoFechar={aoFechar}>
      <form onSubmit={confirmar} noValidate>
        {bloqueado && (
          <div className="alerta alerta-erro" role="alert">
            Ainda há {caixa.atendimentosAbertos} atendimento(s) em andamento. Receba e pague, ou cancele, antes de fechar.
          </div>
        )}
        <div className="resumo-autorizacao">
          Conte <strong>só o dinheiro em espécie</strong> (Pix e cartão não entram na gaveta).
          O valor esperado aparece depois que você confirmar.
        </div>
        <div className="campo">
          <label htmlFor="valorContado">Valor contado (R$) <span className="obrig">*</span></label>
          <input id="valorContado" className="input-dinheiro" inputMode="decimal" autoFocus placeholder="0,00"
            value={contado} onChange={(e) => setContado(e.target.value)} disabled={bloqueado} />
        </div>
        {erro && <div className="alerta alerta-erro" role="alert">{erro}</div>}
        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Voltar</button>
          <button type="submit" className="btn btn-perigo" disabled={enviando || bloqueado}>
            {enviando ? 'Fechando…' : 'Confirmar e fechar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalFecharCaixa
