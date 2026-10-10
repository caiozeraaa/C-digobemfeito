import { useState, useEffect } from 'react'
import { isAxiosError } from 'axios'
import { vendaService } from '../services/vendaService'
import { clienteService } from '../services/clienteService'
import { produtoService } from '../services/produtoService'
import type { Cliente } from '../types/Cliente'
import type { Produto } from '../types/Produto'
import './VendaForm.css'

interface Props {
  onVendaConcluida: () => void
}

function VendaForm({ onVendaConcluida }: Props) {
  const [clienteId, setClienteId] = useState('')
  const [produtoId, setProdutoId] = useState('')
  const [quantidade, setQuantidade] = useState('')
  
  const [clientes, setClientes] = useState<Cliente[]>([])
  const [produtos, setProdutos] = useState<Produto[]>([])
  
  const [loading, setLoading] = useState(false)
  const [erro, setErro] = useState<string | null>(null)
  const [sucesso, setSucesso] = useState<string | null>(null)

  useEffect(() => {
    const carregarDados = async () => {
      try {
        const [listaClientes, listaProdutos] = await Promise.all([
          clienteService.listar(),
          produtoService.listar()
        ])
        setClientes(listaClientes.filter(c => c.ativo))
        setProdutos(listaProdutos.filter(p => p.ativo))
      } catch {
        setErro('Erro ao carregar clientes e produtos.')
      }
    }
    carregarDados()
  }, [])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setErro(null)
    setSucesso(null)

    if (!clienteId || !produtoId || !quantidade) {
      setErro('Preencha todos os campos obrigatórios.')
      return
    }

    const qtd = Number(quantidade)
    if (qtd < 1) {
      setErro('A quantidade deve ser maior que zero.')
      return
    }

    try {
      setLoading(true)
      
      const vendaRealizada = await vendaService.realizarVenda({
        clienteId: Number(clienteId),
        produtoId: Number(produtoId),
        quantidade: qtd
      })

      setSucesso(`✅ Venda realizada com sucesso! Valor total: R$ ${vendaRealizada.valorTotal.toFixed(2)}`)
      
      setClienteId('')
      setProdutoId('')
      setQuantidade('')
      
      onVendaConcluida()

      setTimeout(() => setSucesso(null), 5000)
    } catch (error) {
      // MELHORIA: tratamento seguro com isAxiosError
      if (isAxiosError(error)) {
        if (error.response) {
          // API retornou erro (texto puro ou objeto)
          const msg = typeof error.response.data === 'string' 
            ? error.response.data 
            : error.response.data?.message || error.response.statusText
          setErro(` ${msg}`)
        } else if (error.request) {
          setErro(' Erro de conexão com o servidor.')
        } else {
          setErro(`❌ ${error.message}`)
        }
      } else {
        setErro('❌ Erro desconhecido ao realizar venda.')
      }
    } finally {
      setLoading(false)
    }
  }

  return (
    <form className="form-card venda-form" onSubmit={handleSubmit}>
      <h2 className="form-title">
        <span className="form-title-icon">💰</span>
        Nova Venda
      </h2>

      {erro && <div className="mensagem mensagem-erro">{erro}</div>}
      {sucesso && <div className="mensagem mensagem-sucesso">{sucesso}</div>}

      <div className="form-grid" style={{ marginTop: '1.5rem' }}>
        <div className="campo">
          <label htmlFor="cliente">Cliente <span className="required">*</span></label>
          <select
            id="cliente"
            value={clienteId}
            onChange={e => setClienteId(e.target.value)}
            required
            disabled={loading}
          >
            <option value="">Selecione um cliente...</option>
            {clientes.map(c => (
              <option key={c.id} value={c.id}>{c.nome}</option>
            ))}
          </select>
        </div>

        <div className="campo">
          <label htmlFor="produto">Produto <span className="required">*</span></label>
          <select
            id="produto"
            value={produtoId}
            onChange={e => setProdutoId(e.target.value)}
            required
            disabled={loading}
          >
            <option value="">Selecione um produto...</option>
            {produtos.map(p => (
              <option key={p.id} value={p.id}>{p.nome} (R$ {p.preco.toFixed(2)})</option>
            ))}
          </select>
        </div>

        <div className="campo">
          <label htmlFor="quantidade">Quantidade <span className="required">*</span></label>
          <input
            id="quantidade"
            type="number"
            min="1"
            step="1"
            value={quantidade}
            onChange={e => setQuantidade(e.target.value)}
            placeholder="Ex: 1"
            required
            disabled={loading}
          />
        </div>
      </div>

      <div className="form-actions">
        <button
          type="submit"
          className={`btn btn-primario ${loading ? 'btn-loading' : ''}`}
          disabled={loading}
        >
          {loading ? 'Processando...' : '✅ Confirmar Venda'}
        </button>
        <button
          type="button"
          className="btn btn-secundario"
          onClick={() => {
            setClienteId('')
            setProdutoId('')
            setQuantidade('')
            setErro(null)
            setSucesso(null)
          }}
          disabled={loading}
        >
          🗑️ Limpar
        </button>
      </div>
    </form>
  )
}

export default VendaForm