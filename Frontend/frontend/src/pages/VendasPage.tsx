import { useCallback, useEffect, useMemo, useState } from 'react'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import MenuExportar, { type OpcaoExportar } from '../components/comum/MenuExportar'
import { useAuth } from '../context/AuthContext'
import { Carregando, ErroEstado, Vazio } from '../components/comum/Estados'
import DrawerVenda from '../components/vendas/DrawerVenda'
import ModalMotivo from '../components/atendimento/ModalMotivo'
import { vendaService } from '../services/vendaService'
import { useToast } from '../context/ToastContext'
import { mensagemDeErro } from '../utils/erros'
import { formatarData, formatarHora, formatarMoeda, hojeIso } from '../utils/formatadores'
import { FORMAS_PAGAMENTO, rotuloForma, type FiltroVendas, type FormaPagamento, type StatusVenda, type Venda } from '../types/Venda'
import '../styles/atendimento.css'

type Periodo = 'hoje' | '7' | '30' | 'personalizado'
const STATUS: StatusVenda[] = ['Aberta', 'Apresentada', 'Paga', 'Cancelada', 'Estornada']

// historico de vendas (caixa e administrador)
function VendasPage() {
  const mostrarToast = useToast()
  const [periodo, setPeriodo] = useState<Periodo>('hoje')
  const [de, setDe] = useState(hojeIso())
  const [ate, setAte] = useState(hojeIso())
  const [status, setStatus] = useState<StatusVenda | ''>('')
  const [forma, setForma] = useState<FormaPagamento | ''>('')
  const [busca, setBusca] = useState('')
  const [vendas, setVendas] = useState<Venda[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0)
  const [selecionada, setSelecionada] = useState<Venda | null>(null)
  const [estornando, setEstornando] = useState(false)
  const [devolverEstoque, setDevolverEstoque] = useState(false)

  // filtros → periodo em datas no formato da api (o mesmo filtro serve para a lista e para o csv)
  const filtro = useMemo<FiltroVendas>(() => ({
    de: periodo === 'hoje' ? hojeIso() : periodo === '7' ? hojeIso(-6) : periodo === '30' ? hojeIso(-29) : de,
    ate: periodo === 'personalizado' ? ate : hojeIso(),
    status: status || undefined,
    forma: forma || undefined,
    busca: busca.trim() || undefined,
  }), [periodo, de, ate, status, forma, busca])

  useEffect(() => {
    let ativo = true
    const espera = setTimeout(() => { // espera parar de digitar na busca
      vendaService.listar(filtro)
        .then((lista) => { if (ativo) { setVendas(lista); setErro(null) } })
        .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível carregar as vendas.')) })
    }, 300)
    return () => { ativo = false; clearTimeout(espera) }
  }, [filtro, recarregar])

  // formatos de exportacao com os mesmos filtros da tela. o resumo em pdf e so do administrador.
  const { isAdmin } = useAuth()
  const opcoesExportar: OpcaoExportar[] = [
    { rotulo: 'Excel (.xlsx)', baixar: () => vendaService.exportar(filtro, 'xlsx') },
    { rotulo: 'CSV', baixar: () => vendaService.exportar(filtro, 'csv') },
    ...(isAdmin ? [{ rotulo: 'PDF (resumo do período)', baixar: () => vendaService.resumoPdf(filtro) }] : []),
  ]

  async function abrirDetalhe(id: number) {
    try {
      setSelecionada(await vendaService.detalhe(id))
    } catch (e) {
      mostrarToast(mensagemDeErro(e), 'erro')
    }
  }

  const fecharDrawer = useCallback(() => setSelecionada(null), [])

  let conteudo
  if (erro) conteudo = <ErroEstado texto={erro} aoTentarDeNovo={() => { setErro(null); setVendas(null); setRecarregar((n) => n + 1) }} />
  else if (!vendas) conteudo = <Carregando texto="Carregando vendas…" />
  else if (vendas.length === 0) conteudo = <Vazio texto="Nenhuma venda no período." />
  else conteudo = (
    <div className="rolagem" style={{ maxHeight: 'calc(100vh - 250px)' }}>
      <table>
        <thead>
          <tr><th>Nº</th><th>Ficha</th><th>Data e hora</th><th>Cliente</th><th>Operador</th><th>Pagamento</th><th className="num">Total</th><th>Status</th></tr>
        </thead>
        <tbody>
          {vendas.map((v) => (
            <tr key={v.id} className="sel" tabIndex={0} onClick={() => abrirDetalhe(v.id)}
              onKeyDown={(e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); abrirDetalhe(v.id) } }}>
              <td><strong>{v.numeroFormatado}</strong></td>
              <td>{v.ficha ?? '—'}</td>
              <td>{formatarData(v.dataOperacional)} {formatarHora(v.abertaEm)}</td>
              <td>{v.clienteNome ?? 'Balcão'}</td>
              <td>{v.operador ?? '—'}</td>
              <td>{rotuloForma(v.formaPagamento)}</td>
              <td className="num">{formatarMoeda(v.total)}</td>
              <td><span className={`badge badge-${v.status.toLowerCase()}`}>{v.status}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )

  const temBebidas = selecionada?.itens.some((i) => i.categoria === 'Bebida' && !i.removido) ?? false

  return (
    <div className="tela">
      <CabecalhoPagina titulo="Vendas" subtitulo="Histórico de atendimentos"
        acoes={
          <MenuExportar opcoes={opcoesExportar} desabilitado={vendas?.length === 0} />
        } />

      <div className="filtros cartao">
        <select aria-label="Período" value={periodo} onChange={(e) => setPeriodo(e.target.value as Periodo)}>
          <option value="hoje">Hoje</option>
          <option value="7">Últimos 7 dias</option>
          <option value="30">Últimos 30 dias</option>
          <option value="personalizado">Personalizado</option>
        </select>
        {periodo === 'personalizado' && (
          <>
            <input type="date" aria-label="De" value={de} max={ate} onChange={(e) => setDe(e.target.value)} />
            <input type="date" aria-label="Até" value={ate} min={de} onChange={(e) => setAte(e.target.value)} />
          </>
        )}
        <select aria-label="Status" value={status} onChange={(e) => setStatus(e.target.value as StatusVenda | '')}>
          <option value="">Todos os status</option>
          {STATUS.map((s) => <option key={s} value={s}>{s}</option>)}
        </select>
        <select aria-label="Forma de pagamento" value={forma} onChange={(e) => setForma(e.target.value as FormaPagamento | '')}>
          <option value="">Todas as formas</option>
          {FORMAS_PAGAMENTO.map((f) => <option key={f.forma} value={f.forma}>{f.rotulo}</option>)}
        </select>
        <input className="input-busca" type="search" aria-label="Buscar vendas" placeholder="Nº, ficha ou cliente…"
          value={busca} onChange={(e) => setBusca(e.target.value)} />
      </div>

      <div className="cartao tabela-cartao">{conteudo}</div>

      {selecionada && (
        <DrawerVenda venda={selecionada} aoFechar={fecharDrawer} aoEstornar={() => { setDevolverEstoque(false); setEstornando(true) }} />
      )}

      {estornando && selecionada && (
        <ModalMotivo
          titulo="Estornar venda"
          exigeAutorizacao
          sugestoes={['Pagamento em duplicidade', 'Erro de cobrança', 'Insatisfação do cliente']}
          resumo={<>A venda <strong>{selecionada.numeroFormatado}</strong> ({formatarMoeda(selecionada.total)} em {rotuloForma(selecionada.formaPagamento)}) será estornada por inteiro. O estorno não pode ser desfeito.</>}
          extra={temBebidas && (
            <label className="checkbox-linha">
              <input type="checkbox" checked={devolverEstoque} onChange={(e) => setDevolverEstoque(e.target.checked)} />
              Devolver as bebidas ao estoque (só se voltaram fechadas)
            </label>
          )}
          textoConfirmar="Estornar"
          aoFechar={() => setEstornando(false)}
          aoConfirmar={async (autorizacao) => {
            const v = await vendaService.estornar(selecionada.id, { ...autorizacao, devolverEstoque })
            setEstornando(false)
            setSelecionada(v)
            setRecarregar((n) => n + 1)
            mostrarToast(`${v.numeroFormatado} estornada.`, 'info')
          }}
        />
      )}
    </div>
  )
}

export default VendasPage
