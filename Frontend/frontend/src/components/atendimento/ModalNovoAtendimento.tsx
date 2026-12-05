import { useState, type FormEvent } from 'react'
import Modal from '../comum/Modal'
import { mensagemDeErro } from '../../utils/erros'

interface Props {
  fichaObrigatoria: boolean
  aoConfirmar: (ficha: number | null) => Promise<void>
  aoFechar: () => void
}

// F2/F3 abre este modal com o campo da ficha já focado: digita a ficha e Enter.
function ModalNovoAtendimento({ fichaObrigatoria, aoConfirmar, aoFechar }: Props) {
  const [ficha, setFicha] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function confirmar(e: FormEvent) {
    e.preventDefault()
    if (enviando) return
    const numero = ficha.trim() === '' ? null : Number(ficha)
    if (numero === null && fichaObrigatoria) { setErro('Informe o número da ficha.'); return }
    if (numero !== null && (!Number.isInteger(numero) || numero < 1 || numero > 9999)) { setErro('A ficha deve ser um número de 1 a 9999.'); return }
    setEnviando(true)
    setErro(null)
    try {
      await aoConfirmar(numero)
    } catch (err) {
      setErro(mensagemDeErro(err))
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Novo atendimento" subtitulo="O número do atendimento (#001, #002…) é gerado automaticamente." aoFechar={aoFechar}>
      <form onSubmit={confirmar} noValidate>
        <div className="campo">
          <label htmlFor="novaFicha">
            Ficha física {fichaObrigatoria ? <span className="obrig">*</span> : <span className="suave">(opcional)</span>}
          </label>
          <input id="novaFicha" type="number" inputMode="numeric" min="1" max="9999" autoFocus placeholder="Ex.: 12"
            value={ficha} onChange={(e) => setFicha(e.target.value)} />
        </div>
        {erro && <div className="alerta alerta-erro" role="alert">{erro}</div>}
        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Cancelar</button>
          <button type="submit" className="btn btn-primario" disabled={enviando}>{enviando ? 'Abrindo…' : 'Abrir atendimento'}</button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalNovoAtendimento
