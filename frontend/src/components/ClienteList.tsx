import './ClienteList.css'
import type { Cliente } from '../types/Cliente'

interface Props {
  clientes: Cliente[]
  loading: boolean
}

function ClienteList({ clientes, loading }: Props) {
  return (
    <section>
      <div className="lista-header">
        <h2>
          📋 Clientes Cadastrados
          <span className="lista-count">{clientes.length}</span>
        </h2>
      </div>

      {loading ? (
        <div className="lista-produtos lista-loading">
          {[1, 2, 3].map((i) => (
            <div key={i} className="skeleton skeleton-card" />
          ))}
        </div>
      ) : clientes.length === 0 ? (
        <div className="lista-vazia">
          <div className="lista-vazia-icon">📭</div>
          <h3>Nenhum cliente cadastrado</h3>
          <p>Preencha o formulário acima para adicionar seu primeiro cliente.</p>
        </div>
      ) : (
        <ul className="lista-produtos">
          {clientes.map((cliente) => (
            <li key={cliente.id} className="produto-item">
              <div className="cliente-info">
                <div className="produto-nome">{cliente.nome}</div>
                <div className="cliente-email">{cliente.email}</div>
                {cliente.cpf && <div className="cliente-cpf">CPF: {cliente.cpf}</div>}
              </div>

              <div className="produto-footer">
                <div className="cliente-status">
                  <span className={`status-badge ${cliente.ativo ? 'status-ativo' : 'status-inativo'}`}>
                    {cliente.ativo ? 'Ativo' : 'Inativo'}
                  </span>
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

export default ClienteList
