import { Vazio } from '../comum/Estados'
import { formatarHora, formatarMoeda } from '../../utils/formatadores'
import type { ItemVenda } from '../../types/Venda'

interface Props {
  itens: ItemVenda[]
  aoRemover?: (item: ItemVenda) => void // sem esta função, a lista é só leitura (tela de Vendas)
  desabilitado?: boolean
}

// Lista os itens com cada proteína extra logo abaixo da sua refeição.
// Itens removidos continuam aparecendo, riscados, com o motivo e quem autorizou.
function ItensDaConta({ itens, aoRemover, desabilitado }: Props) {
  if (itens.length === 0) return <Vazio texto="Nenhum item lançado." />

  const filhosDe = (id: number) => itens.filter((i) => i.itemPaiId === id)
  const ordenados = itens.filter((i) => i.itemPaiId === null).flatMap((i) => [i, ...filhosDe(i.id)])

  return (
    <ul className="lista-itens">
      {ordenados.map((i) => (
        <li key={i.id} className={`${i.removido ? 'cancelado' : ''}${i.itemPaiId ? ' item-filho' : ''}`}>
          <div className="item-desc">
            <span className="item-qtd">{i.quantidade}×</span>
            <div>
              <div className="item-nome">
                {i.itemPaiId ? '↳ ' : ''}{i.nome}
                {i.categoria === 'Refeicao' && i.proteinas !== null && <span className="suave"> · {i.proteinas} proteína{i.proteinas === 1 ? '' : 's'}</span>}
              </div>
              {i.removido ? (
                <div className="item-motivo">
                  Removido{i.motivoRemocao ? ` — ${i.motivoRemocao}` : ''} · por {i.removidoPor ?? '—'}
                  {i.autorizadoPor && ` · autorizado por ${i.autorizadoPor}`}
                  {i.removidoEm && ` · ${formatarHora(i.removidoEm)}`}
                  {i.removidoAposReceber && <span className="item-perda">após Receber</span>}
                </div>
              ) : (
                <div className="suave item-unit">{formatarMoeda(i.precoUnitario)} cada</div>
              )}
            </div>
          </div>
          <div className="item-valor">{formatarMoeda(i.subtotal)}</div>
          {/* A proteína extra sai junto com a refeição: não tem botão próprio */}
          {aoRemover && !i.removido && i.itemPaiId === null && (
            <button type="button" className="btn-icone btn-remover" aria-label={`Remover ${i.nome}`} disabled={desabilitado} onClick={() => aoRemover(i)}>✕</button>
          )}
        </li>
      ))}
    </ul>
  )
}

export default ItensDaConta
