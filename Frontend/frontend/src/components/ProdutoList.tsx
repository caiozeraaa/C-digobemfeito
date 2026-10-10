import { produtoService } from '../services/produtoService'
import type { Produto } from '../types/Produto'
import './ProdutoList.css'

interface Props {
  produtos: Produto[]
  loading: boolean
  onAtualizarLista: () => void
}

function ProdutoList({ produtos, loading, onAtualizarLista }: Props) {
  const handleExcluir = async (id: number) => {
    if (!confirm('Deseja realmente excluir este produto?')) return
    
    try {
      await produtoService.excluir(id) // ✅ CORRIGIDO: usa o service
      onAtualizarLista()
    } catch {
      alert('Erro ao excluir produto.')
    }
  }

  return (
    <section>
      <div className="lista-header">
        <h2>
          📋 Produtos Cadastrados
          <span className="lista-count">{produtos.length}</span>
        </h2>
      </div>

      {loading ? (
        <div className="lista-produtos lista-loading">
          {[1, 2, 3].map((i) => (
            <div key={i} className="skeleton skeleton-card" />
          ))}
        </div>
      ) : produtos.length === 0 ? (
        <div className="lista-vazia">
          <div className="lista-vazia-icon">📭</div>
          <h3>Nenhum produto cadastrado</h3>
          <p>Preencha o formulário acima para adicionar seu primeiro produto.</p>
        </div>
      ) : (
        <ul className="lista-produtos">
          {produtos.map((produto) => (
            <li key={produto.id} className="produto-item">
              <div className="produto-nome">{produto.nome}</div>
              
              <div className="produto-footer">
                <div className="produto-info">
                  <div className="produto-preco">
                    R$ {Number(produto.preco).toFixed(2)}
                  </div>
                  <div className="produto-estoque">
                    {produto.estoque} {produto.estoque === 1 ? 'unidade' : 'unidades'}
                  </div>
                </div>
                
                <div className="produto-actions">
                  <button
                    className="btn btn-perigo btn-icon btn-sm"
                    title="Excluir produto"
                    onClick={() => handleExcluir(produto.id)}
                  >
                    🗑️
                  </button>
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

export default ProdutoList