import { useState } from 'react'
import ItensDaConta from './ItensDaConta'
import { formatarHora, formatarMoeda } from '../../utils/formatadores'
import { urlDaFoto } from '../../utils/fotos'
import type { Produto } from '../../types/Produto'
import type { ItemVenda, Venda } from '../../types/Venda'

interface Props {
  venda: Venda
  produtos: Produto[] // só os ativos
  venderSemEstoque: boolean
  ocupado: boolean
  aoAdicionarRefeicao: (produtoId: number, proteinas: number) => Promise<void>
  aoAdicionarBebida: (produtoId: number) => void
  aoRemover: (item: ItemVenda) => void
  aoVincularCliente: () => void
  aoReceber: () => void
  aoReabrir: () => void
  aoPagar: () => void
  aoCancelar: () => void
}

const MAX_PROTEINAS = 20 // o mesmo limite da API

// A conta do atendimento selecionado: lançar refeição e bebidas, ver itens e fechar.
function PainelConta(props: Props) {
  const { venda, produtos, venderSemEstoque, ocupado } = props
  const refeicoes = produtos.filter((p) => p.categoria === 'Refeicao').sort((a, b) => a.preco - b.preco)
  const bebidas = produtos.filter((p) => p.categoria === 'Bebida')
  const proteinaExtra = produtos.find((p) => p.categoria === 'Proteina')

  const [refeicaoId, setRefeicaoId] = useState<number | null>(null)
  const [contadas, setContadas] = useState<number | null>(null) // null = as incluídas na refeição
  const refeicao = refeicoes.find((r) => r.id === refeicaoId) ?? refeicoes[0] ?? null
  const incluidas = refeicao?.proteinasIncluidas ?? 0
  const proteinas = contadas ?? incluidas
  // Só uma PRÉVIA para o caixa: quem calcula e cobra as extras é a API
  const extrasPrevia = Math.max(0, proteinas - incluidas)

  const aberta = venda.status === 'Aberta'
  const apresentada = venda.status === 'Apresentada'
  const temItens = venda.itens.some((i) => !i.removido)

  async function adicionarRefeicao() {
    if (!refeicao) return
    await props.aoAdicionarRefeicao(refeicao.id, proteinas)
    setContadas(null)
  }

  return (
    <section className="cartao atend-principal">
      <div className="rolagem">
        <header className="conta-cabecalho">
          <h2>
            {venda.numeroFormatado}
            {venda.ficha !== null && <span className="cabecalho-conta-numero">· Ficha {venda.ficha}</span>}
          </h2>
          <div className="conta-meta">
            <button type="button" className="btn-link" onClick={props.aoVincularCliente} disabled={ocupado}>{venda.clienteNome ?? 'Balcão'} ✎</button>
            <span className="suave">· Aberto por {venda.operador ?? '—'} às {formatarHora(venda.abertaEm)}</span>
            <span className={`badge badge-${venda.status.toLowerCase()}`}>{venda.status}</span>
          </div>
        </header>

        {apresentada && <div className="alerta alerta-ambar">⚠️ Conta apresentada: para lançar itens, use Reabrir. Reduções exigem autorização do Administrador.</div>}
        {aberta && venda.apresentadaEm && <div className="alerta alerta-ambar">⚠️ Atendimento reaberto: remover itens ainda exige autorização do Administrador.</div>}

        {aberta && (
          <>
            <div className="bloco">
              <h3>Adicionar refeição</h3>
              <div className="linha-2">
                {refeicoes.map((r) => (
                  <button key={r.id} type="button" className={`opcao-grande${refeicao?.id === r.id ? ' selecionada' : ''}`}
                    onClick={() => { setRefeicaoId(r.id); setContadas(null) }}>
                    <strong>{r.nome}</strong>
                    <span>{formatarMoeda(r.preco)} · inclui {r.proteinasIncluidas} proteínas</span>
                  </button>
                ))}
              </div>

              {refeicao && (
                <div className="contador-proteinas">
                  <div className="contador-linha">
                    <span className="contador-rotulo">Proteínas no prato</span>
                    <div className="contador-botoes">
                      <button type="button" className="btn-contador" aria-label="Diminuir" onClick={() => setContadas(Math.max(0, proteinas - 1))}>−</button>
                      <span className="contador-valor" aria-live="polite">{proteinas}</span>
                      <button type="button" className="btn-contador" aria-label="Aumentar" onClick={() => setContadas(Math.min(MAX_PROTEINAS, proteinas + 1))}>＋</button>
                    </div>
                  </div>
                  <div className="contador-numeros">
                    {[1, 2, 3, 4, 5, 6, 7, 8].map((n) => (
                      <button key={n} type="button" className={`btn-num${proteinas === n ? ' ativo' : ''}`} onClick={() => setContadas(n)}>{n}</button>
                    ))}
                  </div>
                  <div className="contador-resumo">
                    Inclui {incluidas} · No prato {proteinas} · <strong>{extrasPrevia} extra{extrasPrevia === 1 ? '' : 's'}</strong>
                    {extrasPrevia > 0 && proteinaExtra && <span className="suave"> ({formatarMoeda(proteinaExtra.preco)} cada)</span>}
                    {extrasPrevia > 0 && !proteinaExtra && <span className="texto-vermelho"> · sem produto “Proteína extra” ativo</span>}
                  </div>
                  <button type="button" className="btn btn-primario" disabled={ocupado} onClick={adicionarRefeicao}>Adicionar refeição</button>
                </div>
              )}
            </div>

            <div className="bloco">
              <h3>Bebidas</h3>
              <div className="grade-bebidas">
                {bebidas.map((b) => {
                  const estoque = b.estoque ?? 0
                  const esgotada = estoque <= 0
                  const foto = urlDaFoto(b.fotoUrl)
                  return (
                    <button key={b.id} type="button" className={`cartao-bebida${esgotada ? ' sem-estoque' : ''}`}
                      disabled={ocupado || (esgotada && !venderSemEstoque)} onClick={() => props.aoAdicionarBebida(b.id)}>
                      <div className="bebida-foto">{foto ? <img src={foto} alt="" /> : <span aria-hidden="true">🥤</span>}</div>
                      <div className="bebida-nome">{b.nome}</div>
                      <div className="bebida-preco">{formatarMoeda(b.preco)}</div>
                      {esgotada ? <span className="chip-estoque esgotado">Sem estoque</span>
                        : estoque <= (b.estoqueMinimo ?? 0) ? <span className="chip-estoque baixo">⚠ Estoque {estoque}</span>
                        : <span className="chip-estoque ok">Estoque {estoque}</span>}
                    </button>
                  )
                })}
              </div>
            </div>
          </>
        )}

        <div className="bloco" style={{ borderBottom: 'none' }}>
          <h3>Itens da conta</h3>
          <ItensDaConta itens={venda.itens} aoRemover={props.aoRemover} desabilitado={ocupado} />
        </div>
      </div>

      <footer className="conta-rodape">
        <div className="conta-totais">
          <div className="linha-total total"><span>TOTAL</span><span>{formatarMoeda(venda.total)}</span></div>
        </div>
        <div className="conta-acoes">
          {aberta && (
            <button type="button" className="btn btn-primario btn-grande" disabled={ocupado || !temItens} onClick={props.aoReceber} title="Atalho: Enter">Receber</button>
          )}
          {apresentada && (
            <>
              <button type="button" className="btn btn-sucesso btn-grande" disabled={ocupado} onClick={props.aoPagar} title="Atalhos: Enter ou 1 a 4">Pagar</button>
              <button type="button" className="btn btn-contorno" disabled={ocupado} onClick={props.aoReabrir}>Reabrir</button>
            </>
          )}
          <button type="button" className="btn btn-outlinePerigo" disabled={ocupado} onClick={props.aoCancelar}>Cancelar atendimento</button>
        </div>
      </footer>
    </section>
  )
}

export default PainelConta
