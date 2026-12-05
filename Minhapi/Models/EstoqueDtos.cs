namespace Minhaapi.models;

// Movimentação manual (só Administrador).
// Entrada e Saída: Quantidade = quantas unidades entraram/saíram.
// Ajuste: Quantidade = o estoque CONTADO (o sistema calcula a diferença).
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
    public string? Venda { get; set; }   // "#012 de 05/12" nas movimentações automáticas
    public DateTime CriadoEm { get; set; }
}
