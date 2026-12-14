import { useState } from 'react'
import { useToast } from '../../context/ToastContext'
import { vendaService } from '../../services/vendaService'
import { mensagemDeErro } from '../../utils/erros'

interface Props {
  vendaId: number
  bloco?: boolean
}

// baixa o comprovante da venda em pdf (gerado pela api, com o token do usuario)
function BotaoComprovante({ vendaId, bloco }: Props) {
  const mostrarToast = useToast()
  const [gerando, setGerando] = useState(false)

  async function baixar() {
    setGerando(true)
    try {
      await vendaService.comprovante(vendaId)
    } catch (e) {
      mostrarToast(mensagemDeErro(e, 'Não foi possível gerar o comprovante.'), 'erro')
    } finally {
      setGerando(false)
    }
  }

  return (
    <button type="button" className={`btn btn-contorno${bloco ? ' btn-bloco' : ''}`} onClick={baixar} disabled={gerando}>
      {gerando ? 'Gerando…' : '⬇ Comprovante (PDF)'}
    </button>
  )
}

export default BotaoComprovante
