import { useCallback, useEffect, useState } from 'react'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import { Carregando, ErroEstado, Vazio } from '../components/comum/Estados'
import GraficoFaturamento from '../components/painel/GraficoFaturamento'
import GraficoFormas from '../components/painel/GraficoFormas'
import ListaBarras from '../components/painel/ListaBarras'
import PerdasDoDia from '../components/painel/PerdasDoDia'
import { painelService } from '../services/painelService'
import { useToast } from '../context/ToastContext'
import { usePainelTempoReal, type EstadoConexao } from '../hooks/usePainelTempoReal'
import { mensagemDeErro } from '../utils/erros'
import { formatarHora, formatarMoeda } from '../utils/formatadores'
import { Link } from 'react-router-dom'
import type { AvisoPainel, Painel, PeriodoPainel } from '../types/Painel'
import '../styles/painel.css'

const ROTULO_PERIODO: Record<PeriodoPainel, string> = { hoje: 'hoje', '7': 'últimos 7 dias', '30': 'últimos 30 dias' }
const ICONE_REFEICAO = ['🍽️', '🍱', '🥘']
const ROTULO_CONEXAO: Record<EstadoConexao, string> = { conectando: 'Conectando…', 'ao-vivo': 'Ao vivo', reconectando: 'Reconectando…' }

