import { formatarHora, formatarMoeda } from '../../utils/formatadores'
import type { MovimentoCaixa } from '../../types/Caixa'

function TabelaMovimentos({ movimentos }: { movimentos: MovimentoCaixa[] }) {
  return (
    <table>
      <thead>
        <tr><th>Hora</th><th>Tipo</th><th className="num">Valor</th><th>Motivo</th><th>Por</th></tr>
      </thead>
      <tbody>
        {movimentos.map((m) => (
          <tr key={m.id}>
            <td>{formatarHora(m.criadoEm)}</td>
            <td>{m.tipo}</td>
            <td className={`num ${m.tipo === 'Sangria' ? 'valor-neg' : 'valor-pos'}`}>
              {m.tipo === 'Sangria' ? '− ' : '+ '}{formatarMoeda(m.valor)}
            </td>
            <td>{m.motivo}</td>
            <td>
              {m.usuario ?? '—'}
              {m.autorizadoPor && <div className="suave" style={{ fontSize: 12.5 }}>🔒 autorizado por {m.autorizadoPor}</div>}
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

export default TabelaMovimentos
