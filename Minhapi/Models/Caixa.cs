namespace Minhaapi.models;

public static class StatusCaixa
{
    public const string Aberto = "Aberto";
    public const string Fechado = "Fechado";
}

public static class TiposMovimentoCaixa
{
    public const string Sangria = "Sangria";       // dinheiro que sai da gaveta (ex.: levar ao cofre)
    public const string Suprimento = "Suprimento"; // dinheiro que entra na gaveta (ex.: mais troco)
}

// o caixa (a gaveta) de um turno. so pode existir um aberto por vez (secao 4.5).
// o dia operacional e a data da abertura: um caixa que passa da meia-noite continua no mesmo dia.
public class Caixa
{
    public int Id { get; set; }
    public DateOnly DataOperacional { get; set; }
    public string Status { get; set; } = StatusCaixa.Aberto;
    public decimal SaldoInicial { get; set; }          // troco colocado na gaveta na abertura
    public int AbertoPorId { get; set; }
    public DateTime AbertoEm { get; set; }

    // preenchidos no fechamento e nunca recalculados ("congelados")
    public int? FechadoPorId { get; set; }
    public DateTime? FechadoEm { get; set; }
    public decimal? ValorContado { get; set; }
    public decimal? ValorEsperado { get; set; }
    public decimal? Diferenca { get; set; }            // contado − esperado (negativo = faltou dinheiro)
}

public class MovimentoCaixa
{
    public int Id { get; set; }
    public int CaixaId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public int? AutorizadoPorId { get; set; }          // preenchido quando precisou do administrador
    public DateTime CriadoEm { get; set; }
}
