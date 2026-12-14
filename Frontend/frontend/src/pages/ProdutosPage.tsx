import { useEffect, useState } from 'react'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import MenuExportar from '../components/comum/MenuExportar'
import { Carregando, ErroEstado, Vazio } from '../components/comum/Estados'
import ModalConfirmar from '../components/comum/ModalConfirmar'
import ModalProduto from '../components/produtos/ModalProduto'
import { produtoService } from '../services/produtoService'
import { useToast } from '../context/ToastContext'
import { mensagemDeErro } from '../utils/erros'
import { formatarMoeda } from '../utils/formatadores'
import { urlDaFoto } from '../utils/fotos'
import type { Categoria, Produto } from '../types/Produto'
import '../styles/produtos.css'

const ABAS: { categoria: Categoria; rotulo: string; emoji: string }[] = [
  { categoria: 'Refeicao', rotulo: 'Refeições', emoji: '🍽️' },
  { categoria: 'Proteina', rotulo: 'Proteínas', emoji: '🥩' },
  { categoria: 'Bebida', rotulo: 'Bebidas', emoji: '🥤' },
]

// modal aberto no momento (so um por vez)
type ModalAberto =
  | { tipo: 'form'; produto: Produto | null }
  | { tipo: 'ativo'; produto: Produto }
  | null

// tela so do administrador (a rota e a api conferem o perfil)
function ProdutosPage() {
  const mostrarToast = useToast()
  const [produtos, setProdutos] = useState<Produto[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0) // muda para buscar a lista de novo
  const [aba, setAba] = useState<Categoria>('Refeicao')
  const [modal, setModal] = useState<ModalAberto>(null)

  useEffect(() => {
    let ativo = true // ignora a resposta se a tela ja foi fechada
    produtoService.listar()
      .then((lista) => { if (ativo) { setProdutos(lista); setErro(null) } })
      .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível carregar os produtos.')) })
    return () => { ativo = false }
  }, [recarregar])

  const atualizarLista = () => setRecarregar((n) => n + 1)

  function tentarDeNovo() {
    setErro(null)
    setProdutos(null)
    atualizarLista()
  }

  async function alternarAtivo(p: Produto) {
    try {
      const atualizado = await produtoService.alterarAtivo(p.id, !p.ativo)
      mostrarToast(atualizado.ativo ? `${p.nome} reativado.` : `${p.nome} desativado.`, 'info')
      setModal(null)
      atualizarLista()
    } catch (e) {
      mostrarToast(mensagemDeErro(e), 'erro')
    }
  }

  const abaAtual = ABAS.find((a) => a.categoria === aba)!
  const daAba = produtos?.filter((p) => p.categoria === aba) ?? []

  let conteudo
  if (erro) conteudo = <ErroEstado texto={erro} aoTentarDeNovo={tentarDeNovo} />
  else if (!produtos) conteudo = <Carregando texto="Carregando produtos…" />
  else if (daAba.length === 0) conteudo = <Vazio texto="Nenhum produto nesta categoria." />
  else conteudo = (
    <div className="grade-produtos">
      {daAba.map((p) => {
        const foto = urlDaFoto(p.fotoUrl)
        const estoqueBaixo = p.categoria === 'Bebida' && (p.estoque ?? 0) <= (p.estoqueMinimo ?? 0)
        return (
          <div key={p.id} className={`cartao-produto${p.ativo ? '' : ' inativo'}`}>
            <div className="produto-foto">
              {foto ? <img src={foto} alt="" /> : <span aria-hidden="true">{abaAtual.emoji}</span>}
            </div>
            <div className="produto-info">
              <div className="produto-nome">{p.nome}</div>
              <div className="produto-preco">{formatarMoeda(p.preco)}</div>
              {p.categoria === 'Refeicao' && <div className="suave produto-detalhe">Inclui {p.proteinasIncluidas} proteínas</div>}
              {p.categoria === 'Proteina' && <div className="suave produto-detalhe">Cobrada por proteína além das incluídas</div>}
              {p.categoria === 'Bebida' && (
                <div className={`produto-detalhe ${estoqueBaixo ? 'texto-ambar' : 'suave'}`}>
                  Estoque: {p.estoque}{estoqueBaixo && ` · ⚠ mínimo ${p.estoqueMinimo}`}
                </div>
              )}
              <span className={`badge ${p.ativo ? 'badge-ativo' : 'badge-inativo'}`} style={{ marginTop: 4, alignSelf: 'flex-start' }}>
                {p.ativo ? 'Ativo' : 'Inativo'}
              </span>
            </div>
            <div className="produto-acoes">
              <button type="button" className="btn btn-contorno compacto" onClick={() => setModal({ tipo: 'form', produto: p })}>Editar</button>
              <button type="button" className={`btn ${p.ativo ? 'btn-outlinePerigo' : 'btn-contorno'} compacto`} onClick={() => setModal({ tipo: 'ativo', produto: p })}>
                {p.ativo ? 'Desativar' : 'Reativar'}
              </button>
            </div>
          </div>
        )
      })}
    </div>
  )

  return (
    <div className="tela">
      <CabecalhoPagina
        titulo="Produtos"
        subtitulo="Refeições, proteínas e bebidas. Nada é excluído, apenas desativado."
        acoes={<>
          <MenuExportar desabilitado={produtos?.length === 0} opcoes={[
            { rotulo: 'Excel (.xlsx)', baixar: () => produtoService.exportar('xlsx') },
            { rotulo: 'CSV', baixar: () => produtoService.exportar('csv') },
          ]} />
          <button type="button" className="btn btn-primario" onClick={() => setModal({ tipo: 'form', produto: null })}>＋ Novo produto</button>
        </>}
      />

      <div className="abas" role="tablist">
        {ABAS.map((a) => (
          <button key={a.categoria} type="button" role="tab" aria-selected={aba === a.categoria}
            className={`aba${aba === a.categoria ? ' ativa' : ''}`} onClick={() => setAba(a.categoria)}>
            {a.rotulo}
            {produtos && <span className="aba-contador">{produtos.filter((p) => p.categoria === a.categoria).length}</span>}
          </button>
        ))}
      </div>

      {conteudo}

      {modal?.tipo === 'form' && (
        <ModalProduto
          produto={modal.produto}
          categoriaInicial={aba}
          aoFechar={() => setModal(null)}
          aoSalvar={() => { setModal(null); atualizarLista() }}
        />
      )}

      {modal?.tipo === 'ativo' && (
        <ModalConfirmar
          titulo={modal.produto.ativo ? 'Desativar produto' : 'Reativar produto'}
          perigo={modal.produto.ativo}
          mensagem={modal.produto.ativo
            ? <><strong>{modal.produto.nome}</strong> sairá do atendimento. O produto <strong>não será apagado</strong> e continua nas vendas antigas.</>
            : <><strong>{modal.produto.nome}</strong> voltará a aparecer no atendimento.</>}
          aoConfirmar={() => alternarAtivo(modal.produto)}
          aoFechar={() => setModal(null)}
        />
      )}
    </div>
  )
}

export default ProdutosPage
