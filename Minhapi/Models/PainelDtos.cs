namespace Minhaapi.models;

// Resposta do Painel do Dono (GET /api/painel?periodo=hoje|7|30)
public class PainelResponse
{
    public DateOnly De { get; set; }
    public DateOnly Ate { get; set; }

    // Só vendas PAGAS contam como faturamento (estornada e cancelada ficam de fora)
    public decimal Faturamento { get; set; }
    public int QuantidadeVendas { get; set; }
    public decimal TicketMedio { get; set; }

    public List<QuantidadePorNome> RefeicoesPorTipo { get; set; } = new(); // Refeição no local, Marmita...
    public int ProteinasExtras { get; set; }
    public List<QuantidadePorNome> BebidasPorTipo { get; set; } = new();
    public List<ValorPorForma> FormasPagamento { get; set; } = new();
    public List<ValorPorDia> FaturamentoPorDia { get; set; } = new(); // pelo menos os últimos 7 dias

    public int AtendimentosAbertos { get; set; }
    public List<EstoqueBaixoItem> EstoqueBaixo { get; set; } = new();
    public PerdasDoDia PerdasHoje { get; set; } = new();

    // Caixa aberto agora, com o esperado em dinheiro (o dono vê; o operador não). null = caixa fechado
    public CaixaResponse? SituacaoCaixa { get; set; }
}

public class QuantidadePorNome
{
    public string Nome { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal Valor { get; set; }
}

public class ValorPorForma
{
    public string Forma { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal Valor { get; set; }
}

public class ValorPorDia
{
    public DateOnly Data { get; set; }
    public int Quantidade { get; set; }
    public decimal Valor { get; set; }
}

public class EstoqueBaixoItem
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int Estoque { get; set; }
    public int EstoqueMinimo { get; set; }
}

// "Perdas de hoje": itens removidos (antes/depois do Receber), cancelamentos e estornos
public class PerdasDoDia
{
    public decimal Total { get; set; }
    public List<PerdaPorOperador> PorOperador { get; set; } = new();
    public List<Ocorrencia> Ocorrencias { get; set; } = new();
}

public class PerdaPorOperador
{
    public string Operador { get; set; } = string.Empty;
    public int ItensRemovidosAntes { get; set; }   // antes do Receber (livre)
    public int ItensRemovidosDepois { get; set; }  // depois do Receber (com autorização)
    public int Cancelamentos { get; set; }
    public int Estornos { get; set; }
    public decimal Valor { get; set; }
}

public class Ocorrencia
{
    public DateTime Hora { get; set; }
    public string Operador { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty; // "Item removido", "Cancelamento", "Estorno"
    public string Descricao { get; set; } = string.Empty;
    public bool AposReceber { get; set; }
    public string? Motivo { get; set; }
    public string? AutorizadoPor { get; set; }
    public decimal Valor { get; set; }
}
