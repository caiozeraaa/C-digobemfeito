import { useEffect } from 'react'
import ItensDaConta from '../atendimento/ItensDaConta'
import BotaoComprovante from '../comum/BotaoComprovante'
import { formatarData, formatarHora, formatarMoeda } from '../../utils/formatadores'
import { rotuloForma, type Venda } from '../../types/Venda'

interface Props {
  venda: Venda
  aoFechar: () => void
  aoEstornar: () => void
}

// painel lateral com o detalhe de uma venda: itens, linha do tempo, pagamento e estorno
function DrawerVenda({ venda: v, aoFechar, aoEstornar }: Props) {
  useEffect(() => {
    const aoTeclar = (e: KeyboardEvent) => { if (e.key === 'Escape') aoFechar() }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [aoFechar])

  return (
    <div className="overlay-drawer" onMouseDown={(e) => { if (e.target === e.currentTarget) aoFechar() }}>
      <aside className="drawer" role="dialog" aria-modal="true" aria-labelledby="drawer-titulo">
        <header className="drawer-topo">
          <div>
            <h3 id="drawer-titulo">{v.numeroFormatado}{v.ficha !== null && <span className="suave"> · Ficha {v.ficha}</span>}</h3>
            <div className="suave">{formatarData(v.dataOperacional)} · {v.operador ?? '—'} · {v.clienteNome ?? 'Balcão'}</div>
          </div>
          <button type="button" className="btn-icone" aria-label="Fechar" onClick={aoFechar}>✕</button>
        </header>

        <div className="drawer-corpo">
          <span className={`badge badge-${v.status.toLowerCase()}`}>{v.status}</span>

          <h4>Itens</h4>
          <ItensDaConta itens={v.itens} />
          <div className="linha-total total"><span>TOTAL</span><span>{formatarMoeda(v.total)}</span></div>

          <h4>Linha do tempo</h4>
          <ol className="linha-tempo">
            <li>Aberto ({formatarHora(v.abertaEm)})</li>
            {v.apresentadaEm && <li>Conta apresentada ({formatarHora(v.apresentadaEm)})</li>}
            {v.pagaEm && <li className="verde">Pago em {rotuloForma(v.formaPagamento)} ({formatarHora(v.pagaEm)})</li>}
            {v.canceladaEm && (
              <li className="vermelho">
                Cancelado ({formatarHora(v.canceladaEm)}){v.motivoCancelamento && ` — ${v.motivoCancelamento}`}
                {v.canceladaPor && ` · por ${v.canceladaPor}`}
                {v.cancelamentoAutorizadoPor && ` · autorizado por ${v.cancelamentoAutorizadoPor}`}
              </li>
            )}
            {v.estorno && (
              <li className="vermelho">
                Estornado ({formatarHora(v.estorno.criadoEm)}) — {v.estorno.motivo} · pedido por {v.estorno.solicitadoPor ?? '—'} · autorizado por {v.estorno.autorizadoPor ?? '—'}
                {v.estorno.devolveuEstoque ? ' · bebidas devolvidas ao estoque' : ''}
              </li>
            )}
          </ol>

          {v.formaPagamento && (
            <>
              <h4>Pagamento</h4>
              <div className="suave">
                {rotuloForma(v.formaPagamento)}
                {v.valorRecebido !== null && ` · recebido ${formatarMoeda(v.valorRecebido)}`}
                {v.troco ? ` · troco ${formatarMoeda(v.troco)}` : ''}
              </div>
            </>
          )}
        </div>

        <footer className="drawer-rodape">
          {/* comprovante em pdf: estornada, cancelada ou nao paga sai com um selo avisando */}
          <BotaoComprovante vendaId={v.id} bloco />
          {/* caixa e administrador podem pedir o estorno; a api exige a senha do administrador */}
          {v.status === 'Paga' && (
            <button type="button" className="btn btn-outlinePerigo btn-bloco" onClick={aoEstornar}>Estornar venda</button>
          )}
        </footer>
      </aside>
    </div>
  )
}

export default DrawerVenda
