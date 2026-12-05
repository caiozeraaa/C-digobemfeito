namespace Minhaapi.models;

// ===== O que o front ENVIA =====
// Repare: nenhum pedido traz preço ou total. O navegador manda só ids, quantidades
// e o dinheiro recebido; todo cálculo de valor é feito no servidor.

public class AbrirVendaRequest
{
    public int? Ficha { get; set; }
    public int? ClienteId { get; set; }
}

public class AdicionarRefeicaoRequest
{
    public int ProdutoId { get; set; }
    public int Proteinas { get; set; } // quantas proteínas o cliente pegou
}

public class AdicionarBebidaRequest
{
    public int ProdutoId { get; set; }
    public int Quantidade { get; set; } = 1;
}

public class VincularClienteRequest
{
    public int? ClienteId { get; set; } // null = voltar para Balcão
}

public class PagarRequest
{
    public string FormaPagamento { get; set; } = string.Empty;
    public decimal? ValorRecebido { get; set; } // obrigatório só em dinheiro
}

// Autorização do Administrador: e-mail e senha conferidos no servidor, na MESMA requisição da ação.
public class AutorizacaoRequest
{
    public string? Motivo { get; set; }
    public string? EmailAdministrador { get; set; }
    public string? SenhaAdministrador { get; set; }
}

public class EstornarRequest : AutorizacaoRequest
{
    public bool DevolverEstoque { get; set; }
}

// ===== O que a API DEVOLVE =====
// Respostas próprias em vez das entidades: assim nunca vaza nada do usuário (como o hash da senha)
// e já vão os nomes prontos para a tela.

public class ItemVendaResponse
{
    public int Id { get; set; }
    public int ProdutoId { get; set; }
    public int? ItemPaiId { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public decimal PrecoUnitario { get; set; }
    public int Quantidade { get; set; }
    public int? Proteinas { get; set; }
    public decimal Subtotal { get; set; }
    public DateTime LancadoEm { get; set; }
    public string? LancadoPor { get; set; }
    public bool Removido { get; set; }
    public DateTime? RemovidoEm { get; set; }
    public string? RemovidoPor { get; set; }
    public string? AutorizadoPor { get; set; }
    public string? MotivoRemocao { get; set; }
    public bool RemovidoAposReceber { get; set; }
}

public class EstornoResponse
{
    public decimal Valor { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public bool DevolveuEstoque { get; set; }
    public string? SolicitadoPor { get; set; }
    public string? AutorizadoPor { get; set; }
    public DateTime CriadoEm { get; set; }
}

public class VendaResponse
{
    public int Id { get; set; }
    public int Numero { get; set; }
    public string NumeroFormatado => $"#{Numero:000}";
    public DateOnly DataOperacional { get; set; }
    public int? Ficha { get; set; }
    public int? ClienteId { get; set; }
    public string? ClienteNome { get; set; } // null = Balcão
    public string Status { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string? FormaPagamento { get; set; }
    public decimal? ValorRecebido { get; set; }
    public decimal? Troco { get; set; }
    public DateTime AbertaEm { get; set; }
    public DateTime? ApresentadaEm { get; set; }
    public DateTime? PagaEm { get; set; }
    public string? Operador { get; set; }
    public DateTime? CanceladaEm { get; set; }
    public string? MotivoCancelamento { get; set; }
    public string? CanceladaPor { get; set; }
    public string? CancelamentoAutorizadoPor { get; set; }
    public int QuantidadeItens { get; set; }
    public List<ItemVendaResponse> Itens { get; set; } = new();
    public EstornoResponse? Estorno { get; set; }
}
