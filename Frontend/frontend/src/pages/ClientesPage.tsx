import { useEffect, useState } from 'react'
import { clienteService } from '../services/clienteService'
import ClienteForm from '../components/ClienteForm'
import ClienteList from '../components/ClienteList'
import type { Cliente } from '../types/Cliente'
import './ClientesPage.css'

function ClientesPage() {
  const [clientes, setClientes] = useState<Cliente[]>([])
  const [loading, setLoading] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  const carregarClientes = async () => {
    try {
      setLoading(true)
      const dados = await clienteService.listar()
      setClientes(dados)
      setErro(null)
    } catch {
      setErro('Erro ao carregar clientes.')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    carregarClientes()
  }, [])

  return (
    <div className="page-container">
      <header className="page-header">
        <div className="page-header-icon">👤</div>
        <div>
          <h1>Gestão de Clientes</h1>
          <p>Cadastre e gerencie seus clientes</p>
        </div>
      </header>

      <div className="page-content">
        {erro && (
          <div className="mensagem mensagem-erro">⚠️ {erro}</div>
        )}

        <ClienteForm onClienteCriado={carregarClientes} />
        <ClienteList clientes={clientes} loading={loading} />
      </div>
    </div>
  )
}

export default ClientesPage