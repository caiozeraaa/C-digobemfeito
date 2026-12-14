import { useEffect, useState } from 'react'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import MenuExportar from '../components/comum/MenuExportar'
import { Carregando, ErroEstado, Vazio } from '../components/comum/Estados'
import ModalConfirmar from '../components/comum/ModalConfirmar'
import ModalCliente from '../components/clientes/ModalCliente'
import { clienteService } from '../services/clienteService'
import { useToast } from '../context/ToastContext'
import { mensagemDeErro } from '../utils/erros'
import { mascaraTelefone } from '../utils/mascaras'
import type { Cliente } from '../types/Cliente'

type ModalAberto =
  | { tipo: 'form'; cliente: Cliente | null }
  | { tipo: 'ativo'; cliente: Cliente }
  | null

// caixa e administrador usam esta tela
function ClientesPage() {
  const mostrarToast = useToast()
  const [busca, setBusca] = useState('')
  const [clientes, setClientes] = useState<Cliente[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0)
  const [modal, setModal] = useState<ModalAberto>(null)

  // busca no servidor com "debounce": espera 350 ms sem digitar antes de pedir,
  // para nao mandar uma requisicao a cada letra.
  useEffect(() => {
    let ativo = true // descarta respostas de buscas antigas que chegarem atrasadas
    const espera = setTimeout(() => {
      clienteService.listar(busca.trim())
        .then((lista) => { if (ativo) { setClientes(lista); setErro(null) } })
        .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível carregar os clientes.')) })
    }, 350)
    return () => { ativo = false; clearTimeout(espera) }
  }, [busca, recarregar])

  const atualizarLista = () => setRecarregar((n) => n + 1)

  async function alternarAtivo(c: Cliente) {
    try {
      const atualizado = await clienteService.alterarAtivo(c.id, !c.ativo)
      mostrarToast(atualizado.ativo ? `${c.nome} reativado(a).` : `${c.nome} desativado(a).`, 'info')
      setModal(null)
      atualizarLista()
    } catch (e) {
      mostrarToast(mensagemDeErro(e), 'erro')
    }
  }

  let conteudo
  if (erro) conteudo = <ErroEstado texto={erro} aoTentarDeNovo={() => { setErro(null); setClientes(null); atualizarLista() }} />
  else if (!clientes) conteudo = <Carregando texto="Carregando clientes…" />
  else if (clientes.length === 0) conteudo = <Vazio texto={busca ? 'Nenhum cliente encontrado para essa busca.' : 'Nenhum cliente cadastrado.'} />
  else conteudo = (
    <div className="rolagem" style={{ maxHeight: 'calc(100vh - 260px)' }}>
      <table>
        <thead>
          <tr><th>Nome</th><th>Telefone</th><th>E-mail</th><th>Status</th><th><span className="sr-only">Ações</span></th></tr>
        </thead>
        <tbody>
          {clientes.map((c) => (
            <tr key={c.id}>
              <td><strong>{c.nome}</strong></td>
              <td>{mascaraTelefone(c.telefone)}</td>
              <td>{c.email || '—'}</td>
              <td><span className={`badge ${c.ativo ? 'badge-ativo' : 'badge-inativo'}`}>{c.ativo ? 'Ativo' : 'Inativo'}</span></td>
              <td>
                <div className="acoes-linha">
                  <button type="button" className="btn btn-contorno compacto" onClick={() => setModal({ tipo: 'form', cliente: c })}>Editar</button>
                  <button type="button" className={`btn ${c.ativo ? 'btn-outlinePerigo' : 'btn-contorno'} compacto`} onClick={() => setModal({ tipo: 'ativo', cliente: c })}>
                    {c.ativo ? 'Desativar' : 'Reativar'}
                  </button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )

  return (
    <div className="tela">
      <CabecalhoPagina
        titulo="Clientes"
        subtitulo="Cadastro opcional dos atendimentos. Desative em vez de excluir."
        acoes={<>
          <MenuExportar desabilitado={clientes?.length === 0} opcoes={[
            { rotulo: 'Excel (.xlsx)', baixar: () => clienteService.exportar(busca.trim(), 'xlsx') },
            { rotulo: 'CSV', baixar: () => clienteService.exportar(busca.trim(), 'csv') },
          ]} />
          <button type="button" className="btn btn-primario" onClick={() => setModal({ tipo: 'form', cliente: null })}>＋ Novo cliente</button>
        </>}
      />

      <div className="filtros cartao">
        <input
          className="input-busca"
          type="search"
          aria-label="Buscar clientes"
          placeholder="Buscar por nome, telefone ou e-mail…"
          value={busca}
          onChange={(e) => setBusca(e.target.value)}
        />
      </div>

      <div className="cartao tabela-cartao">{conteudo}</div>

      {modal?.tipo === 'form' && (
        <ModalCliente
          cliente={modal.cliente}
          aoFechar={() => setModal(null)}
          aoSalvar={() => { setModal(null); atualizarLista() }}
        />
      )}

      {modal?.tipo === 'ativo' && (
        <ModalConfirmar
          titulo={modal.cliente.ativo ? 'Desativar cliente' : 'Reativar cliente'}
          perigo={modal.cliente.ativo}
          mensagem={modal.cliente.ativo
            ? <><strong>{modal.cliente.nome}</strong> não poderá ser vinculado(a) a novos atendimentos. O cadastro <strong>não será apagado</strong>.</>
            : <><strong>{modal.cliente.nome}</strong> poderá ser vinculado(a) a atendimentos novamente.</>}
          aoConfirmar={() => alternarAtivo(modal.cliente)}
          aoFechar={() => setModal(null)}
        />
      )}
    </div>
  )
}

export default ClientesPage
