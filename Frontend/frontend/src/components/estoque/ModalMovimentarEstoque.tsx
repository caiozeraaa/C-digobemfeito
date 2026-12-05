import { useState, type FormEvent } from 'react'
import Modal from '../comum/Modal'
import { mensagemDeErro } from '../../utils/erros'
import type { Produto } from '../../types/Produto'
import type { MovimentarEstoqueRequest, TipoManual } from '../../types/Estoque'

interface Props {
  bebidas: Produto[]
  produtoInicial: Produto | null
  aoConfirmar: (dados: MovimentarEstoqueRequest) => Promise<void>
  aoFechar: () => void
}

const TIPOS: { tipo: TipoManual; rotulo: string; ajuda: string }[] = [
  { tipo: 'Entrada', rotulo: 'Entrada', ajuda: 'Chegou mercadoria: soma ao estoque.' },
  { tipo: 'Saida', rotulo: 'Saída', ajuda: 'Perda, quebra ou consumo interno: tira do estoque.' },
  { tipo: 'Ajuste', rotulo: 'Ajuste', ajuda: 'Contagem física: informe quanto há de verdade.' },
]
const SUGESTOES: Record<TipoManual, string[]> = {
  Entrada: ['Compra do fornecedor', 'Reposição'],
  Saida: ['Quebra', 'Vencido', 'Consumo interno'],
  Ajuste: ['Contagem física', 'Correção de lançamento'],
}

// Movimentação manual de estoque (só Administrador). A API calcula o estoque novo e grava o histórico.
function ModalMovimentarEstoque({ bebidas, produtoInicial, aoConfirmar, aoFechar }: Props) {
  const [produtoId, setProdutoId] = useState(produtoInicial?.id ?? bebidas[0]?.id ?? 0)
  const [tipo, setTipo] = useState<TipoManual>('Entrada')
  const [quantidade, setQuantidade] = useState('')
  const [motivo, setMotivo] = useState('')
  const [erros, setErros] = useState<{ quantidade?: string; motivo?: string }>({})
  const [erroServidor, setErroServidor] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  const produto = bebidas.find((b) => b.id === produtoId)
  const atual = produto?.estoque ?? 0
  const q = /^\d+$/.test(quantidade.trim()) ? Number(quantidade) : NaN
  // Só uma prévia; o número que vale é o que a API devolver
  const previa = Number.isNaN(q) ? null : tipo === 'Entrada' ? atual + q : tipo === 'Saida' ? atual - q : q

  async function confirmar(e: FormEvent) {
    e.preventDefault()
    if (enviando) return
    const novos: typeof erros = {}
    if (Number.isNaN(q) || (tipo !== 'Ajuste' && q <= 0)) novos.quantidade = tipo === 'Ajuste' ? 'Informe a quantidade contada (0 ou mais).' : 'Informe uma quantidade maior que zero.'
    if (motivo.trim().length < 3) novos.motivo = 'Informe o motivo.'
    setErros(novos)
    if (Object.keys(novos).length > 0) return
    setEnviando(true)
    setErroServidor(null)
    try {
      await aoConfirmar({ produtoId, tipo, quantidade: q, motivo: motivo.trim() })
    } catch (erro) {
      setErroServidor(mensagemDeErro(erro))
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Movimentar estoque" subtitulo="Cada movimentação fica registrada no histórico" aoFechar={aoFechar}>
      <form onSubmit={confirmar} noValidate>
        <div className="campo">
          <label htmlFor="estProduto">Bebida</label>
          <select id="estProduto" value={produtoId} onChange={(e) => setProdutoId(Number(e.target.value))}>
            {bebidas.map((b) => <option key={b.id} value={b.id}>{b.nome} (estoque {b.estoque ?? 0}){b.ativo ? '' : ' · inativa'}</option>)}
          </select>
        </div>

        <div className="campo">
          <label>Tipo</label>
          <div className="chips" role="radiogroup" aria-label="Tipo de movimentação">
            {TIPOS.map((t) => (
              <button key={t.tipo} type="button" role="radio" aria-checked={tipo === t.tipo}
                className={`chip${tipo === t.tipo ? ' chip-ativa' : ''}`} onClick={() => { setTipo(t.tipo); setMotivo('') }}>{t.rotulo}</button>
            ))}
          </div>
          <div className="suave" style={{ fontSize: 13 }}>{TIPOS.find((t) => t.tipo === tipo)?.ajuda}</div>
        </div>

        <div className="campo">
          <label htmlFor="estQtd">{tipo === 'Ajuste' ? 'Quantidade contada' : 'Quantidade'} <span className="obrig">*</span></label>
          <input id="estQtd" type="number" step="1" min="0" autoFocus value={quantidade} onChange={(e) => setQuantidade(e.target.value)} />
          {erros.quantidade && <div className="erro-campo">{erros.quantidade}</div>}
          {previa !== null && (
            <div className={previa < 0 ? 'texto-vermelho' : 'suave'} style={{ fontSize: 13, marginTop: 4 }}>
              Estoque: {atual} → <strong>{previa}</strong>{previa < 0 && ' (não pode ficar negativo)'}
            </div>
          )}
        </div>

        <div className="campo">
          <label htmlFor="estMotivo">Motivo <span className="obrig">*</span></label>
          <div className="chips">
            {SUGESTOES[tipo].map((s) => (
              <button key={s} type="button" className={`chip${motivo === s ? ' chip-ativa' : ''}`} onClick={() => setMotivo(s)}>{s}</button>
            ))}
          </div>
          <input id="estMotivo" value={motivo} maxLength={200} placeholder="Descreva o motivo" onChange={(e) => setMotivo(e.target.value)} />
          {erros.motivo && <div className="erro-campo">{erros.motivo}</div>}
        </div>

        {erroServidor && <div className="alerta alerta-erro" role="alert">{erroServidor}</div>}

        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Voltar</button>
          <button type="submit" className="btn btn-primario" disabled={enviando}>{enviando ? 'Registrando…' : 'Registrar'}</button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalMovimentarEstoque
