import { useEffect, useState } from 'react'
import { formatarMoeda } from '../utils/formatadores'
import { dashboardService } from '../services/dashboardService'
import type {
  DashboardResumo,
  VendasPorDia,
  TopProduto,
  UltimaVenda,
  ProdutoEstoqueBaixo
} from '../types/Dashboard'
import CardResumo from '../components/dashboard/CardResumo'
import GraficoVendas from '../components/dashboard/GraficoVendas'
import TopProdutos from '../components/dashboard/TopProdutos'
import UltimasVendas from '../components/dashboard/UltimasVendas'
import EstoqueBaixo from '../components/dashboard/EstoqueBaixo'
import '../components/dashboard/dashboard.css'

function DashboardPage() {
  const [dias, setDias] = useState(30)
  const [resumo, setResumo] = useState<DashboardResumo | null>(null)
  const [vendasDia, setVendasDia] = useState<VendasPorDia[]>([])
  const [top, setTop] = useState<TopProduto[]>([])
  const [ultimas, setUltimas] = useState<UltimaVenda[]>([])
  const [estoque, setEstoque] = useState<ProdutoEstoqueBaixo[]>([])
  const [loading, setLoading] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    const carregar = async () => {
      try {
        setLoading(true)
        setErro(null)
        const [r, v, t, u, e] = await Promise.all([
          dashboardService.resumo(dias),
          dashboardService.vendasPorDia(dias),
          dashboardService.topProdutos(dias, 5),
          dashboardService.ultimasVendas(5),
          dashboardService.estoqueBaixo(5)
        ])
        setResumo(r); setVendasDia(v); setTop(t)
        setUltimas(u); setEstoque(e)
      } catch {
        setErro('Erro ao carregar o dashboard.')
      } finally {
        setLoading(false)
      }
    }
    carregar()
  }, [dias])

  return (
    <div className={`dash-page ${loading ? 'carregando' : ''}`}>
      <header className="dash-cabecalho">
        <div className="dash-cabecalho-titulo">
          <span className="dash-cabecalho-icone">📊</span>
          <div>
            <h1>Dashboard</h1>
            <p>Visão geral das vendas e do estoque</p>
          </div>
        </div>

        <select
          className="dash-seletor"
          value={dias}
          onChange={e => setDias(Number(e.target.value))}
        >
          <option value={7}>Últimos 7 dias</option>
          <option value={15}>Últimos 15 dias</option>
          <option value={30}>Últimos 30 dias</option>
        </select>
      </header>

      {erro && <div className="mensagem mensagem-erro">⚠️ {erro}</div>}

      {loading && !resumo ? (
        <div className="dash-grid-cards">
          {[1, 2, 3, 4].map(i => (
            <div key={i} className="dash-skeleton dash-skeleton-card" />
          ))}
        </div>
      ) : resumo && (
        <div className="dash-grid-cards">
          <CardResumo icone="💰" titulo="Faturamento" destaque
            valor={formatarMoeda(resumo.faturamento)} />
          <CardResumo icone="🛒" titulo="Vendas"
            valor={String(resumo.totalVendas)} />
          <CardResumo icone="🎯" titulo="Ticket médio"
            valor={formatarMoeda(resumo.ticketMedio)} />
          <CardResumo icone="👤" titulo="Clientes ativos"
            valor={String(resumo.totalClientes)} />
        </div>
      )}

      <div className="dash-grid-2-1">
        <GraficoVendas dados={vendasDia} />
        <TopProdutos dados={top} />
      </div>

      <div className="dash-grid-2-1">
        <UltimasVendas dados={ultimas} />
        <EstoqueBaixo dados={estoque} />
      </div>
    </div>
  )
}

export default DashboardPage