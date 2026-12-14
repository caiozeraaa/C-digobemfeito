import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import { Carregando, ErroEstado, Vazio } from '../components/comum/Estados'
import ListaAtendimentos from '../components/atendimento/ListaAtendimentos'
import PainelConta from '../components/atendimento/PainelConta'
import ModalMotivo from '../components/atendimento/ModalMotivo'
import ModalPagamento from '../components/atendimento/ModalPagamento'
import ModalNovoAtendimento from '../components/atendimento/ModalNovoAtendimento'
import ModalVincularCliente from '../components/atendimento/ModalVincularCliente'
import { vendaService } from '../services/vendaService'
import { produtoService } from '../services/produtoService'
import { configuracaoService, type Configuracao } from '../services/configuracaoService'
import { caixaService } from '../services/caixaService'
import { useToast } from '../context/ToastContext'
import { mensagemDeErro } from '../utils/erros'
import { formatarHora, formatarMoeda } from '../utils/formatadores'
import { digitandoEmCampo } from '../utils/teclado'
import { FORMAS_PAGAMENTO, type FormaPagamento, type ItemVenda, type Venda } from '../types/Venda'
import type { Produto } from '../types/Produto'
import type { CaixaAtual } from '../types/Caixa'
import '../styles/atendimento.css'
import '../styles/caixa.css'

type ModalAberto =
  | { tipo: 'novo' }
  | { tipo: 'pagamento'; forma: FormaPagamento | null }
  | { tipo: 'remover'; item: ItemVenda }
  | { tipo: 'cancelar' }
  | { tipo: 'cliente' }
  | null

