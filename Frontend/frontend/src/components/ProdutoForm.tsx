import { useState } from 'react'
import { produtoService } from '../services/produtoService'
import './ProdutoForm.css'

interface Props {
  onAtualizarLista: () => void
}

function ProdutoForm({ onAtualizarLista }: Props) {
  const [nome, setNome] = useState('')
  const [preco, setPreco] = useState('')
  const [estoque, setEstoque] = useState('')
  const [loading, setLoading] = useState(false)
  const [erro, setErro] = useState<string | null>(null)
  const [sucesso, setSucesso] = useState<string | null>(null)

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setErro(null)
    setSucesso(null)

    try {
      setLoading(true)
      await produtoService.criar({
        nome,
        preco: Number(preco),
        estoque: Number(estoque),
        ativo: true
      })
      setNome('')
      setPreco('')
      setEstoque('')
      setSucesso('Produto cadastrado com sucesso!')
      onAtualizarLista()

      setTimeout(() => setSucesso(null), 3000)
    } catch {
      setErro('Erro ao cadastrar. Tente novamente.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <form className="form-card" onSubmit={handleSubmit}>
      <h2 className="form-title">
        <span className="form-title-icon">✨</span>
        Cadastrar Produto
      </h2>

      {erro && (
        <div className="mensagem mensagem-erro">⚠️ {erro}</div>
      )}
      {sucesso && (
        <div className="mensagem mensagem-sucesso">✅ {sucesso}</div>
      )}

      <div className="form-grid" style={{ marginTop: '1.5rem' }}>
        <div className="campo">
          <label htmlFor="nome">
            Nome <span className="required">*</span>
          </label>
          <input
            id="nome"
            type="text"
            value={nome}
            onChange={e => setNome(e.target.value)}
            placeholder="Ex: Camiseta Premium"
            required
          />
        </div>

        <div className="campo">
          <label htmlFor="preco">
            Preço (R$) <span className="required">*</span>
          </label>
          <input
            id="preco"
            type="number"
            step="0.01"
            min="0"
            value={preco}
            onChange={e => setPreco(e.target.value)}
            placeholder="0,00"
            required
          />
        </div>

        <div className="campo">
          <label htmlFor="estoque">
            Estoque <span className="required">*</span>
          </label>
          <input
            id="estoque"
            type="number"
            min="0"
            value={estoque}
            onChange={e => setEstoque(e.target.value)}
            placeholder="0"
            required
          />
        </div>
      </div>

      <div className="form-actions">
        <button
          type="submit"
          className={`btn btn-primario ${loading ? 'btn-loading' : ''}`}
          disabled={loading}
        >
          {loading ? 'Salvando...' : '💾 Cadastrar'}
        </button>
        <button
          type="button"
          className="btn btn-secundario"
          onClick={() => {
            setNome('')
            setPreco('')
            setEstoque('')
            setErro(null)
            setSucesso(null)
          }}
        >
          🗑️ Limpar
        </button>
      </div>
    </form>
  )
}

export default ProdutoForm