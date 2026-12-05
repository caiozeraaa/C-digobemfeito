import { Vazio } from '../comum/Estados'
import { formatarHora, formatarMoeda } from '../../utils/formatadores'
import type { Painel } from '../../types/Painel'

// "Perdas de hoje": o que saiu do caixa ou da conta hoje, e quem fez/autorizou.
function PerdasDoDia({ perdas }: { perdas: Painel['perdasHoje'] }) {
  return (
    <div className="cartao perdas">
      <div className="perdas-topo">
        <h3>⚠️ Perdas de hoje</h3>
        <span className="perdas-total">Total: {formatarMoeda(perdas.total)}</span>
      </div>

      {perdas.ocorrencias.length === 0 ? <Vazio texto="Nenhuma perda registrada hoje. 🎉" /> : (
        <>
          <h4>Por operador</h4>
          <div className="rolagem">
            <table>
              <thead>
                <tr>
                  <th>Operador</th>
                  <th className="num">Itens removidos antes do Receber</th>
                  <th className="num">Itens removidos depois do Receber</th>
                  <th className="num">Cancelamentos</th>
                  <th className="num">Estornos</th>
                  <th className="num">Valor</th>
                </tr>
              </thead>
              <tbody>
                {perdas.porOperador.map((o) => (
                  <tr key={o.operador}>
                    <td><strong>{o.operador}</strong></td>
                    <td className="num">{o.itensRemovidosAntes}</td>
                    <td className="num">{o.itensRemovidosDepois}</td>
                    <td className="num">{o.cancelamentos}</td>
                    <td className="num">{o.estornos}</td>
                    <td className="num texto-vermelho">{formatarMoeda(o.valor)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <h4>O que aconteceu</h4>
          <div className="rolagem" style={{ maxHeight: 320 }}>
            <table>
              <thead>
                <tr><th>Hora</th><th>Operador</th><th>O que foi feito</th><th>Momento</th><th>Motivo</th><th>Autorizado por</th><th className="num">Valor</th></tr>
              </thead>
              <tbody>
                {perdas.ocorrencias.map((o, i) => (
                  <tr key={i}>
                    <td>{formatarHora(o.hora)}</td>
                    <td>{o.operador}</td>
                    <td>{o.tipo}: {o.descricao}</td>
                    <td><span className={`etiqueta-momento ${o.aposReceber ? 'depois' : 'antes'}`}>{o.aposReceber ? 'Depois do Receber' : 'Antes do Receber'}</span></td>
                    <td>{o.motivo ?? '—'}</td>
                    <td>{o.autorizadoPor ?? '—'}</td>
                    <td className="num texto-vermelho">{formatarMoeda(o.valor)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </div>
  )
}

export default PerdasDoDia
