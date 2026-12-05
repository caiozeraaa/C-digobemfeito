import { useEffect, useRef, useState, type FormEvent } from 'react'
import Modal from '../comum/Modal'
import { produtoService } from '../../services/produtoService'
import { useToast } from '../../context/ToastContext'
import { mensagemDeErro } from '../../utils/erros'
import { urlDaFoto } from '../../utils/fotos'
import type { Categoria, Produto, ProdutoRequest } from '../../types/Produto'

interface Props {
  produto: Produto | null // null = novo produto
  categoriaInicial: Categoria
  aoFechar: () => void
  aoSalvar: () => void
}

type Erros = Partial<Record<'nome' | 'preco' | 'proteinasIncluidas' | 'estoque' | 'estoqueMinimo' | 'foto', string>>

const TIPOS_FOTO = ['image/jpeg', 'image/png', 'image/webp']
const TAMANHO_MAX_FOTO = 5 * 1024 * 1024 // 5 MB, o mesmo limite do backend

// Texto do campo → número inteiro ≥ 0, ou null se inválido
function inteiroValido(texto: string): number | null {
  if (texto.trim() === '') return null
  const n = Number(texto)
  return Number.isInteger(n) && n >= 0 ? n : null
}

function ModalProduto({ produto, categoriaInicial, aoFechar, aoSalvar }: Props) {
  const mostrarToast = useToast()
  const [nome, setNome] = useState(produto?.nome ?? '')
  const [categoria, setCategoria] = useState<Categoria>(produto?.categoria ?? categoriaInicial)
  const [preco, setPreco] = useState(produto ? String(produto.preco) : '')
  const [proteinas, setProteinas] = useState(String(produto?.proteinasIncluidas ?? 3))
  const [estoque, setEstoque] = useState(produto?.estoque != null ? String(produto.estoque) : '')
  // Bebida já cadastrada: o estoque só muda pela tela Estoque (cada mudança fica no histórico)
  const estoqueTravado = produto?.categoria === 'Bebida'
  const [estoqueMinimo, setEstoqueMinimo] = useState(produto?.estoqueMinimo != null ? String(produto.estoqueMinimo) : '')
  const [erros, setErros] = useState<Erros>({})
  const [salvando, setSalvando] = useState(false)

  // Foto: o arquivo escolhido só é enviado quando o usuário clica em Salvar
  const [fotoNova, setFotoNova] = useState<File | null>(null)
  const [removerFoto, setRemoverFoto] = useState(false)
  const [previa, setPrevia] = useState<string | null>(urlDaFoto(produto?.fotoUrl))
  const urlTemporaria = useRef<string | null>(null)

  // Libera da memória a prévia local quando o modal fecha
  useEffect(() => () => { if (urlTemporaria.current) URL.revokeObjectURL(urlTemporaria.current) }, [])

  function escolherFoto(arquivo: File | undefined) {
    if (!arquivo) return
    // Mesma conferência do backend, só para avisar antes de enviar (quem decide é o servidor)
    if (!TIPOS_FOTO.includes(arquivo.type)) { setErros((e) => ({ ...e, foto: 'Formato não suportado. Use JPG, PNG ou WEBP.' })); return }
    if (arquivo.size > TAMANHO_MAX_FOTO) { setErros((e) => ({ ...e, foto: 'Arquivo muito grande. O limite é 5 MB.' })); return }
    if (urlTemporaria.current) URL.revokeObjectURL(urlTemporaria.current)
    urlTemporaria.current = URL.createObjectURL(arquivo)
    setPrevia(urlTemporaria.current)
    setFotoNova(arquivo)
    setRemoverFoto(false)
    setErros((e) => ({ ...e, foto: undefined }))
  }

  function tirarFoto() {
    setPrevia(null)
    setFotoNova(null)
    setRemoverFoto(true)
  }

  async function salvar(e: FormEvent) {
    e.preventDefault()
    const novosErros: Erros = {}
    const valorPreco = Number(preco.replace(',', '.'))
    if (!nome.trim()) novosErros.nome = 'Informe o nome do produto.'
    if (preco.trim() === '' || Number.isNaN(valorPreco)) novosErros.preco = 'Informe um preço válido.'
    else if (valorPreco < 0) novosErros.preco = 'O preço não pode ser negativo.'
    if (categoria === 'Refeicao' && inteiroValido(proteinas) === null) novosErros.proteinasIncluidas = 'Informe a quantidade (0 ou mais).'
    if (categoria === 'Bebida') {
      if (inteiroValido(estoque) === null) novosErros.estoque = 'Informe um número inteiro maior ou igual a zero.'
      if (inteiroValido(estoqueMinimo) === null) novosErros.estoqueMinimo = 'Informe um número inteiro maior ou igual a zero.'
    }
    setErros(novosErros)
    if (Object.keys(novosErros).length > 0) return

    // Só vão os campos da categoria; o backend zera os outros
    const dados: ProdutoRequest = {
      nome: nome.trim(),
      categoria,
      preco: Math.round(valorPreco * 100) / 100,
      proteinasIncluidas: categoria === 'Refeicao' ? inteiroValido(proteinas) : null,
      estoque: categoria === 'Bebida' ? inteiroValido(estoque) : null,
      estoqueMinimo: categoria === 'Bebida' ? inteiroValido(estoqueMinimo) : null,
    }

    setSalvando(true)
    let salvo: Produto
    try {
      salvo = produto ? await produtoService.atualizar(produto.id, dados) : await produtoService.criar(dados)
    } catch (erro) {
      mostrarToast(mensagemDeErro(erro), 'erro')
      setSalvando(false)
      return
    }

    // A foto vai numa segunda requisição (multipart), depois que o produto existe
    try {
      if (fotoNova) await produtoService.enviarFoto(salvo.id, fotoNova)
      else if (removerFoto && produto?.fotoUrl) await produtoService.removerFoto(salvo.id)
      mostrarToast(produto ? 'Produto atualizado.' : 'Produto criado.')
    } catch (erro) {
      mostrarToast(`Produto salvo, mas a foto não foi atualizada: ${mensagemDeErro(erro)}`, 'alerta')
    }
    aoSalvar()
  }

  return (
    <Modal
      titulo={produto ? 'Editar produto' : 'Novo produto'}
      subtitulo={produto ? 'As alterações valem imediatamente no atendimento.' : 'O produto nasce ativo.'}
      aoFechar={aoFechar}
    >
      <form onSubmit={salvar} noValidate>
        <div className="campo">
          <label htmlFor="prodNome">Nome <span className="obrig">*</span></label>
          <input id="prodNome" value={nome} onChange={(e) => setNome(e.target.value)} maxLength={100} autoFocus placeholder="Ex.: Refrigerante lata" />
          {erros.nome && <div className="erro-campo">{erros.nome}</div>}
        </div>

        <div className="linha-2">
          <div className="campo">
            <label htmlFor="prodCategoria">Categoria</label>
            <select id="prodCategoria" value={categoria} onChange={(e) => setCategoria(e.target.value as Categoria)}>
              <option value="Refeicao">Refeição</option>
              <option value="Proteina">Proteína</option>
              <option value="Bebida">Bebida</option>
            </select>
          </div>
          <div className="campo">
            <label htmlFor="prodPreco">Preço (R$) <span className="obrig">*</span></label>
            <input id="prodPreco" type="number" step="0.01" min="0" value={preco} onChange={(e) => setPreco(e.target.value)} placeholder="0,00" />
            {erros.preco && <div className="erro-campo">{erros.preco}</div>}
          </div>
        </div>

        {categoria === 'Proteina' && (
          <p className="suave" style={{ marginTop: 0, fontSize: 13 }}>
            Só pode haver <strong>um</strong> produto ativo nesta categoria: a “Proteína extra”, cobrada a cada proteína além das incluídas na refeição.
          </p>
        )}

        {categoria === 'Refeicao' && (
          <div className="campo">
            <label htmlFor="prodProteinas">Proteínas incluídas</label>
            <input id="prodProteinas" type="number" step="1" min="0" value={proteinas} onChange={(e) => setProteinas(e.target.value)} />
            {erros.proteinasIncluidas && <div className="erro-campo">{erros.proteinasIncluidas}</div>}
          </div>
        )}

        {categoria === 'Bebida' && (
          <div className="linha-2">
            <div className="campo">
              <label htmlFor="prodEstoque">{estoqueTravado ? 'Estoque atual' : 'Estoque inicial'}</label>
              <input id="prodEstoque" type="number" step="1" min="0" value={estoque} disabled={estoqueTravado}
                onChange={(e) => setEstoque(e.target.value)} />
              {estoqueTravado
                ? <div className="suave" style={{ fontSize: 12.5, marginTop: 4 }}>Para mudar, use a tela Estoque (entrada, saída ou ajuste).</div>
                : erros.estoque && <div className="erro-campo">{erros.estoque}</div>}
            </div>
            <div className="campo">
              <label htmlFor="prodMinimo">Estoque mínimo</label>
              <input id="prodMinimo" type="number" step="1" min="0" value={estoqueMinimo} onChange={(e) => setEstoqueMinimo(e.target.value)} />
              {erros.estoqueMinimo && <div className="erro-campo">{erros.estoqueMinimo}</div>}
            </div>
          </div>
        )}

        <div className="campo">
          <label>Foto</label>
          <div className="foto-editor">
            <div className="foto-prev">
              {previa ? <img src={previa} alt="Pré-visualização" /> : <span className="suave">Sem foto</span>}
            </div>
            <div className="foto-acoes">
              <label className="btn btn-contorno compacto">
                {previa ? 'Trocar foto' : 'Enviar foto'}
                <input
                  type="file"
                  accept="image/jpeg,image/png,image/webp"
                  style={{ display: 'none' }}
                  onChange={(e) => { escolherFoto(e.target.files?.[0]); e.target.value = '' }}
                />
              </label>
              {previa && <button type="button" className="btn btn-fantasma compacto" onClick={tirarFoto}>Remover</button>}
              <span className="suave" style={{ fontSize: 12 }}>JPG, PNG ou WEBP · até 5 MB</span>
              {erros.foto && <div className="erro-campo">{erros.foto}</div>}
            </div>
          </div>
        </div>

        <div className="modal-botoes">
          <button type="button" className="btn btn-contorno" onClick={aoFechar}>Cancelar</button>
          <button type="submit" className="btn btn-primario" disabled={salvando}>{salvando ? 'Salvando…' : 'Salvar'}</button>
        </div>
      </form>
    </Modal>
  )
}

export default ModalProduto
