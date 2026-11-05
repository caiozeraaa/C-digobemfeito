interface Props {
  titulo: string
  valor: string
  icone: string
  destaque?: boolean
}

function CardResumo({ titulo, valor, icone, destaque = false }: Props) {
  return (
    <div className={`dash-card ${destaque ? 'dash-card-destaque' : ''}`}>
      <div className="dash-card-topo">
        <span className="dash-card-icone">{icone}</span>
        <span className="dash-card-titulo">{titulo}</span>
      </div>
      <div className="dash-card-valor">{valor}</div>
    </div>
  )
}

export default CardResumo