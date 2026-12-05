import type { VendaDetalhada } from '../types/Venda'
import './VendaList.css'

interface Props {
  vendas: VendaDetalhada[]
  loading: boolean
  onEditar: (venda: VendaDetalhada) => void
  onExcluir: (id: number) => void
}

function VendaList({ vendas, loading, onEditar, onExcluir }: Props) {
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
        {[1, 2, 3].map(i => <div key={i} className="skeleton" />)}
      </div>
    )
  }

  if (vendas.length === 0) {
    return (
      <div className="lista-vazia">
        <div className="lista-vazia-icon">📭</div>
        <h3>Nenhuma venda registrada ainda</h3>
        <p>Use o formulário acima para registrar sua primeira venda. O histórico aparecerá aqui automaticamente.</p>
      </div>
    )
  }

  return (
    <section className="venda-list-section">
      <div className="lista-header">
        <h2>📜 Histórico de Vendas</h2>
        <span className="lista-count">
          {vendas.length} {vendas.length === 1 ? 'venda' : 'vendas'}
        </span>
      </div>

      <div className="vendas-grid">
        {vendas.map(venda => (
          <div key={venda.id} className="venda-card">
            {/* Cabeçalho do card */}
            <div className="venda-card-header">
              <span className="venda-id">#{venda.id.toString().padStart(4, '0')}</span>
              <div className="venda-data">
                <div>{formatarData(venda.dataVenda)}</div>
              </div>
            </div>

            {/* Informações do cliente */}
            <div className="venda-info-group">
              <div className="venda-label">Cliente</div>
              <div className="venda-cliente">👤 {venda.clienteNome}</div>
            </div>

            {/* Informações do produto */}
            <div className="venda-info-group">
              <div className="venda-label">Produto</div>
              <div className="venda-produto">📦 {venda.produtoNome}</div>
              <div className="venda-quantidade">
                📊 {venda.quantidade} {venda.quantidade === 1 ? 'unidade' : 'unidades'}
              </div>
            </div>

            {/* Valor total em destaque */}
            <div className="venda-valor-container">
              <div className="venda-valor-label">Valor Total</div>
              <div className="venda-valor">R$ {venda.valorTotal.toFixed(2)}</div>
            </div>

            {/* Botões de ação */}
            <div className="venda-actions">
              <button
                className="btn-action btn-editar"
                onClick={() => onEditar(venda)}
              >
                ✏️ Editar
              </button>
              <button
                className="btn-action btn-excluir"
                onClick={() => onExcluir(venda.id)}
              >
                🗑️ Excluir
              </button>
            </div>
          </div>
        ))}
      </div>
    </section>
  )
}

export default VendaList