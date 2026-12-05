import { useState } from 'react'
import { produtoService } from '../services/produtoService'
import type { Produto } from '../types/Produto'
import ModalFoto from './Produtos/ModalFoto'
import './ProdutoList.css'

interface Props {
  produtos: Produto[]
  loading: boolean
  onAtualizarLista: () => void
}

function ProdutoList({ produtos, loading, onAtualizarLista }: Props) {
  const [produtoModal, setProdutoModal] = useState<Produto | null>(null)

  const handleExcluir = async (id: number) => {
    if (!confirm('Deseja realmente excluir este produto?')) return
    try {
      await produtoService.excluir(id)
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
              <div
                className="produto-foto-wrapper"
                onClick={() => produto.fotoBase64 && setProdutoModal(produto)}
                style={{ cursor: produto.fotoBase64 ? 'pointer' : 'default' }}
              >
                {produto.fotoBase64 ? (
                  <>
                    <img
                      src={produto.fotoBase64}
                      alt={produto.nome}
                      className="produto-foto"
                    />
                    <span className="produto-foto-zoom">🔍</span>
                  </>
                ) : (
                  <div className="produto-foto-placeholder">
                    <span className="produto-foto-placeholder-icon">📷</span>
                    <span className="produto-foto-placeholder-texto">sem foto</span>
                  </div>
                )}
              </div>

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
                    className="btn btn-secundario btn-icon btn-sm"
                    title="Gerenciar foto"
                    onClick={() => setProdutoModal(produto)}
                  >
                    📷
                  </button>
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

      {produtoModal && (
        <ModalFoto
          produto={produtoModal}
          onClose={() => setProdutoModal(null)}
          onAtualizar={onAtualizarLista}
        />
      )}
    </section>
  )
}

export default ProdutoList