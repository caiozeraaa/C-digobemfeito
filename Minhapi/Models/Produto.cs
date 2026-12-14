using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations.Schema;
namespace Minhaapi.models;

// as tres categorias de produto da churrascaria (guardadas como texto no banco).
public static class Categorias
{
    public const string Refeicao = "Refeicao"; // refeicao no local ou marmita: tem proteinas incluidas
    public const string Proteina = "Proteina"; // so o produto "proteina extra"
    public const string Bebida = "Bebida";     // tem estoque e estoque minimo

    public static readonly string[] Todas = { Refeicao, Proteina, Bebida };
}

public class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = Categorias.Bebida;
    public decimal Preco { get; set; }

    // so para refeicao: quantas proteinas estao incluidas no preco
    public int? ProteinasIncluidas { get; set; }

    // so para bebida: estoque atual e o minimo que dispara o alerta
    public int? Estoque { get; set; }
    public int? EstoqueMinimo { get; set; }

    // produto com historico nao e apagado: e desativado
    public bool Ativo { get; set; } = true;

    // nome do arquivo da foto em uploads/produtos (nao vai para o json)
    [JsonIgnore]
    public string? Foto { get; set; }

    // endereco da foto para o navegador. calculado, nao existe no banco.
    [NotMapped]
    public string? FotoUrl => Foto == null ? null : $"/uploads/produtos/{Foto}";
}

// o que o front envia para criar ou editar um produto.
// nao tem id, foto nem ativo: esses campos o cliente nao pode mudar por aqui.
public class ProdutoRequest
{
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public int? ProteinasIncluidas { get; set; }
    public int? Estoque { get; set; }
    public int? EstoqueMinimo { get; set; }
}

public class AlterarAtivoRequest
{
    public bool Ativo { get; set; }
}
