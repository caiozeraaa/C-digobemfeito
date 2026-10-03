import { useEffect, useState } from 'react'
import { produtoService } from './services/produtoService'
import ProdutoForm from './components/ProdutoForm'
import ProdutoList from './components/ProdutoList'
import type { Produto } from './types/Produto'
import './App.css'

function App() {
  const [produtos, setProdutos] = useState<Produto[]>([])
  const [loading, setLoading] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  const carregarProdutos = async () => {
    try {
      setLoading(true)
      const dados = await produtoService.listar()
      setProdutos(dados)
      setErro(null)
    } catch {
      setErro('Erro ao carregar produtos.')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    carregarProdutos()
  }, [])

  return (
    <div className="app-container">
      <header className="app-header">
        <div className="app-header-icon">📦</div>
        <div>
          <h1>Gestão de Produtos</h1>
          <p>Cadastre e gerencie seu catálogo</p>
        </div>
      </header>

      <main className="app-content">
        {erro && (
          <div className="mensagem mensagem-erro">️ {erro}</div>
        )}

        <ProdutoForm onAtualizarLista={carregarProdutos} />
        <ProdutoList
          produtos={produtos}
          loading={loading}
          onAtualizarLista={carregarProdutos}
        />
      </main>
    </div>
  )
}

export default App