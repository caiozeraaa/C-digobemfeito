namespace Minhaapi.models;

// Números do resumo de vendas de um período (PDF do Administrador e aba "Resumo" do Excel).
// Os totais vêm das MESMAS consultas do Painel, então o PDF e o Painel batem no mesmo período.
public class ResumoVendas
{
    public DateOnly De { get; set; }
    public DateOnly Ate { get; set; }
    public decimal Faturamento { get; set; }
    public int QuantidadeVendas { get; set; }      // só vendas pagas
    public decimal TicketMedio { get; set; }
    public List<ValorPorForma> FormasPagamento { get; set; } = new();
    public List<QuantidadePorNome> Refeicoes { get; set; } = new(); // Refeição no local, Marmita...
    public int ProteinasExtras { get; set; }
    public decimal ValorProteinasExtras { get; set; }
    public List<QuantidadePorNome> Bebidas { get; set; } = new();
    public int Cancelamentos { get; set; }
    public decimal ValorCancelado { get; set; }
    public int Estornos { get; set; }
    public decimal ValorEstornado { get; set; }
    public List<VendaResponse> Vendas { get; set; } = new(); // todas do período, de qualquer status
}
