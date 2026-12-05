import { useState } from 'react'
import { clienteService } from '../services/clienteService'
import './ClienteForm.css'

interface Props { onClienteCriado: () => void }

function ClienteForm({ onClienteCriado }: Props) {
  const [nome, setNome] = useState('')
  const [email, setEmail] = useState('')
  const [cpf, setCpf] = useState('')
  const [loading, setLoading] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault(); setErro(null)
    try {
      setLoading(true)
      await clienteService.criar({ nome, email, cpf })
      setNome(''); setEmail(''); setCpf('')
      onClienteCriado()
    } catch { setErro('Erro ao cadastrar. Tente novamente.') }
    finally { setLoading(false) }
  }

  return (
    <form className="form-card" onSubmit={handleSubmit}>
      <h2 className="form-title">
        <span className="form-title-icon">✨</span>
        Cadastrar Cliente
      </h2>

      {erro && <div className="mensagem mensagem-erro">⚠️ {erro}</div>}

      <div className="form-grid" style={{ marginTop: '1.5rem' }}>
        <div className="campo">
          <label htmlFor="cliente-nome">
            Nome <span className="required">*</span>
          </label>
          <input
            id="cliente-nome"
            type="text"
            value={nome}
            onChange={e => setNome(e.target.value)}
            placeholder="Ex: Maria Silva"
            required
          />
        </div>

        <div className="campo">
          <label htmlFor="cliente-email">
            Email <span className="required">*</span>
          </label>
          <input
            id="cliente-email"
            type="email"
            value={email}
            onChange={e => setEmail(e.target.value)}
            placeholder="maria@email.com"
            required
          />
        </div>

        <div className="campo">
          <label htmlFor="cliente-cpf">CPF</label>
          <input
            id="cliente-cpf"
            type="text"
            value={cpf}
            onChange={e => setCpf(e.target.value)}
            placeholder="000.000.000-00"
            maxLength={14}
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
            setNome(''); setEmail(''); setCpf('')
            setErro(null)
          }}
        >
          🗑️ Limpar
        </button>
      </div>
    </form>
  )
}

export default ClienteForm
