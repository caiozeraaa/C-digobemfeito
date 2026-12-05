import { useEffect } from 'react'
import type { Produto } from '../../types/Produto'
import { formatarMoeda } from '../../utils/formatadores'
import FotoUpload from './FotoUpload'
import './ModalFoto.css'

interface Props {
  produto: Produto
  onClose: () => void
  onAtualizar: () => void
}

function ModalFoto({ produto, onClose, onAtualizar }: Props) {
  useEffect(() => {
    function handleKeyDown(e: KeyboardEvent) {
      if (e.key === 'Escape') onClose()
    }
    window.addEventListener('keydown', handleKeyDown)
    document.body.style.overflow = 'hidden'
    return () => {
      window.removeEventListener('keydown', handleKeyDown)
      document.body.style.overflow = ''
    }
  }, [onClose])

  const handleBackdropClick = (e: React.MouseEvent) => {
    if (e.target === e.currentTarget) onClose()
  }

  return (
    <div className="modal-foto-backdrop" onClick={handleBackdropClick}>
      <div className="modal-foto-conteudo">
        <button className="modal-foto-fechar" onClick={onClose} title="Fechar">
          ✕
        </button>

        <h3 className="modal-foto-titulo">
          <span>📷</span>
          {produto.nome}
        </h3>
        <p className="modal-foto-subtitulo">
          {formatarMoeda(produto.preco)}
        </p>

        {produto.fotoBase64 ? (
          <div className="modal-foto-preview">
            <img src={produto.fotoBase64} alt={produto.nome} />
          </div>
        ) : (
          <div className="modal-foto-sem-foto">
            <span className="modal-foto-sem-foto-icon">📷</span>
            <p>Este produto ainda não tem foto.</p>
          </div>
        )}

        <FotoUpload
          produtoId={produto.id}
          fotoBase64Atual={produto.fotoBase64 ?? null}
          onAtualizar={() => {
            onAtualizar()
            onClose()
          }}
        />
      </div>
    </div>
  )
}

export default ModalFoto