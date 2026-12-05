import { useEffect, type ReactNode } from 'react'

interface Props {
  titulo: string
  subtitulo?: string
  aoFechar: () => void
  children: ReactNode
}

// Janela por cima da tela. Fecha no ✕, no Esc ou clicando fora.
function Modal({ titulo, subtitulo, aoFechar, children }: Props) {
  useEffect(() => {
    const aoTeclar = (e: KeyboardEvent) => { if (e.key === 'Escape') aoFechar() }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  }, [aoFechar])

  return (
    <div className="overlay" onMouseDown={(e) => { if (e.target === e.currentTarget) aoFechar() }}>
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="modal-titulo">
        <div className="modal-topo">
          <div>
            <h3 id="modal-titulo">{titulo}</h3>
            {subtitulo && <p className="modal-sub">{subtitulo}</p>}
          </div>
          <button type="button" className="btn-icone" aria-label="Fechar" onClick={aoFechar}>✕</button>
        </div>
        <div className="modal-corpo">{children}</div>
      </div>
    </div>
  )
}

export default Modal
