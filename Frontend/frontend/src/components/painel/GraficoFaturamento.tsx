import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { formatarDiaMes, formatarMoeda } from '../../utils/formatadores'
import type { ValorPorDia } from '../../types/Painel'

interface DicaProps {
  active?: boolean
  payload?: Array<{ payload?: ValorPorDia }>
}

function Dica({ active, payload }: DicaProps) {
  const dia = payload?.[0]?.payload
  if (!active || !dia) return null
  return (
    <div className="painel-tooltip">
      {formatarDiaMes(dia.data)} · {dia.quantidade} venda{dia.quantidade === 1 ? '' : 's'}
      <strong>{formatarMoeda(dia.valor)}</strong>
    </div>
  )
}

// Faturamento (vendas pagas) por dia
function GraficoFaturamento({ dados }: { dados: ValorPorDia[] }) {
  return (
    <ResponsiveContainer width="100%" height={240}>
      <BarChart data={dados} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
        <defs>
          <linearGradient id="brasa" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0%" stopColor="#F97316" />
            <stop offset="100%" stopColor="#C2410C" />
          </linearGradient>
        </defs>
        <CartesianGrid strokeDasharray="3 3" stroke="#F0EAE2" vertical={false} />
        <XAxis dataKey="data" tickFormatter={formatarDiaMes} tick={{ fontSize: 12, fill: '#78716C' }} axisLine={false} tickLine={false}
          interval={dados.length > 10 ? 4 : 0} />
        <YAxis tickFormatter={(v: number) => v >= 1000 ? `R$ ${(v / 1000).toLocaleString('pt-BR', { maximumFractionDigits: 1 })} mil` : `R$ ${v}`} tick={{ fontSize: 12, fill: '#78716C' }} axisLine={false} tickLine={false} width={72} />
        <Tooltip content={<Dica />} cursor={{ fill: 'rgba(249, 115, 22, .08)' }} />
        <Bar dataKey="valor" fill="url(#brasa)" radius={[6, 6, 0, 0]} maxBarSize={48} />
      </BarChart>
    </ResponsiveContainer>
  )
}

export default GraficoFaturamento
