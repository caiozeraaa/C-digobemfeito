namespace Minhaapi.models;

// Status do atendimento (texto no banco, fácil de ler).
// Fluxo: Aberta → (Receber) → Apresentada → Paga.  Apresentada pode Reabrir (volta a Aberta).
// Saídas sem pagamento: Cancelada. Depois de paga: Estornada.
public static class StatusVenda
{
    public const string Aberta = "Aberta";
    public const string Apresentada = "Apresentada";
    public const string Paga = "Paga";
    public const string Cancelada = "Cancelada";
    public const string Estornada = "Estornada";

    public static readonly string[] Todos = { Aberta, Apresentada, Paga, Cancelada, Estornada };
}

public static class FormasPagamento
{
    public const string Dinheiro = "Dinheiro";
    public const string Pix = "Pix";
    public const string Debito = "Debito";
    public const string Credito = "Credito";

    public static readonly string[] Todas = { Dinheiro, Pix, Debito, Credito };

    // Como mostrar para pessoas (o banco guarda sem acento)
    public static string? Rotulo(string? forma) => forma switch
    {
        Debito => "Débito",
        Credito => "Crédito",
        _ => forma,
    };
}

// Um atendimento (a "comanda"). Pode ter várias refeições e bebidas, ou só bebidas.
public class Venda
{
    public int Id { get; set; }

    // Número do dia (#001, #002...). Único junto com a data: amanhã recomeça do 1.
    public int Numero { get; set; }
    public DateOnly DataOperacional { get; set; }

    // Ficha física entregue ao cliente (opcional, a não ser que a configuração exija)
    public int? Ficha { get; set; }

    public int? ClienteId { get; set; } // null = Balcão
    public Cliente? Cliente { get; set; }
    public int UsuarioId { get; set; }  // quem abriu o atendimento
    public int? CaixaId { get; set; }   // o caixa aberto quando o atendimento começou (seção 4.5)

    public string Status { get; set; } = StatusVenda.Aberta;

    // Calculado SEMPRE no servidor: soma dos itens não removidos
    public decimal Total { get; set; }

    public string? FormaPagamento { get; set; }
    public decimal? ValorRecebido { get; set; } // só em dinheiro
    public decimal? Troco { get; set; }         // só em dinheiro

    public DateTime AbertaEm { get; set; }
    // Primeiro "Receber". Não é apagado ao reabrir: depois dele, reduzir exige autorização.
    public DateTime? ApresentadaEm { get; set; }
    public DateTime? PagaEm { get; set; }
    public int? PagaPorId { get; set; }

    public DateTime? CanceladaEm { get; set; }
    public int? CanceladaPorId { get; set; }
    public int? CancelamentoAutorizadoPorId { get; set; }
    public string? MotivoCancelamento { get; set; }

    public List<ItemVenda> Itens { get; set; } = new();
}

// Um item lançado no atendimento. Nunca é apagado: a remoção só marca Removido = true.
public class ItemVenda
{
    public int Id { get; set; }
    public int VendaId { get; set; }
    public int ProdutoId { get; set; }

    // A "Proteína extra" aponta para a refeição a que pertence
    public int? ItemPaiId { get; set; }

    // Cópias do produto NO MOMENTO da venda: mudar o preço amanhã não altera vendas antigas
    public string Categoria { get; set; } = string.Empty;
    public string NomeProduto { get; set; } = string.Empty;
    public decimal PrecoUnitario { get; set; }

    public int Quantidade { get; set; }
    public int? Proteinas { get; set; } // só na refeição: quantas proteínas o cliente pegou
    public decimal Subtotal { get; set; }

    public DateTime LancadoEm { get; set; }
    public int LancadoPorId { get; set; }

    public bool Removido { get; set; }
    public DateTime? RemovidoEm { get; set; }
    public int? RemovidoPorId { get; set; }
    public int? RemocaoAutorizadaPorId { get; set; }
    public string? MotivoRemocao { get; set; }
    public bool RemovidoAposReceber { get; set; } // entra nas "Perdas de hoje" do painel
}

// Estorno: registro separado, sempre da venda inteira e no máximo um por venda.
public class Estorno
{
    public int Id { get; set; }
    public int VendaId { get; set; }
    public decimal Valor { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public bool DevolveuEstoque { get; set; }
    public int SolicitadoPorId { get; set; }
    public int AutorizadoPorId { get; set; }
    public int? CaixaId { get; set; }   // o caixa de onde o dinheiro saiu (entra no esperado do fechamento)
    public DateTime CriadoEm { get; set; }
}
