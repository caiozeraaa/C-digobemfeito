import { useEffect, useMemo, useRef, useState } from 'react'
import { produtoService } from '../../services/produtoService'
import './FotoUpload.css'

interface Props {
  produtoId: number
  fotoBase64Atual?: string | null
  onAtualizar: () => void
}

function FotoUpload({ produtoId, fotoBase64Atual, onAtualizar }: Props) {
  const inputRef = useRef<HTMLInputElement>(null)
  const [arquivo, setArquivo] = useState<File | null>(null)
  const [carregando, setCarregando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  // Preview derivado do arquivo, sem vazamento de memória
  const preview = useMemo(
    () => (arquivo ? URL.createObjectURL(arquivo) : null),
    [arquivo],
  )

  useEffect(
    () => () => {
      if (preview) URL.revokeObjectURL(preview)
    },
    [preview],
  )

  function handleSelecionar(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    if (!file) return

    if (!file.type.startsWith('image/')) {
      setErro('Selecione uma imagem válida.')
      return
    }
    if (file.size > 5 * 1024 * 1024) {
      setErro('Imagem muito grande (máx. 5MB).')
      return
    }

    setArquivo(file)
    setErro(null)
  }

  async function handleSalvar() {
    if (!arquivo) return
    try {
      setCarregando(true)
      setErro(null)
      await produtoService.uploadFoto(produtoId, arquivo)
      setArquivo(null)
      if (inputRef.current) inputRef.current.value = ''
      onAtualizar()
    } catch {
      setErro('Erro ao salvar a foto.')
    } finally {
      setCarregando(false)
    }
  }

  async function handleRemover() {
    if (!window.confirm('Remover a foto do produto?')) return
    try {
      setCarregando(true)
      setErro(null)
      await produtoService.removerFoto(produtoId)
      onAtualizar()
    } catch {
      setErro('Erro ao remover a foto.')
    } finally {
      setCarregando(false)
    }
  }

  const imgSrc = preview ?? fotoBase64Atual ?? null

  return (
    <div className="foto-upload">
      <h4 className="foto-upload-titulo">📷 Foto do produto</h4>

      {imgSrc && (
        <img
          className="foto-upload-preview"
          src={imgSrc}
          alt="Preview"
        />
      )}

      {erro && <p className="foto-upload-erro">⚠️ {erro}</p>}

      <input
        ref={inputRef}
        className="foto-upload-input"
        type="file"
        accept="image/jpeg,image/png,image/gif,image/webp"
        onChange={handleSelecionar}
        disabled={carregando}
      />

      <div className="foto-upload-acoes">
        {arquivo && (
          <button
            type="button"
            className="foto-upload-botao foto-upload-botao--primario"
            onClick={handleSalvar}
            disabled={carregando}
          >
            {carregando ? 'Salvando...' : '💾 Salvar foto'}
          </button>
        )}
        {fotoBase64Atual && !arquivo && (
          <button
            type="button"
            className="foto-upload-botao foto-upload-botao--perigo"
            onClick={handleRemover}
            disabled={carregando}
          >
            🗑️ Remover foto
          </button>
        )}
      </div>
    </div>
  )
}

export default FotoUpload