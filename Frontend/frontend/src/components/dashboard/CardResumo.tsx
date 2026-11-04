interface Props {
  titulo: string
  valor: string
  icone: string
  destaque?: boolean   // prop opcional
}

function CardResumo({ titulo, valor, icone, destaque = false }: Props) {
  return (
    <div style={{
      background: destaque ? 'var(--accent)' : 'var(--bg-card)',
      color: destaque ? 'var(--text-inverse)' : 'var(--text)',
      border: destaque ? 'none' : '1px solid var(--border)',
      borderLeft: `6px solid ${destaque ? 'var(--accent-hover)' : 'var(--accent)'}`,
      borderRadius: 'var(--radius)', padding: 16,
      boxShadow: 'var(--shadow)'
    }}>
      <div style={{ fontSize: 13, opacity: 0.8 }}>{icone} {titulo}</div>
      <div style={{ fontSize: 26, fontWeight: 800, marginTop: 6 }}>{valor}</div>
    </div>
  )
}
export default CardResumo
