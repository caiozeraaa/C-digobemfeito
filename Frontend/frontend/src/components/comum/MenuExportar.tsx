import { useEffect, useRef, useState } from 'react'
import { useToast } from '../../context/ToastContext'
import { mensagemDeErro } from '../../utils/erros'

export interface OpcaoExportar {
  rotulo: string
  baixar: () => Promise<void>
}

interface Props {
  opcoes: OpcaoExportar[]
  desabilitado?: boolean
}

// Botão "Exportar" com a lista de formatos (Excel, CSV, PDF).
// Enquanto o arquivo é gerado mostra "Gerando…"; se der erro, aparece um aviso com o motivo.
function MenuExportar({ opcoes, desabilitado }: Props) {
  const mostrarToast = useToast()
  const [aberto, setAberto] = useState(false)
  const [gerando, setGerando] = useState(false)
  const caixa = useRef<HTMLDivElement>(null)

  // Fecha a lista ao clicar fora dela ou apertar Esc
  useEffect(() => {
    if (!aberto) return
    const aoClicar = (e: MouseEvent) => { if (!caixa.current?.contains(e.target as Node)) setAberto(false) }
    const aoTeclar = (e: KeyboardEvent) => { if (e.key === 'Escape') setAberto(false) }
    document.addEventListener('mousedown', aoClicar)
    document.addEventListener('keydown', aoTeclar)
    return () => {
      document.removeEventListener('mousedown', aoClicar)
      document.removeEventListener('keydown', aoTeclar)
    }
  }, [aberto])

  async function escolher(opcao: OpcaoExportar) {
    setAberto(false)
    setGerando(true)
    try {
      await opcao.baixar()
    } catch (e) {
      mostrarToast(mensagemDeErro(e, `Não foi possível gerar o arquivo (${opcao.rotulo}).`), 'erro')
    } finally {
      setGerando(false)
    }
  }

  return (
    <div className="menu-exportar" ref={caixa}>
      <button type="button" className="btn btn-contorno" onClick={() => setAberto((a) => !a)}
        disabled={desabilitado || gerando} aria-haspopup="menu" aria-expanded={aberto}>
        {gerando ? 'Gerando…' : '⬇ Exportar ▾'}
      </button>
      {aberto && (
        <ul className="menu-exportar-lista" role="menu">
          {opcoes.map((o) => (
            <li key={o.rotulo}>
              <button type="button" role="menuitem" onClick={() => escolher(o)}>{o.rotulo}</button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

export default MenuExportar
