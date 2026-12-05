using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations.Schema;
namespace Minhaapi.models;

// As três categorias de produto da churrascaria (guardadas como texto no banco).
public static class Categorias
{
    public const string Refeicao = "Refeicao"; // refeição no local ou marmita: tem proteínas incluídas
    public const string Proteina = "Proteina"; // só o produto "Proteína extra"
    public const string Bebida = "Bebida";     // tem estoque e estoque mínimo

    public static readonly string[] Todas = { Refeicao, Proteina, Bebida };
}

public class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Categoria { get; set; } = Categorias.Bebida;
    public decimal Preco { get; set; }

    // Só para Refeição: quantas proteínas estão incluídas no preço
    public int? ProteinasIncluidas { get; set; }

    // Só para Bebida: estoque atual e o mínimo que dispara o alerta
    public int? Estoque { get; set; }
    public int? EstoqueMinimo { get; set; }

    // Produto com histórico não é apagado: é desativado
    public bool Ativo { get; set; } = true;

    // Nome do arquivo da foto em uploads/produtos (não vai para o JSON)
    [JsonIgnore]
    public string? Foto { get; set; }

    // Endereço da foto para o navegador. Calculado, não existe no banco.
    [NotMapped]
    public string? FotoUrl => Foto == null ? null : $"/uploads/produtos/{Foto}";
}

// O que o front envia para criar ou editar um produto.
// Não tem Id, Foto nem Ativo: esses campos o cliente não pode mudar por aqui.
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
