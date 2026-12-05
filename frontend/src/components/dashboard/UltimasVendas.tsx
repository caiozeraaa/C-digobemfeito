import type { UltimaVenda } from '../../types/Dashboard'
import { formatarMoeda, formatarDataHora } from '../../utils/formatadores'

interface Props {
  dados: UltimaVenda[]
}

function UltimasVendas({ dados }: Props) {
  return (
    <section className="dash-painel">
      <header className="dash-painel-cabecalho">
        <h3><span>🧾</span> Últimas vendas</h3>
        {dados.length > 0 && (
          <span className="dash-selo">{dados.length} registros</span>
        )}
      </header>

      {dados.length === 0 ? (
        <p className="dash-vazio">Nenhuma venda registrada ainda.</p>
      ) : (
        <div className="dash-tabela-wrapper">
          <table className="dash-tabela">
            <thead>
              <tr>
                <th>Data</th>
                <th>Cliente</th>
                <th>Produto</th>
                <th className="col-num">Qtd.</th>
                <th className="col-num">Total</th>
              </tr>
            </thead>
            <tbody>
              {dados.map(v => (
                <tr key={v.id}>
                  <td className="col-data">{formatarDataHora(v.dataVenda)}</td>
                  <td className="col-forte">{v.cliente}</td>
                  <td>{v.produto}</td>
                  <td className="col-num">
                    <span className="dash-qtd">{v.quantidade}</span>
                  </td>
                  <td className="col-num col-forte">{formatarMoeda(v.valorTotal)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

export default UltimasVendas