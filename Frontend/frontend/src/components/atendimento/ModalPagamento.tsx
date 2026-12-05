import { useEffect, useRef, useState, type FormEvent } from 'react'
import Modal from '../comum/Modal'
import { mensagemDeErro } from '../../utils/erros'
import { formatarMoeda } from '../../utils/formatadores'
import { digitandoEmCampo } from '../../utils/teclado'
import { FORMAS_PAGAMENTO, type FormaPagamento, type Venda } from '../../types/Venda'

interface Props {
  venda: Venda
  formaInicial: FormaPagamento | null
  aoPagar: (forma: FormaPagamento, valorRecebido?: number) => Promise<void>
  aoFechar: () => void
}

function ModalPagamento({ venda, formaInicial, aoPagar, aoFechar }: Props) {
  const [forma, setForma] = useState<FormaPagamento | null>(formaInicial)
  const [recebido, setRecebido] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)
  const campoRecebido = useRef<HTMLInputElement>(null)
  const botaoConfirmar = useRef<HTMLButtonElement>(null)

  // Teclas 1 a 4 escolhem a forma (desligadas enquanto digita o valor recebido)
  useEffect(() => {
    const aoTeclar = (e: KeyboardEvent) => {
      if (digitandoEmCampo(e.target)) return
      const indice = ['1', '2', '3', '4'].indexOf(e.key)
      if (indice >= 0) {
        e.preventDefault()
        setForma(FORMAS_PAGAMENTO[indice].forma)
      }
    }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [])

  // Escolheu a forma: dinheiro vai para o campo do valor; as outras, para o botão (Enter confirma)
  useEffect(() => {
    if (forma === 'Dinheiro') campoRecebido.current?.focus()
    else if (forma) botaoConfirmar.current?.focus()
  }, [forma])

  // PRÉVIA do troco só para o caixa conferir na hora. O troco que vale é o calculado pela API.
  const valorRecebido = Number(recebido.replace(',', '.'))
  const dinheiroOk = recebido.trim() !== '' && !Number.isNaN(valorRecebido) && valorRecebido >= venda.total
  const trocoPrevia = Math.round((valorRecebido - venda.total) * 100) / 100
  const podeConfirmar = forma !== null && (forma !== 'Dinheiro' || dinheiroOk) && !enviando

  async function confirmar(e: FormEvent) {
    e.preventDefault()
    if (!forma) { setErro('Escolha a forma de pagamento.'); return }
    if (!podeConfirmar) return
    setEnviando(true)
    setErro(null)
    try {
      await aoPagar(forma, forma === 'Dinheiro' ? valorRecebido : undefined)
    } catch (err) {
      setErro(mensagemDeErro(err))
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Pagamento" subtitulo={`${venda.numeroFormatado} · ${venda.clienteNome ?? 'Balcão'}`} aoFechar={aoFechar}>
      <form onSubmit={confirmar} noValidate>
        <div className="valor-destaque">{formatarMoeda(venda.total)}</div>

        <div className="grade-pagamento" role="radiogroup" aria-label="Forma de pagamento">
          {FORMAS_PAGAMENTO.map((f, i) => (
            <button key={f.forma} type="button" role="radio" aria-checked={forma === f.forma}
              className={`botao-pagamento${forma === f.forma ? ' selecionada' : ''}`} onClick={() => setForma(f.forma)}>
              <span className="pag-icone" aria-hidden="true">{f.icone}</span>
              {f.rotulo}
              <span className="pag-atalho" aria-hidden="true">{i + 1}</span>
            </button>
          ))}
        </div>

        {forma === 'Dinheiro' && (
          <>
            <div className="campo">
              <label htmlFor="pagRecebido">Valor recebido</label>
              <input id="pagRecebido" ref={campoRecebido} type="number" step="0.01" min="0" inputMode="decimal" placeholder="0,00"
                value={recebido} onChange={(e) => setRecebido(e.target.value)} />
              <div className="chips">
                {[50, 100, 200].map((x) => (
                  <button key={x} type="button" className="chip" onClick={() => setRecebido(String(x))}>R$ {x}</button>
                ))}
              </div>
            </div>
            <div className={`troco-destaque ${dinheiroOk ? 'ok' : 'insuficiente'}`}>
              <span>Troco</span>
              <strong>{dinheiroOk ? formatarMoeda(trocoPrevia) : 'Valor insuficiente'}</strong>
            </div>
          </>
        )}

        {erro && <div className="alerta alerta-erro" role="alert">{erro}</div>}

        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Voltar</button>
          <button ref={botaoConfirmar} type="submit" className="btn btn-sucesso" disabled={!podeConfirmar}>
            {enviando ? 'Registrando…' : 'Confirmar pagamento'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalPagamento
