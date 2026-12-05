import { useEffect, useState } from 'react'
import Modal from '../comum/Modal'
import ResumoCaixa from './ResumoCaixa'
import { Carregando, ErroEstado, Vazio } from '../comum/Estados'
import { caixaService } from '../../services/caixaService'
import { mensagemDeErro } from '../../utils/erros'
import { formatarData, formatarHora, formatarMoeda, hojeIso } from '../../utils/formatadores'
import type { Caixa } from '../../types/Caixa'

// Só Administrador: caixas do período com esperado, contado e diferença
function HistoricoCaixas({ recarregar }: { recarregar: number }) {
  const [de, setDe] = useState(hojeIso(-29))
  const [ate, setAte] = useState(hojeIso())
  const [caixas, setCaixas] = useState<Caixa[] | null>(null)
  const [erro, setErro] = useState<string | null>(null)
  const [tentar, setTentar] = useState(0)
  const [aberto, setAberto] = useState<Caixa | null>(null)

  useEffect(() => {
    let ativo = true
    caixaService.listar(de, ate)
      .then((lista) => { if (ativo) { setCaixas(lista); setErro(null) } })
      .catch((e) => { if (ativo) { setCaixas(null); setErro(mensagemDeErro(e, 'Não foi possível carregar o histórico.')) } })
    return () => { ativo = false }
  }, [de, ate, recarregar, tentar])

  let conteudo
  if (erro) conteudo = <ErroEstado texto={erro} aoTentarDeNovo={() => setTentar((n) => n + 1)} />
  else if (!caixas) conteudo = <Carregando texto="Carregando caixas…" />
  else if (caixas.length === 0) conteudo = <Vazio texto="Nenhum caixa no período." />
  else conteudo = (
    <div className="rolagem" style={{ maxHeight: 420, overflow: 'auto' }}>
      <table>
        <thead>
          <tr><th>Dia</th><th>Aberto</th><th>Fechado</th><th className="num">Saldo inicial</th><th className="num">Esperado</th><th className="num">Contado</th><th className="num">Diferença</th><th>Status</th></tr>
        </thead>
        <tbody>
          {caixas.map((c) => (
            <tr key={c.id} className="sel" tabIndex={0} onClick={() => setAberto(c)}
              onKeyDown={(e) => { if (e.key === 'Enter') setAberto(c) }}>
              <td>{formatarData(c.dataOperacional)}</td>
              <td>{formatarHora(c.abertoEm)} · {c.abertoPor ?? '—'}</td>
              <td>{c.fechadoEm ? `${formatarHora(c.fechadoEm)} · ${c.fechadoPor ?? '—'}` : '—'}</td>
              <td className="num">{formatarMoeda(c.saldoInicial)}</td>
              <td className="num">{c.valorEsperado !== null ? formatarMoeda(c.valorEsperado) : '—'}</td>
              <td className="num">{c.valorContado !== null ? formatarMoeda(c.valorContado) : '—'}</td>
              <td className={`num ${c.diferenca === null || Math.abs(c.diferenca) < 0.005 ? '' : c.diferenca < 0 ? 'valor-neg' : 'texto-ambar'}`}>
                {c.diferenca !== null ? formatarMoeda(c.diferenca) : '—'}
              </td>
              <td><span className={`badge ${c.status === 'Aberto' ? 'badge-paga' : 'badge-aberta'}`}>{c.status}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )

  return (
    <>
      <h2 className="secao-titulo" style={{ marginTop: 22 }}>Histórico de caixas</h2>
      <div className="filtros cartao">
        <label className="suave" htmlFor="cxDe">De</label>
        <input id="cxDe" type="date" value={de} max={ate} onChange={(e) => e.target.value && setDe(e.target.value)} />
        <label className="suave" htmlFor="cxAte">até</label>
        <input id="cxAte" type="date" value={ate} min={de} onChange={(e) => e.target.value && setAte(e.target.value)} />
      </div>
      <div className="cartao tabela-cartao">{conteudo}</div>

      {aberto && (
        <Modal titulo={`Caixa de ${formatarData(aberto.dataOperacional)}`} subtitulo={aberto.status === 'Aberto' ? 'Ainda aberto: valores parciais' : 'Fechado'} aoFechar={() => setAberto(null)}>
          <ResumoCaixa caixa={aberto} />
        </Modal>
      )}
    </>
  )
}

export default HistoricoCaixas
