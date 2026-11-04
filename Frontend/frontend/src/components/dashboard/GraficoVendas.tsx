import { ResponsiveContainer, LineChart, Line, XAxis,
         YAxis, Tooltip, CartesianGrid } from 'recharts'
import type { VendasPorDia } from '../../types/Dashboard'
import { formatarMoeda, formatarDiaMes } from '../../utils/formatadores'
import { painel, tooltipEstilo } from '../../utils/estilos'

interface Props { dados: VendasPorDia[] }

const textoEixo = { fill: 'var(--text-muted)', fontSize: 12 }

function GraficoVendas({ dados }: Props) {
  return (
    <div style={painel}>
      <h3>📈 Faturamento por dia</h3>
      <ResponsiveContainer width="100%" height={260}>
        <LineChart data={dados}>
          <CartesianGrid strokeDasharray="3 3" stroke="var(--border)" />
          <XAxis dataKey="data" tickFormatter={formatarDiaMes} tick={textoEixo} />
          <YAxis width={90} tick={textoEixo}
                 tickFormatter={v => formatarMoeda(Number(v))} />
          <Tooltip
            contentStyle={tooltipEstilo}
            labelFormatter={l => formatarDiaMes(String(l))}
            formatter={v => formatarMoeda(Number(v))} />
          <Line type="monotone" dataKey="total"
                stroke="var(--accent)" strokeWidth={3} />
        </LineChart>
      </ResponsiveContainer>
    </div>
  )
}
export default GraficoVendas
