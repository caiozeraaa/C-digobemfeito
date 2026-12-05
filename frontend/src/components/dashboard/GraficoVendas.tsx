import {
  Area,
  AreaChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis
} from 'recharts'
import type { VendasPorDia } from '../../types/Dashboard'
import { formatarMoeda, formatarDiaMes } from '../../utils/formatadores'

interface Props {
  dados: VendasPorDia[]
}

interface TooltipProps {
  active?: boolean
  label?: string | number
  payload?: Array<{ value?: number | string }>
}

function TooltipCustom({ active, label, payload }: TooltipProps) {
  if (!active || !payload || payload.length === 0) return null
  const valor = Number(payload[0]?.value ?? 0)
  return (
    <div className="dash-tooltip">
      <p className="dash-tooltip-titulo">{formatarDiaMes(String(label))}</p>
      <p className="dash-tooltip-valor">{formatarMoeda(valor)}</p>
    </div>
  )
}

function GraficoVendas({ dados }: Props) {
  return (
    <section className="dash-painel">
      <header className="dash-painel-cabecalho">
        <h3><span>📈</span> Faturamento por dia</h3>
      </header>

      {dados.length === 0 ? (
        <p className="dash-vazio">Sem vendas no período.</p>
      ) : (
        <div className="dash-grafico-altura">
          <ResponsiveContainer width="100%" height="100%">
            <AreaChart data={dados} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
              <defs>
                <linearGradient id="gradFaturamento" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor="#6366f1" stopOpacity={0.35} />
                  <stop offset="100%" stopColor="#6366f1" stopOpacity={0.02} />
                </linearGradient>
              </defs>
              <CartesianGrid strokeDasharray="3 3" stroke="var(--border)" vertical={false} />
              <XAxis
                dataKey="data"
                tickFormatter={formatarDiaMes}
                tick={{ fill: 'var(--text-muted)', fontSize: 12 }}
                axisLine={false}
                tickLine={false}
                minTickGap={24}
              />
              <YAxis
                tickFormatter={v => formatarMoeda(Number(v))}
                tick={{ fill: 'var(--text-muted)', fontSize: 12 }}
                axisLine={false}
                tickLine={false}
                width={88}
              />
              <Tooltip content={<TooltipCustom />} />
              <Area
                type="monotone"
                dataKey="total"
                stroke="#6366f1"
                strokeWidth={2.5}
                fill="url(#gradFaturamento)"
                dot={false}
                activeDot={{ r: 5, strokeWidth: 2, stroke: 'var(--bg-card)' }}
              />
            </AreaChart>
          </ResponsiveContainer>
        </div>
      )}
    </section>
  )
}

export default GraficoVendas