import type { CSSProperties } from 'react'
import type { UltimaVenda } from '../../types/Dashboard'
import { formatarMoeda, formatarDataHora } from '../../utils/formatadores'
import { painel } from '../../utils/estilos'

const cabecalho: CSSProperties = {
  textAlign: 'left', padding: '6px 8px', fontSize: 13,
  color: 'var(--text-muted)', borderBottom: '1px solid var(--border)'
}
const celula: CSSProperties = {
  padding: '8px', borderBottom: '1px solid var(--border)'
}

function UltimasVendas({ dados }: { dados: UltimaVenda[] }) {
  return (
    <div style={painel}>
      <h3>🧾 Últimas vendas</h3>
      {dados.length === 0 ? <p>Nenhuma venda registrada ainda.</p> : (
        <table style={{ width: '100%', borderCollapse: 'collapse' }}>
          <thead>
            <tr>
              <th style={cabecalho}>Data</th>
              <th style={cabecalho}>Cliente</th>
              <th style={cabecalho}>Produto</th>
              <th style={cabecalho}>Qtd.</th>
              <th style={cabecalho}>Total</th>
            </tr>
          </thead>
          <tbody>
            {dados.map(v => (
              <tr key={v.id}>
                <td style={celula}>{formatarDataHora(v.dataVenda)}</td>
                <td style={celula}>{v.cliente}</td>
                <td style={celula}>{v.produto}</td>
                <td style={celula}>{v.quantidade}</td>
                <td style={celula}>{formatarMoeda(v.valorTotal)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  )
}
export default UltimasVendas
