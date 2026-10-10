import { useState, useEffect } from 'react'
import { vendaService } from '../services/vendaService'
import VendaForm from '../components/VendaForm'
import VendaList from '../components/VendaList'
import type { VendaDetalhada } from '../types/Venda'
import './VendasPage.css'

function VendasPage() {
  const [vendas, setVendas] = useState<VendaDetalhada[]>([])
  const [loading, setLoading] = useState(true)
  const [erro, setErro] = useState<string | null>(null)

  const carregarVendas = async () => {
    setLoading(true)
    setErro(null)
    try {
      const listaVendas = await vendaService.listarVendas()
      setVendas(listaVendas)
    } catch {
      setErro('Erro ao carregar histórico de vendas.')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    carregarVendas()
  }, [])

  return (
    <div className="page-container">
      <header className="page-header">
        <div className="page-header-icon">💰</div>
        <div>
          <h1>Registrar Venda</h1>
          <p>Selecione o cliente, produto e quantidade para finalizar uma venda</p>
        </div>
      </header>

      <div className="page-content"> {/* ✅ CORRIGIDO: era <main> */}
        {erro && (
          <div className="mensagem mensagem-erro">⚠️ {erro}</div>
        )}

        <VendaForm onVendaConcluida={carregarVendas} />
        <VendaList vendas={vendas} loading={loading} />
      </div>
    </div>
  )
}

export default VendasPage