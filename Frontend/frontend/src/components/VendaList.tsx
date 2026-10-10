import type { VendaDetalhada } from '../types/Venda'
import './VendaList.css'

interface Props {
  vendas: VendaDetalhada[]
  loading: boolean
}

function VendaList({ vendas, loading }: Props) {
  const formatarData = (dataString: string) => {
    const data = new Date(dataString)
    return data.toLocaleDateString('pt-BR', { 
      day: '2-digit', 
      month: 'short', 
      year: 'numeric' 
    }) + ' às ' + data.toLocaleTimeString('pt-BR', { 
      hour: '2-digit', 
      minute: '2-digit' 
    })
  }

  if (loading) {
    return (
      <div className="lista-loading">
        {[1, 2, 3, 4].map(i => <div key={i} className="skeleton" />)}
      </div>
    )
  }

  if (vendas.length === 0) {
    return (
      <div className="lista-vazia">
        <div className="lista-vazia-icon">🛒</div>
        <h3>Nenhuma venda registrada ainda</h3>
        <p>Use o formulário acima para registrar sua primeira venda. O histórico aparecerá aqui automaticamente.</p>
      </div>
    )
  }

  return (
    <section className="venda-list-section">
      <div className="lista-header">
        <h2> Histórico de Vendas</h2>
        <span className="lista-count">
          {vendas.length} {vendas.length === 1 ? 'venda' : 'vendas'}
        </span>
      </div>

      <div className="tabela-container">
        <table className="tabela-vendas">
          <thead>
            <tr>
              <th className="col-id">ID</th>
              <th className="col-cliente">Cliente</th>
              <th className="col-produto">Produto</th>
              <th className="col-qtd">Qtd</th>
              <th>Valor Total</th>
              <th>Data</th>
            </tr>
          </thead>
          <tbody>
            {vendas.map(venda => (
              <tr key={venda.id}>
                <td className="col-id">#{venda.id.toString().padStart(4, '0')}</td>
                <td className="col-cliente">{venda.clienteNome}</td>
                <td className="col-produto">{venda.produtoNome}</td>
                <td className="col-qtd">
                  <span className="badge-qtd">{venda.quantidade}</span>
                </td>
                <td className="col-valor">R$ {venda.valorTotal.toFixed(2)}</td>
                <td className="col-data">{formatarData(venda.dataVenda)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}

export default VendaList