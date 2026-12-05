import { useEffect, useState, type FormEvent } from 'react'
import CabecalhoPagina from '../components/comum/CabecalhoPagina'
import { Carregando, ErroEstado, Vazio } from '../components/comum/Estados'
import ModalMovimentoCaixa from '../components/caixa/ModalMovimentoCaixa'
import ModalFecharCaixa from '../components/caixa/ModalFecharCaixa'
import TabelaMovimentos from '../components/caixa/TabelaMovimentos'
import HistoricoCaixas from '../components/caixa/HistoricoCaixas'
import { caixaService } from '../services/caixaService'
import { useAuth } from '../context/AuthContext'
import { useToast } from '../context/ToastContext'
import { mensagemDeErro } from '../utils/erros'
import { formatarData, formatarHora, formatarMoeda, lerValor } from '../utils/formatadores'
import { rotuloForma } from '../types/Venda'
import type { CaixaAtual } from '../types/Caixa'
import '../styles/caixa.css'

type ModalAberto = 'Sangria' | 'Suprimento' | 'fechar' | null

// Caixa do dia (os dois perfis). O operador NÃO vê o total esperado da gaveta (fechamento cego).
function CaixaPage() {
  const { isAdmin } = useAuth()
  const mostrarToast = useToast()
  const [caixa, setCaixa] = useState<CaixaAtual | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [recarregar, setRecarregar] = useState(0)
  const [modal, setModal] = useState<ModalAberto>(null)
  const [saldoInicial, setSaldoInicial] = useState('')
  const [erroAbrir, setErroAbrir] = useState<string | null>(null)
  const [abrindo, setAbrindo] = useState(false)

  useEffect(() => {
    let ativo = true
    caixaService.atual()
      .then((c) => { if (ativo) { setCaixa(c); setErro(null) } })
      .catch((e) => { if (ativo) setErro(mensagemDeErro(e, 'Não foi possível carregar o caixa.')) })
    return () => { ativo = false }
  }, [recarregar])

  async function abrir(e: FormEvent) {
    e.preventDefault()
    const valor = lerValor(saldoInicial)
    if (Number.isNaN(valor) || valor < 0) { setErroAbrir('Informe o troco que está na gaveta (0 ou mais, ex.: 100,00).'); return }
    setAbrindo(true)
    setErroAbrir(null)
    try {
      setCaixa(await caixaService.abrir(valor))
      setSaldoInicial('')
      mostrarToast('Caixa aberto. Bom trabalho!')
    } catch (err) {
      setErroAbrir(mensagemDeErro(err))
      setRecarregar((n) => n + 1) // alguém pode ter aberto antes: mostra a situação real
    } finally {
      setAbrindo(false)
    }
  }

  const cabecalho = <CabecalhoPagina titulo="Caixa" subtitulo="Abertura, sangria, suprimento e fechamento do dia" />
  if (erro && !caixa) return <div className="tela">{cabecalho}<ErroEstado texto={erro} aoTentarDeNovo={() => setRecarregar((n) => n + 1)} /></div>
  if (!caixa) return <div className="tela">{cabecalho}<Carregando texto="Carregando caixa…" /></div>

  return (
    <div className="tela">
      {cabecalho}

      {!caixa.aberto ? (
        <form className="cartao caixa-abrir" onSubmit={abrir} noValidate>
          <h2>🔒 Caixa fechado</h2>
          <p className="suave">Conte o troco que está na gaveta e abra o caixa para começar os atendimentos.</p>
          <div className="campo">
            <label htmlFor="saldoInicial">Saldo inicial (R$) <span className="obrig">*</span></label>
            <input id="saldoInicial" className="input-dinheiro" inputMode="decimal" autoFocus placeholder="0,00"
              value={saldoInicial} onChange={(e) => setSaldoInicial(e.target.value)} />
          </div>
          {erroAbrir && <div className="alerta alerta-erro" role="alert">{erroAbrir}</div>}
          <button type="submit" className="btn btn-primario btn-bloco" disabled={abrindo}>{abrindo ? 'Abrindo…' : 'Abrir caixa'}</button>
        </form>
      ) : (
        <>
          <div className="painel-cards">
            <div className="cartao-stat destaque"><span className="stat-ic">🟢</span><div><span className="stat-label">Caixa aberto</span><strong>{caixa.abertoEm ? formatarHora(caixa.abertoEm) : '—'}</strong><span className="suave" style={{ color: '#FED7AA', fontSize: 13 }}>{caixa.abertoPor} · dia {caixa.dataOperacional && formatarData(caixa.dataOperacional)}</span></div></div>
            <div className="cartao-stat"><span className="stat-ic">💵</span><div><span className="stat-label">Saldo inicial</span><strong>{formatarMoeda(caixa.saldoInicial ?? 0)}</strong></div></div>
            <div className="cartao-stat"><span className="stat-ic">📤</span><div><span className="stat-label">Sangrias</span><strong>{formatarMoeda(caixa.totalSangrias)}</strong><span className="suave" style={{ fontSize: 13 }}>limite sem senha: {formatarMoeda(caixa.limiteSangria)}</span></div></div>
            <div className="cartao-stat"><span className="stat-ic">🔥</span><div><span className="stat-label">Em andamento</span><strong>{caixa.atendimentosAbertos}</strong></div></div>
          </div>

          <div className="caixa-acoes">
            <button type="button" className="btn btn-contorno" onClick={() => setModal('Sangria')}>− Sangria</button>
            <button type="button" className="btn btn-contorno" onClick={() => setModal('Suprimento')}>＋ Suprimento</button>
            <button type="button" className="btn btn-perigo" onClick={() => setModal('fechar')}>Fechar caixa</button>
          </div>

          <div className="caixa-grade">
            <div className="cartao-graf">
              <h3>Sangrias e suprimentos</h3>
              {caixa.movimentos.length
                ? <div className="rolagem"><TabelaMovimentos movimentos={caixa.movimentos} /></div>
                : <Vazio texto="Nenhuma sangria ou suprimento neste caixa." />}
            </div>
            <div className="cartao-graf">
              <h3>Lançamentos do caixa</h3>
              {caixa.lancamentos.length ? (
                <div className="rolagem">
                  <table>
                    <thead><tr><th>Hora</th><th>Nº</th><th>Tipo</th><th>Pagamento</th><th>Status</th></tr></thead>
                    <tbody>
                      {caixa.lancamentos.map((l) => (
                        <tr key={`${l.tipo}-${l.numero}-${l.hora}`}>
                          <td>{formatarHora(l.hora)}</td>
                          <td>{l.numero}</td>
                          <td>{l.tipo}</td>
                          <td>{rotuloForma(l.formaPagamento)}</td>
                          <td><span className={`badge badge-${l.status.toLowerCase()}`}>{l.status}</span></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              ) : <Vazio texto="Nenhuma venda neste caixa ainda." />}
              <p className="suave" style={{ fontSize: 12.5, margin: '10px 0 0' }}>Sem valores: no fechamento cego quem conta a gaveta não sabe o total esperado.</p>
            </div>
          </div>
        </>
      )}

      {isAdmin && <HistoricoCaixas recarregar={recarregar} />}

      {(modal === 'Sangria' || modal === 'Suprimento') && caixa.aberto && (
        <ModalMovimentoCaixa
          tipo={modal}
          caixa={caixa}
          aoFechar={() => setModal(null)}
          aoConfirmar={async (dados) => {
            const atualizado = modal === 'Sangria' ? await caixaService.sangria(dados) : await caixaService.suprimento(dados)
            setCaixa(atualizado)
            setModal(null)
            mostrarToast(modal === 'Sangria' ? 'Sangria registrada.' : 'Suprimento registrado.')
          }}
        />
      )}
      {modal === 'fechar' && caixa.aberto && (
        <ModalFecharCaixa
          caixa={caixa}
          aoFechar={() => { setModal(null); setRecarregar((n) => n + 1) }}
          aoConcluir={() => { setModal(null); setRecarregar((n) => n + 1) }}
        />
      )}
    </div>
  )
}

export default CaixaPage
