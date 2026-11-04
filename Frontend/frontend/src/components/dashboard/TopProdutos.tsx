import { ResponsiveContainer, BarChart, Bar, XAxis, YAxis, Tooltip } from 'recharts'
import type { TopProduto } from '../../types/Dashboard'
import { painel, tooltipEstilo } from '../../utils/estilos'

const textoEixo = { fill: 'var(--text-muted)', fontSize: 12 }

function TopProdutos({ dados }: { dados: TopProduto[] }) {
  return (
    <div style={painel}>
      <h3>🏆 Mais vendidos</h3>
      {dados.length === 0 ? <p>Sem vendas no período.</p> : (
        <ResponsiveContainer width="100%" height={260}>
          <BarChart data={dados} layout="vertical">
            <XAxis type="number" allowDecimals={false} tick={textoEixo} />
            <YAxis type="category" dataKey="nome" width={110} tick={textoEixo} />
            <Tooltip contentStyle={tooltipEstilo} cursor={{ fill: 'var(--bg-input)' }} />
            <Bar dataKey="quantidadeVendida" name="Qtd." fill="var(--accent)" />
          </BarChart>
        </ResponsiveContainer>
      )}
    </div>
  )
}
export default TopProdutos
