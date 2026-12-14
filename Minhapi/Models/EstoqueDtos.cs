namespace Minhaapi.models;

// movimentacao manual (so administrador).
// entrada e saida: quantidade = quantas unidades entraram/sairam.
// ajuste: quantidade = o estoque contado (o sistema calcula a diferenca).
public class MovimentarEstoqueRequest
{
    public int ProdutoId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public string? Motivo { get; set; }
}

public class MovimentacaoEstoqueResponse
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public string Produto { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public int EstoqueDepois { get; set; }
    public string? Motivo { get; set; }
    public string? Usuario { get; set; }
    public string? Venda { get; set; }   // "#012 de 05/12" nas movimentacoes automaticas
    public DateTime CriadoEm { get; set; }
}
