// Os três estados de uma lista: carregando, vazia e com erro (visual do protótipo).

export function Carregando({ texto = 'Carregando…' }: { texto?: string }) {
  return (
    <div className="estado">
      <div className="spinner" />
      <span>{texto}</span>
    </div>
  )
}

export function Vazio({ texto }: { texto: string }) {
  return (
    <div className="estado estado-vazio">
      <span className="estado-ic" aria-hidden="true">🗂️</span>
      <span>{texto}</span>
    </div>
  )
}

export function ErroEstado({ texto, aoTentarDeNovo }: { texto: string; aoTentarDeNovo?: () => void }) {
  return (
    <div className="estado estado-erro">
      <span className="estado-ic" aria-hidden="true">⚠️</span>
      <span>{texto}</span>
      {aoTentarDeNovo && <button type="button" className="btn btn-contorno" onClick={aoTentarDeNovo}>Tentar novamente</button>}
    </div>
  )
}