function AtendimentoPage() {
  const mostrarToast = useToast()
  const [abertas, setAbertas] = useState<Venda[] | null>(null)
  const [produtos, setProdutos] = useState<Produto[]>([])
  const [config, setConfig] = useState<Configuracao>({ fichaObrigatoria: false, venderSemEstoque: false, limiteSangria: 0, suprimentoExigeSenha: true })
  const [caixa, setCaixa] = useState<CaixaAtual | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0)
  const [venda, setVenda] = useState<Venda | null>(null) // atendimento selecionado, com os itens
  const [ocupado, setOcupado] = useState(false)          // evita clique duplo enquanto a api responde
  const [modal, setModal] = useState<ModalAberto>(null)
  const [busca, setBusca] = useState('')

  // carrega (e recarrega depois de cada acao) a lista de abertos, os produtos ativos e a configuracao
  useEffect(() => {
    let ativo = true
    Promise.all([vendaService.listar({ apenasAbertas: true }), produtoService.listar({ apenasAtivos: true }), configuracaoService.obter(), caixaService.atual()])
      .then(([listaAbertas, listaProdutos, configuracao, situacaoCaixa]) => {
        if (!ativo) return
        setAbertas(listaAbertas)
        setProdutos(listaProdutos)
        setConfig(configuracao)
        setCaixa(situacaoCaixa)
        setErro(null)
      })
      .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível carregar o atendimento.')) })
    return () => { ativo = false }
  }, [recarregar])

  const atualizarListas = () => setRecarregar((n) => n + 1)

  // sem caixa aberto nao ha atendimento novo (a api tambem recusa; aqui so evitamos o clique inutil)
  const caixaFechado = caixa !== null && !caixa.aberto
  function novoAtendimento() {
    if (caixaFechado) mostrarToast('O caixa está fechado. Abra o caixa na tela Caixa.', 'alerta')
    else setModal({ tipo: 'novo' })
  }

  // mostra o atendimento devolvido pela api. se ele saiu do andamento (pago/cancelado), limpa a selecao.
  function aplicar(v: Venda, mensagem?: string) {
    setVenda(v.status === 'Aberta' || v.status === 'Apresentada' ? v : null)
    atualizarListas()
    if (mensagem) mostrarToast(mensagem)
  }

  // acoes sem modal: trava os botoes, chama a api e mostra o erro num aviso
  async function executar(acao: () => Promise<Venda>, mensagem?: string) {
    if (ocupado) return
    setOcupado(true)
    try {
      aplicar(await acao(), mensagem)
    } catch (e) {
      mostrarToast(mensagemDeErro(e), 'erro')
      atualizarListas() // o estoque pode ter mudado (ex.: outra caixa vendeu a ultima lata)
    } finally {
      setOcupado(false)
    }
  }

  async function selecionar(id: number) {
    try {
      setVenda(await vendaService.detalhe(id))
    } catch (e) {
      mostrarToast(mensagemDeErro(e), 'erro')
    }
  }

  function receber() {
    if (!venda) return
    executar(() => vendaService.receber(venda.id), 'Conta apresentada. Reduções agora exigem autorização.')
  }

  // ---------- atalhos de teclado ----------
  // enter = receber (ou abrir o pagamento, se a conta ja foi apresentada)
  // 1 a 4 = forma de pagamento · f2/f3 = novo atendimento
  // desligados com um modal aberto ou enquanto o usuario digita num campo.
  useEffect(() => {
    const aoTeclar = (e: KeyboardEvent) => {
      if (modal || digitandoEmCampo(e.target)) return
      if (e.key === 'F2' || e.key === 'F3') {
        e.preventDefault() // o f3 do navegador e "procurar na pagina"
        if (!ocupado) novoAtendimento()
        return
      }
      if (!venda || ocupado) return
      if (e.key === 'Enter') {
        e.preventDefault()
        if (venda.status === 'Aberta' && venda.itens.some((i) => !i.removido)) receber()
        else if (venda.status === 'Apresentada') setModal({ tipo: 'pagamento', forma: null })
        return
      }
      const indice = ['1', '2', '3', '4'].indexOf(e.key)
      if (indice >= 0 && venda.status === 'Apresentada') {
        e.preventDefault()
        setModal({ tipo: 'pagamento', forma: FORMAS_PAGAMENTO[indice].forma })
      }
    }
    window.addEventListener('keydown', aoTeclar)
    return () => window.removeEventListener('keydown', aoTeclar)
  })

  if (erro && !abertas) return <div className="tela" style={{ paddingTop: 24 }}><ErroEstado texto={erro} aoTentarDeNovo={atualizarListas} /></div>
  if (!abertas) return <div className="tela" style={{ paddingTop: 24 }}><Carregando texto="Carregando atendimento…" /></div>

  // itens que saem junto ao remover (a refeicao leva a proteina extra)
  const filhosDe = (item: ItemVenda) => venda?.itens.filter((i) => i.itemPaiId === item.id && !i.removido) ?? []

  return (
    <div className="tela atendimento-tela">
      <CabecalhoPagina titulo="Atendimento" subtitulo="Atendimentos em andamento" />
      {caixa && (caixa.aberto ? (
        <div className="barra-caixa barra-caixa-aberto" role="status">
          <span><i className="ao-vivo-dot" aria-hidden="true" /> Caixa aberto{caixa.abertoEm && ` às ${formatarHora(caixa.abertoEm)}`}{caixa.abertoPor && ` por ${caixa.abertoPor}`}</span>
          <Link to="/caixa" className="btn-link">Ir para o caixa →</Link>
        </div>
      ) : (
        <div className="barra-caixa barra-caixa-fechado" role="alert">
          <span>🔒 Caixa fechado. Abra o caixa para começar os atendimentos.</span>
          <Link to="/caixa" className="btn btn-primario">Abrir caixa</Link>
        </div>
      ))}
      <div className="atend-corpo">
        <ListaAtendimentos
          abertas={abertas}
          selecionadaId={venda?.id ?? null}
          busca={busca}
          aoBuscar={setBusca}
          aoSelecionar={selecionar}
          aoNovo={novoAtendimento}
          ocupado={ocupado}
        />

        {venda ? (
          <PainelConta
            key={venda.id} // trocar de atendimento zera a escolha de refeicao e proteinas
            venda={venda}
            produtos={produtos}
            venderSemEstoque={config.venderSemEstoque}
            ocupado={ocupado}
            aoAdicionarRefeicao={(produtoId, proteinas) => executar(() => vendaService.adicionarRefeicao(venda.id, produtoId, proteinas), 'Refeição adicionada.')}
            aoAdicionarBebida={(produtoId) => executar(() => vendaService.adicionarBebida(venda.id, produtoId), 'Bebida adicionada.')}
            aoRemover={(item) => setModal({ tipo: 'remover', item })}
            aoVincularCliente={() => setModal({ tipo: 'cliente' })}
            aoReceber={receber}
            aoReabrir={() => executar(() => vendaService.reabrir(venda.id), 'Atendimento reaberto.')}
            aoPagar={() => setModal({ tipo: 'pagamento', forma: null })}
            aoCancelar={() => setModal({ tipo: 'cancelar' })}
          />
        ) : (
          <section className="cartao atend-principal">
            <Vazio texto="Selecione um atendimento ao lado ou clique em “＋ Novo atendimento” (F2)." />
          </section>
        )}
      </div>
      <div className="atalhos" aria-label="Atalhos de teclado">
        <span><kbd>F2</kbd>novo atendimento</span>
        <span><kbd>Enter</kbd>receber / pagar</span>
        <span><kbd>1</kbd>–<kbd>4</kbd>forma de pagamento</span>
        <span><kbd>Esc</kbd>fechar janela</span>
      </div>

      {modal?.tipo === 'novo' && (
        <ModalNovoAtendimento
          fichaObrigatoria={config.fichaObrigatoria}
          aoFechar={() => setModal(null)}
          aoConfirmar={async (ficha) => {
            const nova = await vendaService.abrir({ ficha })
            setModal(null)
            aplicar(nova, `Atendimento ${nova.numeroFormatado} aberto. Boa venda! 🔥`)
          }}
        />
      )}

      {modal?.tipo === 'cliente' && venda && (
        <ModalVincularCliente
          aoFechar={() => setModal(null)}
          aoEscolher={async (clienteId) => {
            const v = await vendaService.vincularCliente(venda.id, clienteId)
            setModal(null)
            aplicar(v, 'Cliente atualizado.')
          }}
        />
      )}

      {modal?.tipo === 'pagamento' && venda && (
        <ModalPagamento
          venda={venda}
          formaInicial={modal.forma}
          aoFechar={() => setModal(null)}
          aoPagar={async (forma, valorRecebido) => {
            const v = await vendaService.pagar(venda.id, forma, valorRecebido)
            setModal(null)
            aplicar(v)
            // o aviso de pagamento traz o botao do comprovante em pdf
            mostrarToast(`${v.numeroFormatado} pago: ${formatarMoeda(v.total)}${v.troco ? ` · Troco ${formatarMoeda(v.troco)}` : ''}`, 'sucesso', {
              rotulo: 'Comprovante (PDF)',
              executar: () => vendaService.comprovante(v.id)
                .catch((e) => mostrarToast(mensagemDeErro(e, 'Não foi possível gerar o comprovante.'), 'erro')),
            })
          }}
        />
      )}

      {modal?.tipo === 'remover' && venda && (
        <ModalMotivo
          titulo="Remover item"
          exigeAutorizacao={venda.apresentadaEm !== null}
          resumo={<>
            Será removido <strong>{modal.item.quantidade}× {modal.item.nome}</strong> ({formatarMoeda(modal.item.subtotal)}) do atendimento {venda.numeroFormatado}.
            {filhosDe(modal.item).map((f) => <div key={f.id}>Junto sai: {f.quantidade}× {f.nome} ({formatarMoeda(f.subtotal)}).</div>)}
            {modal.item.categoria === 'Bebida' && <div>A bebida volta para o estoque.</div>}
          </>}
          aoFechar={() => setModal(null)}
          aoConfirmar={async (autorizacao) => {
            const v = await vendaService.removerItem(venda.id, modal.item.id, autorizacao)
            setModal(null)
            aplicar(v, autorizacao.emailAdministrador ? 'Item removido com autorização.' : 'Item removido.')
          }}
        />
      )}

      {modal?.tipo === 'cancelar' && venda && (
        <ModalMotivo
          titulo="Cancelar atendimento"
          // sem itens o cancelamento e livre; com itens, sempre administrador + motivo
          exigeAutorizacao={venda.itens.some((i) => !i.removido)}
          sugestoes={['Cliente desistiu', 'Aberto por engano', 'Erro de lançamento']}
          resumo={<>O atendimento <strong>{venda.numeroFormatado}</strong> ({formatarMoeda(venda.total)}) será cancelado. As bebidas voltam ao estoque.</>}
          textoConfirmar="Cancelar atendimento"
          aoFechar={() => setModal(null)}
          aoConfirmar={async (autorizacao) => {
            const v = await vendaService.cancelar(venda.id, autorizacao)
            setModal(null)
            aplicar(v, `${v.numeroFormatado} cancelado.`)
          }}
        />
      )}
    </div>
  )
}

export default AtendimentoPage
