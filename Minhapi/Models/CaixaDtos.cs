namespace Minhaapi.models;

// ---------- pedidos ----------

public class AbrirCaixaRequest
{
    public decimal SaldoInicial { get; set; }
}

// sangria e suprimento. e-mail e senha do administrador so quando a regra exige.
public class MovimentoCaixaRequest
{
    public decimal Valor { get; set; }
    public string? Motivo { get; set; }
    public string? EmailAdministrador { get; set; }
    public string? SenhaAdministrador { get; set; }
}

public class FecharCaixaRequest
{
    public decimal ValorContado { get; set; }
}

// ---------- respostas ----------

public class MovimentoCaixaResponse
{
    public int Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? Usuario { get; set; }
    public string? AutorizadoPor { get; set; }
    public DateTime CriadoEm { get; set; }
}

// linha da lista do fechamento cego: o que aconteceu, sem valores (regra 28)
public class LancamentoCegoResponse
{
    public string Tipo { get; set; } = string.Empty;   // "venda" ou "estorno"
    public string Numero { get; set; } = string.Empty; // "#012"
    public DateTime Hora { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? FormaPagamento { get; set; }
}

// situacao do caixa para quem esta operando: nada que revele o total esperado da gaveta.
public class CaixaAtualResponse
{
    public bool Aberto { get; set; }
    public int? Id { get; set; }
    public DateOnly? DataOperacional { get; set; }
    public string? AbertoPor { get; set; }
    public DateTime? AbertoEm { get; set; }
    public decimal? SaldoInicial { get; set; }        // quem abriu contou esse valor, nao e segredo
    public decimal TotalSangrias { get; set; }
    public decimal LimiteSangria { get; set; }
    public bool SuprimentoExigeSenha { get; set; }
    public int AtendimentosAbertos { get; set; }
    public List<MovimentoCaixaResponse> Movimentos { get; set; } = new();
    public List<LancamentoCegoResponse> Lancamentos { get; set; } = new();
}

// regra 29: esperado em dinheiro = saldo inicial + vendas em dinheiro + suprimentos − sangrias − estornos em dinheiro
public class ComposicaoEsperado
{
    public decimal SaldoInicial { get; set; }
    public decimal VendasDinheiro { get; set; }
    public decimal Suprimentos { get; set; }
    public decimal Sangrias { get; set; }
    public decimal EstornosDinheiro { get; set; }
    public decimal Esperado => SaldoInicial + VendasDinheiro + Suprimentos - Sangrias - EstornosDinheiro;
}

// caixa com valores: resultado do fechamento, historico e painel (administrador)
public class CaixaResponse
{
    public int Id { get; set; }
    public DateOnly DataOperacional { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal SaldoInicial { get; set; }
    public string? AbertoPor { get; set; }
    public DateTime AbertoEm { get; set; }
    public string? FechadoPor { get; set; }
    public DateTime? FechadoEm { get; set; }
    public decimal? ValorContado { get; set; }
    public decimal? ValorEsperado { get; set; }     // gravado no fechamento (congelado)
    public decimal? Diferenca { get; set; }
    public ComposicaoEsperado Composicao { get; set; } = new();
    public int VendasPagas { get; set; }
    public decimal FaturamentoTotal { get; set; }   // todas as formas (informativo)
    public List<MovimentoCaixaResponse> Movimentos { get; set; } = new();
}
