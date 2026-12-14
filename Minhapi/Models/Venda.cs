namespace Minhaapi.models;

// status do atendimento (texto no banco, facil de ler).
// fluxo: aberta → (receber) → apresentada → paga.  apresentada pode reabrir (volta a aberta).
// saidas sem pagamento: cancelada. depois de paga: estornada.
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

    // como mostrar para pessoas (o banco guarda sem acento)
    public static string? Rotulo(string? forma) => forma switch
    {
        Debito => "Débito",
        Credito => "Crédito",
        _ => forma,
    };
}

// um atendimento (a "comanda"). pode ter varias refeicoes e bebidas, ou so bebidas.
public class Venda
{
    public int Id { get; set; }

    // numero do dia (#001, #002...). unico junto com a data: amanha recomeca do 1.
    public int Numero { get; set; }
    public DateOnly DataOperacional { get; set; }

    // ficha fisica entregue ao cliente (opcional, a nao ser que a configuracao exija)
    public int? Ficha { get; set; }

    public int? ClienteId { get; set; } // null = balcao
    public Cliente? Cliente { get; set; }
    public int UsuarioId { get; set; }  // quem abriu o atendimento
    public int? CaixaId { get; set; }   // o caixa aberto quando o atendimento comecou (secao 4.5)

    public string Status { get; set; } = StatusVenda.Aberta;

    // calculado sempre no servidor: soma dos itens nao removidos
    public decimal Total { get; set; }

    public string? FormaPagamento { get; set; }
    public decimal? ValorRecebido { get; set; } // so em dinheiro
    public decimal? Troco { get; set; }         // so em dinheiro

    public DateTime AbertaEm { get; set; }
    // primeiro "receber". nao e apagado ao reabrir: depois dele, reduzir exige autorizacao.
    public DateTime? ApresentadaEm { get; set; }
    public DateTime? PagaEm { get; set; }
    public int? PagaPorId { get; set; }

    public DateTime? CanceladaEm { get; set; }
    public int? CanceladaPorId { get; set; }
    public int? CancelamentoAutorizadoPorId { get; set; }
    public string? MotivoCancelamento { get; set; }

    public List<ItemVenda> Itens { get; set; } = new();
}

// um item lancado no atendimento. nunca e apagado: a remocao so marca removido = true.
public class ItemVenda
{
    public int Id { get; set; }
    public int VendaId { get; set; }
    public int ProdutoId { get; set; }

    // a "proteina extra" aponta para a refeicao a que pertence
    public int? ItemPaiId { get; set; }

    // copias do produto no momento da venda: mudar o preco amanha nao altera vendas antigas
    public string Categoria { get; set; } = string.Empty;
    public string NomeProduto { get; set; } = string.Empty;
    public decimal PrecoUnitario { get; set; }

    public int Quantidade { get; set; }
    public int? Proteinas { get; set; } // so na refeicao: quantas proteinas o cliente pegou
    public decimal Subtotal { get; set; }

    public DateTime LancadoEm { get; set; }
    public int LancadoPorId { get; set; }

    public bool Removido { get; set; }
    public DateTime? RemovidoEm { get; set; }
    public int? RemovidoPorId { get; set; }
    public int? RemocaoAutorizadaPorId { get; set; }
    public string? MotivoRemocao { get; set; }
    public bool RemovidoAposReceber { get; set; } // entra nas "perdas de hoje" do painel
}

// estorno: registro separado, sempre da venda inteira e no maximo um por venda.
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
