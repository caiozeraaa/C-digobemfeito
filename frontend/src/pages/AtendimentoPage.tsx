// Tela provisória: o atendimento (comandas) é construído na tarefa do atendimento.
function AtendimentoPage() {
  return (
    <div className="tela">
      <header className="cabecalho-pagina">
        <div>
          <h1>Atendimento</h1>
          <p className="suave">Comandas abertas do dia</p>
        </div>
      </header>
      <div className="cartao estado estado-vazio">
        <span className="estado-ic" aria-hidden="true">🔥</span>
        <span>A tela de atendimento está em construção.</span>
      </div>
    </div>
  )
}

export default AtendimentoPage
