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

    public string? Foto    { get; set; } // ✨ NOVO — nullable!

    
}