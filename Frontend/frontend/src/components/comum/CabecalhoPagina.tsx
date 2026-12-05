import type { ReactNode } from 'react'

function CabecalhoPagina({ titulo, subtitulo, acoes }: { titulo: string; subtitulo?: string; acoes?: ReactNode }) {
  return (
    <header className="cabecalho-pagina">
      <div>
        <h1>{titulo}</h1>
        {subtitulo && <p className="suave">{subtitulo}</p>}
      </div>
      <div className="cabecalho-acoes">{acoes}</div>
    </header>
  )
}

export default CabecalhoPagina
