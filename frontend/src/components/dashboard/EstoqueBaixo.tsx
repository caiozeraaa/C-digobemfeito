import type { ProdutoEstoqueBaixo } from '../../types/Dashboard'

interface Props {
  dados: ProdutoEstoqueBaixo[]
}

function EstoqueBaixo({ dados }: Props) {
  return (
    <section className="dash-painel">
      <header className="dash-painel-cabecalho">
        <h3><span>⚠️</span> Estoque baixo</h3>
        {dados.length > 0 && (
          <span className="dash-selo dash-selo-alerta">{dados.length} itens</span>
        )}
      </header>

      {dados.length === 0 ? (
        <p className="dash-vazio">✅ Todos os produtos com estoque ok.</p>
      ) : (
        <ul className="dash-estoque-lista">
          {dados.map(p => (
            <li key={p.id} className={`dash-estoque-item ${p.estoque <= 2 ? 'critico' : ''}`}>
              <div className="dash-estoque-info">
                <span className="dash-estoque-nome">{p.nome}</span>
                <span className="dash-estoque-barra">
                  <span
                    className="dash-estoque-barra-preenchimento"
                    style={{ width: `${Math.min(p.estoque * 10, 100)}%` }}
                  />
                </span>
              </div>
              <span className="dash-estoque-qtd">
                {p.estoque === 0 ? 'ESGOTADO' : `${p.estoque} un.`}
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

export default EstoqueBaixo