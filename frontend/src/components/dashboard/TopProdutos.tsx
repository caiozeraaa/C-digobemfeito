import {
  Bar,
  BarChart,
  Cell,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from 'recharts'
import type { TopProduto } from '../../types/Dashboard'

interface Props {
  dados: TopProduto[]
}

const CORES = ['#6366f1', '#818cf8', '#a5b4fc', '#c7d2fe', '#e0e7ff']

interface TooltipProps {
  active?: boolean
  payload?: Array<{ payload?: TopProduto }>
}

function TooltipCustom({ active, payload }: TooltipProps) {
  if (!active || !payload || payload.length === 0) return null
  const item = payload[0]?.payload
  if (!item) return null
  return (
    <div className="dash-tooltip">
      <p className="dash-tooltip-titulo">{item.nome}</p>
      <p className="dash-tooltip-valor">
        {item.quantidadeVendida} un · R$ {item.faturamento.toFixed(2).replace('.', ',')}
      </p>
    </div>
  )
}

function TopProdutos({ dados }: Props) {
  return (
    <section className="dash-painel">
      <header className="dash-painel-cabecalho">
        <h3><span>🏆</span> Mais vendidos</h3>
      </header>

      {dados.length === 0 ? (
        <p className="dash-vazio">Sem vendas no período.</p>
      ) : (
        <div className="dash-grafico-altura">
          <ResponsiveContainer width="100%" height="100%">
            <BarChart data={dados} layout="vertical" margin={{ top: 0, right: 24, left: 0, bottom: 0 }}>
              <XAxis
                type="number"
                allowDecimals={false}
                tick={{ fill: 'var(--text-muted)', fontSize: 12 }}
                axisLine={false}
                tickLine={false}
              />
              <YAxis
                type="category"
                dataKey="nome"
                width={110}
                tick={{ fill: 'var(--text-muted)', fontSize: 12 }}
                axisLine={false}
                tickLine={false}
              />
              <Tooltip content={<TooltipCustom />} cursor={{ fill: 'var(--bg-input)' }} />
              <Bar dataKey="quantidadeVendida" radius={[0, 8, 8, 0]} barSize={22}>
                {dados.map((item, i) => (
                  <Cell key={item.produtoId} fill={CORES[i % CORES.length]} />
                ))}
              </Bar>
            </BarChart>
          </ResponsiveContainer>
        </div>
      )}
    </section>
  )
}

export default TopProdutos