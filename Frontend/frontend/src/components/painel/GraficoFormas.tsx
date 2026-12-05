import { Cell, Pie, PieChart, Tooltip } from 'recharts'
import { formatarMoeda } from '../../utils/formatadores'
import { rotuloForma } from '../../types/Venda'
import type { ValorPorForma } from '../../types/Painel'

const CORES = ['#F97316', '#B45309', '#15803D', '#57534E', '#1D4ED8'] // as mesmas do protótipo

// Rosca com o valor recebido por forma de pagamento
function GraficoFormas({ dados }: { dados: ValorPorForma[] }) {
  const linhas = dados.map((d) => ({ ...d, rotulo: rotuloForma(d.forma) }))
  return (
    <div className="donut-linha">
      <PieChart width={170} height={170}>
        <Pie data={linhas} dataKey="valor" nameKey="rotulo" innerRadius={48} outerRadius={78} paddingAngle={2} stroke="none">
          {linhas.map((d, i) => <Cell key={d.forma} fill={CORES[i % CORES.length]} />)}
        </Pie>
        <Tooltip formatter={(v) => formatarMoeda(Number(v))} />
      </PieChart>
      <ul className="donut-legenda">
        {linhas.map((d, i) => (
          <li key={d.forma}>
            <span className="dot" style={{ background: CORES[i % CORES.length] }} />
            {d.rotulo} <strong>{formatarMoeda(d.valor)}</strong> <span className="suave">({d.quantidade})</span>
          </li>
        ))}
      </ul>
    </div>
  )
}

export default GraficoFormas