// Painel do Dono (só Administrador): indicadores da seção 4.6, todos calculados pela API
function PainelPage() {
  const [periodo, setPeriodo] = useState<PeriodoPainel>('hoje')
  const [painel, setPainel] = useState<Painel | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0)
  const [exportando, setExportando] = useState(false)
  const mostrarToast = useToast()

  // Tempo real: a API avisa pelo SignalR e o painel busca os números de novo (quem calcula continua sendo a API)
  const aoAvisar = useCallback((aviso: AvisoPainel) => {
    mostrarToast(aviso.mensagem, aviso.tipo === 'VendaPaga' ? 'sucesso' : 'alerta')
    setRecarregar((n) => n + 1)
  }, [mostrarToast])
  const conexao = usePainelTempoReal(aoAvisar)

  useEffect(() => {
    let ativo = true
    painelService.obter(periodo)
      .then((p) => { if (ativo) { setPainel(p); setErro(null) } })
      .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível calcular os indicadores.')) })
    return () => { ativo = false }
  }, [periodo, recarregar])

  async function exportarPerdas() {
    setExportando(true)
    try {
      await painelService.exportarPerdas(periodo)
    } catch (e) {
      mostrarToast(mensagemDeErro(e, 'Não foi possível exportar as perdas.'), 'erro')
    } finally {
      setExportando(false)
    }
  }

  const acoes = (
    <>
      <span className={`ao-vivo conexao-${conexao}`} role="status" title="Atualização automática pelo SignalR">
        <i className="ao-vivo-dot" aria-hidden="true" />{ROTULO_CONEXAO[conexao]}
      </span>
      <select className="select-filtro" aria-label="Período" value={periodo} onChange={(e) => { setPainel(null); setPeriodo(e.target.value as PeriodoPainel) }}>
        <option value="hoje">Hoje</option>
        <option value="7">7 dias</option>
        <option value="30">30 dias</option>
      </select>
      <button type="button" className="btn btn-contorno" onClick={() => setRecarregar((n) => n + 1)}>↻ Atualizar</button>
      <button type="button" className="btn btn-contorno" onClick={exportarPerdas} disabled={exportando}
        title={`Baixa as perdas de ${ROTULO_PERIODO[periodo]} em CSV (abre no Excel)`}>
        {exportando ? 'Exportando…' : '⬇ Exportar perdas'}
      </button>
    </>
  )
  const cabecalho = <CabecalhoPagina titulo="Painel do Dono" subtitulo={`Resumo de ${ROTULO_PERIODO[periodo]}`} acoes={acoes} />

  if (erro && !painel) return <div className="tela">{cabecalho}<ErroEstado texto={erro} aoTentarDeNovo={() => setRecarregar((n) => n + 1)} /></div>
  if (!painel) return <div className="tela">{cabecalho}<Carregando texto="Calculando indicadores…" /></div>

  const totalBebidas = painel.bebidasPorTipo.reduce((s, b) => s + b.quantidade, 0)

  return (
    <div className="tela">
      {cabecalho}

      <div className="painel-cards">
        <div className="cartao-stat destaque"><span className="stat-ic">💰</span><div><span className="stat-label">Faturamento</span><strong>{formatarMoeda(painel.faturamento)}</strong></div></div>
        <div className="cartao-stat"><span className="stat-ic">🧾</span><div><span className="stat-label">Vendas pagas</span><strong>{painel.quantidadeVendas}</strong></div></div>
        <div className="cartao-stat"><span className="stat-ic">🎟️</span><div><span className="stat-label">Ticket médio</span><strong>{formatarMoeda(painel.ticketMedio)}</strong></div></div>
        {painel.refeicoesPorTipo.map((r, i) => (
          <div key={r.nome} className="cartao-stat"><span className="stat-ic">{ICONE_REFEICAO[i % ICONE_REFEICAO.length]}</span><div><span className="stat-label">{r.nome}</span><strong>{r.quantidade}</strong></div></div>
        ))}
        <div className="cartao-stat"><span className="stat-ic">🥩</span><div><span className="stat-label">Proteínas extras</span><strong>{painel.proteinasExtras}</strong></div></div>
        <div className="cartao-stat"><span className="stat-ic">🥤</span><div><span className="stat-label">Bebidas vendidas</span><strong>{totalBebidas}</strong></div></div>
        <div className="cartao-stat"><span className="stat-ic">🔥</span><div><span className="stat-label">Em andamento agora</span><strong>{painel.atendimentosAbertos}</strong></div></div>
        {/* Caixa agora: o dono vê quanto deveria haver em dinheiro na gaveta (o operador não vê) */}
        <Link to="/caixa" className="cartao-stat cartao-stat-link" title="Abrir a tela do caixa">
          <span className="stat-ic">{painel.situacaoCaixa ? '🟢' : '🔒'}</span>
          {painel.situacaoCaixa ? (
            <div>
              <span className="stat-label">Caixa aberto às {formatarHora(painel.situacaoCaixa.abertoEm)}</span>
              <strong>{formatarMoeda(painel.situacaoCaixa.composicao.esperado)}</strong>
              <span className="suave" style={{ fontSize: 12.5 }}>esperado em dinheiro · sangrias {formatarMoeda(painel.situacaoCaixa.composicao.sangrias)}</span>
            </div>
          ) : (
            <div><span className="stat-label">Caixa</span><strong>Fechado</strong></div>
          )}
        </Link>
      </div>

      <div className="painel-grade">
        <div className="cartao-graf">
          <h3>Faturamento por dia</h3>
          <GraficoFaturamento dados={painel.faturamentoPorDia} />
        </div>
        <div className="cartao-graf">
          <h3>Formas de pagamento</h3>
          {painel.formasPagamento.length ? <GraficoFormas dados={painel.formasPagamento} /> : <Vazio texto="Sem pagamentos no período." />}
        </div>
      </div>

      <div className="painel-grade">
        <div className="cartao-graf">
          <h3>Bebidas por tipo</h3>
          {painel.bebidasPorTipo.length ? <ListaBarras dados={painel.bebidasPorTipo} /> : <Vazio texto="Nenhuma bebida vendida no período." />}
        </div>
        <div className="cartao-graf">
          <h3>Estoque baixo</h3>
          {painel.estoqueBaixo.length ? (
            <ul className="estoque-lista">
              {painel.estoqueBaixo.map((p) => (
                <li key={p.id} className="estoque-item"><span>{p.nome}</span><span>{p.estoque} un. (mín. {p.estoqueMinimo})</span></li>
              ))}
            </ul>
          ) : <Vazio texto="Estoque em dia ✅" />}
        </div>
      </div>

      <PerdasDoDia perdas={painel.perdasHoje} />
    </div>
  )
}

export default PainelPage
