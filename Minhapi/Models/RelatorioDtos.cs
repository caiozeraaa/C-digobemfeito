namespace Minhaapi.models;

// numeros do resumo de vendas de um periodo (pdf do administrador e aba "resumo" do excel).
// os totais vem das mesmas consultas do painel, entao o pdf e o painel batem no mesmo periodo.
public class ResumoVendas
{
    public DateOnly De { get; set; }
    public DateOnly Ate { get; set; }
    public decimal Faturamento { get; set; }
    public int QuantidadeVendas { get; set; }      // so vendas pagas
    public decimal TicketMedio { get; set; }
    public List<ValorPorForma> FormasPagamento { get; set; } = new();
    public List<QuantidadePorNome> Refeicoes { get; set; } = new(); // refeicao no local, marmita...
    public int ProteinasExtras { get; set; }
    public decimal ValorProteinasExtras { get; set; }
    public List<QuantidadePorNome> Bebidas { get; set; } = new();
    public int Cancelamentos { get; set; }
    public decimal ValorCancelado { get; set; }
    public int Estornos { get; set; }
    public decimal ValorEstornado { get; set; }
    public List<VendaResponse> Vendas { get; set; } = new(); // todas do periodo, de qualquer status
}
