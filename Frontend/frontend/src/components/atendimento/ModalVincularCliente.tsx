import { useEffect, useState } from 'react'
import Modal from '../comum/Modal'
import { clienteService } from '../../services/clienteService'
import { mensagemDeErro } from '../../utils/erros'
import { mascaraTelefone } from '../../utils/mascaras'
import type { Cliente } from '../../types/Cliente'

interface Props {
  aoEscolher: (clienteId: number | null) => Promise<void>
  aoFechar: () => void
}

function ModalVincularCliente({ aoEscolher, aoFechar }: Props) {
  const [busca, setBusca] = useState('')
  const [clientes, setClientes] = useState<Cliente[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  // Busca no servidor, só clientes ativos, esperando 300 ms sem digitar
  useEffect(() => {
    let ativo = true
    const espera = setTimeout(() => {
      clienteService.listar(busca.trim(), true)
        .then((lista) => { if (ativo) setClientes(lista) })
        .catch((e) => { if (ativo) setErro(mensagemDeErro(e)) })
    }, 300)
    return () => { ativo = false; clearTimeout(espera) }
  }, [busca])

  async function escolher(id: number | null) {
    if (enviando) return
    setEnviando(true)
    try {
      await aoEscolher(id)
    } catch (e) {
      setErro(mensagemDeErro(e))
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Vincular cliente" subtitulo="Busque por nome, telefone ou e-mail" aoFechar={aoFechar}>
      <input className="input-busca busca-atendimento" type="search" autoFocus aria-label="Buscar cliente" placeholder="Buscar cliente…"
        value={busca} onChange={(e) => setBusca(e.target.value)} />
      {erro && <div className="alerta alerta-erro" role="alert" style={{ marginTop: 10 }}>{erro}</div>}
      <div className="lista-clientes-vincular">
        <button type="button" className="opcao-grande" disabled={enviando} onClick={() => escolher(null)}>
          <strong>Balcão</strong><span>sem cliente vinculado</span>
        </button>
        {clientes?.map((c) => (
          <button key={c.id} type="button" className="opcao-grande" disabled={enviando} onClick={() => escolher(c.id)}>
            <strong>{c.nome}</strong>
            <span>{mascaraTelefone(c.telefone)}{c.email ? ` · ${c.email}` : ''}</span>
          </button>
        ))}
        {clientes?.length === 0 && <div className="suave" style={{ padding: 12 }}>Nenhum cliente encontrado.</div>}
      </div>
    </Modal>
  )
}

export default ModalVincularCliente
