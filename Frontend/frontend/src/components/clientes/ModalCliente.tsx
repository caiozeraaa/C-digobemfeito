import { useState, type FormEvent, type ReactNode } from 'react'
import Modal from '../comum/Modal'
import { clienteService } from '../../services/clienteService'
import { useToast } from '../../context/ToastContext'
import { mensagemDeErro } from '../../utils/erros'
import { apenasDigitos, mascaraCep, mascaraCpf, mascaraTelefone } from '../../utils/mascaras'
import type { Cliente, ClienteRequest } from '../../types/Cliente'

interface Props {
  cliente: Cliente | null // null = novo cliente
  aoFechar: () => void
  aoSalvar: (cliente: Cliente) => void
}

type Campo = 'nome' | 'telefone' | 'email' | 'cpf' | 'cep' | 'logradouro' | 'numero' | 'bairro' | 'cidade'
type Form = Record<Campo, string>

function formInicial(c: Cliente | null): Form {
  return {
    nome: c?.nome ?? '',
    telefone: mascaraTelefone(c?.telefone),
    email: c?.email ?? '',
    cpf: mascaraCpf(c?.cpf),
    cep: mascaraCep(c?.cep),
    logradouro: c?.logradouro ?? '',
    numero: c?.numero ?? '',
    bairro: c?.bairro ?? '',
    cidade: c?.cidade ?? '',
  }
}

const vazioParaNull = (v: string) => (v.trim() === '' ? null : v.trim())

function ModalCliente({ cliente, aoFechar, aoSalvar }: Props) {
  const mostrarToast = useToast()
  const [form, setForm] = useState<Form>(() => formInicial(cliente))
  const [erros, setErros] = useState<Partial<Record<Campo, string>>>({})
  const [salvando, setSalvando] = useState(false)
  // O endereço é opcional: começa aberto só se o cliente já tem endereço
  const [mostrarEndereco, setMostrarEndereco] = useState(Boolean(cliente?.cep || cliente?.logradouro || cliente?.cidade))

  function alterar(campo: Campo, valor: string) {
    // Telefone, CPF e CEP ganham a máscara enquanto o usuário digita
    if (campo === 'telefone') valor = mascaraTelefone(valor)
    if (campo === 'cpf') valor = mascaraCpf(valor)
    if (campo === 'cep') valor = mascaraCep(valor)
    setForm((f) => ({ ...f, [campo]: valor }))
    if (erros[campo]) setErros((e) => ({ ...e, [campo]: undefined })) // o aviso some quando o campo é corrigido
  }

  async function salvar(e: FormEvent) {
    e.preventDefault()
    const novosErros: Partial<Record<Campo, string>> = {}
    if (!form.nome.trim()) novosErros.nome = 'Informe o nome do cliente.'
    if (apenasDigitos(form.telefone).length < 10) novosErros.telefone = 'Informe um telefone válido com DDD.'
    if (form.email.trim() && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(form.email.trim())) novosErros.email = 'E-mail inválido.'
    if (form.cpf && apenasDigitos(form.cpf).length !== 11) novosErros.cpf = 'O CPF deve ter 11 dígitos.'
    if (mostrarEndereco && form.cep && apenasDigitos(form.cep).length !== 8) novosErros.cep = 'O CEP deve ter 8 dígitos.'
    setErros(novosErros)
    if (Object.keys(novosErros).length > 0) return

    // Telefone, CPF e CEP vão só com os dígitos; endereço recolhido = sem endereço
    const dados: ClienteRequest = {
      nome: form.nome.trim(),
      telefone: apenasDigitos(form.telefone),
      email: vazioParaNull(form.email),
      cpf: vazioParaNull(apenasDigitos(form.cpf)),
      cep: mostrarEndereco ? vazioParaNull(apenasDigitos(form.cep)) : null,
      logradouro: mostrarEndereco ? vazioParaNull(form.logradouro) : null,
      numero: mostrarEndereco ? vazioParaNull(form.numero) : null,
      bairro: mostrarEndereco ? vazioParaNull(form.bairro) : null,
      cidade: mostrarEndereco ? vazioParaNull(form.cidade) : null,
    }

    setSalvando(true)
    try {
      const salvo = cliente ? await clienteService.atualizar(cliente.id, dados) : await clienteService.criar(dados)
      mostrarToast(cliente ? 'Cliente atualizado.' : 'Cliente cadastrado.')
      aoSalvar(salvo)
    } catch (erro) {
      mostrarToast(mensagemDeErro(erro), 'erro')
      setSalvando(false)
    }
  }

  // Um campo de texto com rótulo e aviso de erro
  const campo = (id: Campo, rotulo: ReactNode, extra?: { tipo?: string; max?: number; foco?: boolean; modo?: 'numeric' | 'tel' | 'email' }) => (
    <div className="campo">
      <label htmlFor={`cli-${id}`}>{rotulo}</label>
      <input
        id={`cli-${id}`}
        type={extra?.tipo ?? 'text'}
        inputMode={extra?.modo}
        value={form[id]}
        maxLength={extra?.max}
        autoFocus={extra?.foco}
        onChange={(e) => alterar(id, e.target.value)}
      />
      {erros[id] && <div className="erro-campo">{erros[id]}</div>}
    </div>
  )

  return (
    <Modal titulo={cliente ? 'Editar cliente' : 'Novo cliente'} subtitulo="Nome e telefone são obrigatórios; o resto é opcional." aoFechar={aoFechar}>
      <form onSubmit={salvar} noValidate>
        {campo('nome', <>Nome <span className="obrig">*</span></>, { max: 100, foco: true })}
        <div className="linha-2">
          {campo('telefone', <>Telefone <span className="obrig">*</span></>, { tipo: 'tel', modo: 'tel' })}
          {campo('email', 'E-mail', { tipo: 'email', max: 100, modo: 'email' })}
        </div>
        {campo('cpf', 'CPF (opcional)', { modo: 'numeric' })}

        <button type="button" className={`chip${mostrarEndereco ? ' chip-ativa' : ''}`} style={{ marginBottom: 12 }}
          aria-expanded={mostrarEndereco} onClick={() => setMostrarEndereco((v) => !v)}>
          📍 Endereço para entrega {mostrarEndereco ? '▲ recolher' : '▼ expandir'}
        </button>

        {mostrarEndereco && (
          <>
            <div className="linha-2">
              {campo('cep', 'CEP', { modo: 'numeric' })}
              {campo('cidade', 'Cidade', { max: 80 })}
            </div>
            {campo('logradouro', 'Logradouro', { max: 150 })}
            <div className="linha-2">
              {campo('numero', 'Número', { max: 10 })}
              {campo('bairro', 'Bairro', { max: 80 })}
            </div>
          </>
        )}

        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Cancelar</button>
          <button type="submit" className="btn btn-primario" disabled={salvando}>{salvando ? 'Salvando…' : 'Salvar'}</button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalCliente
