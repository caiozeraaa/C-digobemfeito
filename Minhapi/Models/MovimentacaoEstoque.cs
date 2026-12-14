namespace Minhaapi.models;

public static class TiposMovimentacaoEstoque
{
    public const string Entrada = "Entrada";     // chegou mercadoria (manual)
    public const string Saida = "Saida";         // perda, quebra, vencido (manual)
    public const string Ajuste = "Ajuste";       // contagem: o estoque passa a ser o valor contado (manual)
    public const string Venda = "Venda";         // bebida lancada num atendimento (automatica)
    public const string Devolucao = "Devolucao"; // item removido, atendimento cancelado ou estorno (automatica)

    public static readonly string[] Manuais = { Entrada, Saida, Ajuste };
}

// historico de toda mudanca de estoque (regra 23). nada e apagado.
public class MovimentacaoEstoque
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public int Quantidade { get; set; }     // com sinal: +10 entrou, −2 saiu
    public int EstoqueDepois { get; set; }  // como ficou o estoque logo depois (facilita conferir)
    public string? Motivo { get; set; }
    public int UsuarioId { get; set; }
    public int? VendaId { get; set; }       // nas movimentacoes automaticas
    public DateTime CriadoEm { get; set; }
}
