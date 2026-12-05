import { useState, type ReactNode } from 'react'
import Modal from './Modal'

interface Props {
  titulo: string
  mensagem: ReactNode
  perigo?: boolean // botão vermelho para ações como "Desativar"
  aoConfirmar: () => Promise<void>
  aoFechar: () => void
}

function ModalConfirmar({ titulo, mensagem, perigo, aoConfirmar, aoFechar }: Props) {
  const [ocupado, setOcupado] = useState(false)

  async function confirmar() {
    setOcupado(true)
    try {
      await aoConfirmar()
    } finally {
      setOcupado(false)
    }
  }

  return (
    <Modal titulo={titulo} aoFechar={aoFechar}>
      <p style={{ marginTop: 0 }}>{mensagem}</p>
      <div className="modal-botoes">
        <button type="button" className="btn btn-contorno" onClick={aoFechar}>Voltar</button>
        <button type="button" className={`btn ${perigo ? 'btn-perigo' : 'btn-primario'}`} onClick={confirmar} disabled={ocupado} autoFocus>
          {ocupado ? 'Aguarde…' : 'Confirmar'}
        </button>
      </div>
    </Modal>
  )
}

export default ModalConfirmar
