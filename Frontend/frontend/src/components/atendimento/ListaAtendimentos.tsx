import { Vazio } from '../comum/Estados'
import { formatarMoeda } from '../../utils/formatadores'
import type { Venda } from '../../types/Venda'

interface Props {
  abertas: Venda[]
  selecionadaId: number | null
  busca: string
  aoBuscar: (texto: string) => void
  aoSelecionar: (id: number) => void
  aoNovo: () => void
  ocupado: boolean
}

// Coluna da esquerda: atendimentos em andamento (Aberta e Apresentada)
function ListaAtendimentos({ abertas, selecionadaId, busca, aoBuscar, aoSelecionar, aoNovo, ocupado }: Props) {
  // Busca pelo número (#012 ou 12) ou pela ficha, entre os atendimentos abertos
  const termo = busca.trim().replace('#', '')
  const lista = termo === ''
    ? abertas
    : abertas.filter((v) => String(v.numero) === String(Number(termo)) || String(v.ficha ?? '') === termo || v.numeroFormatado.includes(termo))

  return (
    <aside className="atend-lateral">
      <button type="button" className="btn btn-primario btn-bloco" disabled={ocupado} onClick={aoNovo}>＋ Novo atendimento</button>
      <input className="input-busca busca-atendimento" type="search" inputMode="numeric" aria-label="Buscar por número ou ficha"
        placeholder="Buscar nº ou ficha…" value={busca} onChange={(e) => aoBuscar(e.target.value)} />
      <div className="lista-comandas">
        {lista.length === 0 && <Vazio texto={busca ? 'Nenhum atendimento com esse número ou ficha.' : 'Nenhum atendimento aberto.'} />}
        {lista.map((v) => (
          <button key={v.id} type="button" onClick={() => aoSelecionar(v.id)}
            className={`cartao-comanda${v.id === selecionadaId ? ' ativa' : ''}${v.status === 'Apresentada' ? ' apresentada' : ''}`}>
            <div className="cartao-comanda-topo">
              <span className="ficha">{v.numeroFormatado}</span>
              <span className={`badge badge-${v.status.toLowerCase()}`}>{v.status}</span>
            </div>
            {v.ficha !== null && <div className="cartao-comanda-sub">Ficha {v.ficha}</div>}
            <div className="cartao-comanda-cli">{v.clienteNome ?? 'Balcão'}</div>
            <div className="cartao-comanda-total">
              {formatarMoeda(v.total)} <span className="suave" style={{ fontSize: 12 }}>· {v.quantidadeItens} {v.quantidadeItens === 1 ? 'item' : 'itens'}</span>
            </div>
          </button>
        ))}
      </div>
    </aside>
  )
}

export default ListaAtendimentos
