import { useEffect, useState } from 'react'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import { Carregando, ErroEstado, Vazio } from '../components/comum/Estados'
import ModalMovimentarEstoque from '../components/estoque/ModalMovimentarEstoque'
import { produtoService } from '../services/produtoService'
import { estoqueService } from '../services/estoqueService'
import { useToast } from '../context/ToastContext'
import { mensagemDeErro } from '../utils/erros'
import { formatarDataHora, hojeIso } from '../utils/formatadores'
import { ROTULO_MOVIMENTACAO, type MovimentacaoEstoque } from '../types/Estoque'
import type { Produto } from '../types/Produto'
import '../styles/caixa.css'

function situacao(b: Produto) {
  const estoque = b.estoque ?? 0
  if (estoque <= 0) return <span className="badge badge-cancelada">Sem estoque</span>
  if (estoque <= (b.estoqueMinimo ?? 0)) return <span className="badge badge-apresentada">⚠ Baixo</span>
  return <span className="badge badge-paga">Ok</span>
}

// Estoque das bebidas (só Administrador): posição atual, movimentações manuais e histórico
function EstoquePage() {
  const mostrarToast = useToast()
  const [bebidas, setBebidas] = useState<Produto[] | null>(null)
  const [historico, setHistorico] = useState<MovimentacaoEstoque[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0)
  const [filtroProduto, setFiltroProduto] = useState('')
  const [de, setDe] = useState(hojeIso(-29))
  const [ate, setAte] = useState(hojeIso())
  const [modal, setModal] = useState<{ produto: Produto | null } | null>(null)

  useEffect(() => {
    let ativo = true
    produtoService.listar({ categoria: 'Bebida' })
      .then((lista) => { if (ativo) setBebidas(lista) })
      .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível carregar as bebidas.')) })
    return () => { ativo = false }
  }, [recarregar])

  useEffect(() => {
    let ativo = true
    estoqueService.historico({ produtoId: filtroProduto ? Number(filtroProduto) : undefined, de, ate })
      .then((lista) => { if (ativo) { setHistorico(lista); setErro(null) } })
      .catch((e) => { if (ativo) { setHistorico([]); setErro(mensagemDeErro(e, 'Não foi possível carregar o histórico.')) } })
    return () => { ativo = false }
  }, [filtroProduto, de, ate, recarregar])

  const acoes = (
    <button type="button" className="btn btn-primario" disabled={!bebidas?.length} onClick={() => setModal({ produto: null })}>＋ Movimentar estoque</button>
  )
  const cabecalho = <CabecalhoPagina titulo="Estoque" subtitulo="Bebidas: entradas, saídas, ajustes e histórico" acoes={acoes} />
  if (erro && !bebidas) return <div className="tela">{cabecalho}<ErroEstado texto={erro} aoTentarDeNovo={() => { setErro(null); setRecarregar((n) => n + 1) }} /></div>
  if (!bebidas) return <div className="tela">{cabecalho}<Carregando texto="Carregando estoque…" /></div>

  let tabelaHistorico
  if (!historico) tabelaHistorico = <Carregando texto="Carregando histórico…" />
  else if (erro) tabelaHistorico = <ErroEstado texto={erro} aoTentarDeNovo={() => setRecarregar((n) => n + 1)} />
  else if (historico.length === 0) tabelaHistorico = <Vazio texto="Nenhuma movimentação no período." />
  else tabelaHistorico = (
    <div className="rolagem" style={{ maxHeight: 460, overflow: 'auto' }}>
      <table>
        <thead>
          <tr><th>Data e hora</th><th>Bebida</th><th>Tipo</th><th className="num">Qtd.</th><th className="num">Ficou</th><th>Motivo / venda</th><th>Por</th></tr>
        </thead>
        <tbody>
          {historico.map((m) => (
            <tr key={m.id}>
              <td>{formatarDataHora(m.criadoEm)}</td>
              <td>{m.produto}</td>
              <td>{ROTULO_MOVIMENTACAO[m.tipo] ?? m.tipo}</td>
              <td className={`num ${m.quantidade < 0 ? 'valor-neg' : 'valor-pos'}`}>{m.quantidade > 0 ? `+${m.quantidade}` : m.quantidade}</td>
              <td className="num">{m.estoqueDepois}</td>
              <td>{m.venda ? `Venda ${m.venda}` : ''}{m.venda && m.motivo ? ' · ' : ''}{m.motivo}</td>
              <td>{m.usuario ?? '—'}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )

  return (
    <div className="tela">
      {cabecalho}

      <div className="cartao tabela-cartao" style={{ marginBottom: 14 }}>
        {bebidas.length === 0 ? <Vazio texto="Nenhuma bebida cadastrada. Cadastre em Produtos." /> : (
          <table>
            <thead><tr><th>Bebida</th><th className="num">Estoque</th><th className="num">Mínimo</th><th>Situação</th><th></th></tr></thead>
            <tbody>
              {bebidas.map((b) => (
                <tr key={b.id}>
                  <td>{b.nome}{!b.ativo && <span className="badge badge-inativo" style={{ marginLeft: 8 }}>Inativa</span>}</td>
                  <td className="num"><strong>{b.estoque ?? 0}</strong></td>
                  <td className="num">{b.estoqueMinimo ?? 0}</td>
                  <td>{situacao(b)}</td>
                  <td className="num"><button type="button" className="btn-link" onClick={() => setModal({ produto: b })}>Movimentar</button></td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      <h2 className="secao-titulo">Histórico de movimentações</h2>
      <div className="filtros cartao">
        <select aria-label="Bebida" value={filtroProduto} onChange={(e) => setFiltroProduto(e.target.value)}>
          <option value="">Todas as bebidas</option>
          {bebidas.map((b) => <option key={b.id} value={b.id}>{b.nome}</option>)}
        </select>
        <label className="suave" htmlFor="estDe">De</label>
        <input id="estDe" type="date" value={de} max={ate} onChange={(e) => e.target.value && setDe(e.target.value)} />
        <label className="suave" htmlFor="estAte">até</label>
        <input id="estAte" type="date" value={ate} min={de} onChange={(e) => e.target.value && setAte(e.target.value)} />
      </div>
      <div className="cartao tabela-cartao">{tabelaHistorico}</div>

      {modal && (
        <ModalMovimentarEstoque
          bebidas={bebidas}
          produtoInicial={modal.produto}
          aoFechar={() => setModal(null)}
          aoConfirmar={async (dados) => {
            const m = await estoqueService.movimentar(dados)
            setModal(null)
            mostrarToast(`${m.produto}: estoque agora é ${m.estoqueDepois}.`)
            setRecarregar((n) => n + 1)
          }}
        />
      )}
    </div>
  )
}

export default EstoquePage
