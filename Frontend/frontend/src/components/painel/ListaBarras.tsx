import { formatarMoeda } from '../../utils/formatadores'
import type { QuantidadePorNome } from '../../types/Painel'

// Lista com barra proporcional (ex.: bebidas por tipo)
function ListaBarras({ dados, unidade = 'un.' }: { dados: QuantidadePorNome[]; unidade?: string }) {
  const maior = Math.max(1, ...dados.map((d) => d.quantidade))
  return (
    <div className="top-lista">
      {dados.map((d) => (
        <div key={d.nome} className="top-linha">
          <span><strong>{d.nome}</strong></span>
          <span className="suave">{d.quantidade} {unidade} · {formatarMoeda(d.valor)}</span>
          <div className="top-barra"><i style={{ width: `${(d.quantidade / maior) * 100}%` }} /></div>
        </div>
      ))}
    </div>
  )
}

export default ListaBarras
