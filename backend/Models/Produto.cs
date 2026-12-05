using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations.Schema;
namespace Minhaapi.models;

public class Produto
{
    public int Id { get; set;}

    public string Nome { get; set;}
    = string.Empty;

    public decimal Preco { get; set;}

    public int Estoque { get; set;}

    public bool Ativo { get; set;}
    = true;
    [JsonIgnore]
    public string? Foto    { get; set; } // ✨ NOVO — nullable!
    [NotMapped]
    public string? FotoBase64 { get; set; } // ✨ NOVO
    
}