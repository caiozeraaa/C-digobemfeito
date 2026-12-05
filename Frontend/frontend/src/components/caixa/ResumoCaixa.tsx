import { formatarDataHora, formatarMoeda } from '../../utils/formatadores'
import type { Caixa } from '../../types/Caixa'
import TabelaMovimentos from './TabelaMovimentos'

// Diferença = contado − esperado. Zero: bateu; negativa: faltou dinheiro; positiva: sobrou.
function classeDiferenca(d: number) {
  if (Math.abs(d) < 0.005) return 'dif-ok'
  return d < 0 ? 'dif-falta' : 'dif-sobra'
}
function textoDiferenca(d: number) {
  if (Math.abs(d) < 0.005) return 'Bateu'
  return d < 0 ? 'Faltou' : 'Sobrou'
}

// Mostra um caixa com valores (resultado do fechamento e detalhe do histórico)
function ResumoCaixa({ caixa }: { caixa: Caixa }) {
  const c = caixa.composicao
  return (
    <>
      {caixa.valorContado !== null && caixa.valorEsperado !== null && caixa.diferenca !== null && (
        <div className="resultado-caixa">
          <div><span className="stat-label">Contado</span><strong>{formatarMoeda(caixa.valorContado)}</strong></div>
          <div><span className="stat-label">Esperado</span><strong>{formatarMoeda(caixa.valorEsperado)}</strong></div>
          <div className={classeDiferenca(caixa.diferenca)}>
            <span className="stat-label">{textoDiferenca(caixa.diferenca)}</span>
            <strong>{formatarMoeda(Math.abs(caixa.diferenca))}</strong>
          </div>
        </div>
      )}

      <div className="secao-titulo">Como o esperado em dinheiro foi calculado</div>
      <ul className="composicao">
        <li><span>Saldo inicial (troco)</span><span>{formatarMoeda(c.saldoInicial)}</span></li>
        <li><span>+ Vendas em dinheiro</span><span>{formatarMoeda(c.vendasDinheiro)}</span></li>
        <li><span>+ Suprimentos</span><span>{formatarMoeda(c.suprimentos)}</span></li>
        <li><span>− Sangrias</span><span>{formatarMoeda(c.sangrias)}</span></li>
        <li><span>− Estornos em dinheiro</span><span>{formatarMoeda(c.estornosDinheiro)}</span></li>
        <li className="total"><span>= Esperado na gaveta</span><span>{formatarMoeda(caixa.valorEsperado ?? c.esperado)}</span></li>
      </ul>

      <p className="suave" style={{ fontSize: 13.5 }}>
        Aberto por {caixa.abertoPor ?? '—'} em {formatarDataHora(caixa.abertoEm)}
        {caixa.fechadoEm && <> · fechado por {caixa.fechadoPor ?? '—'} em {formatarDataHora(caixa.fechadoEm)}</>}
        <br />{caixa.vendasPagas} venda(s) paga(s) · faturamento em todas as formas: {formatarMoeda(caixa.faturamentoTotal)}
      </p>

      {caixa.movimentos.length > 0 && (
        <>
          <div className="secao-titulo">Sangrias e suprimentos</div>
          <TabelaMovimentos movimentos={caixa.movimentos} />
        </>
      )}
    </>
  )
}

export default ResumoCaixa
