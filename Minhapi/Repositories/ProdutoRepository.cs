using Microsoft.EntityFrameworkCore;
using Minhaapi.Data;
using Minhaapi.models;
using Minhaapi.Repositories;

public class ProdutoRepository : IProdutoRepository
{
    private readonly AppDbContext _context;

    public ProdutoRepository(AppDbContext context)
    {
        _context = context;
    }

    public IEnumerable<Produto> GetAll()
        => _context.Produtos.AsNoTracking().ToList();

    public Produto? GetById(int id)
        => _context.Produtos.AsNoTracking().FirstOrDefault(p => p.Id == id);

    public void Add(Produto p)
    {
        _context.Produtos.Add(p);
        _context.SaveChanges();
    }

    public void Update(Produto p)
    {
        _context.Produtos.Update(p);
        _context.SaveChanges();
    }

    public void Delete(int id)
    {
        var produto = _context.Produtos.Find(id);
        if (produto is not null)
        {
            _context.Produtos.Remove(produto);
            _context.SaveChanges();
        }
    }

    public void DecrementarEstoque(int produtoId, int quantidade)
    {
        _context.Produtos
            .Where(p => p.Id == produtoId)
            .ExecuteUpdate(setters => setters
                .SetProperty(p => p.Estoque, p => p.Estoque - quantidade));
    }

    // ✅ NOVO: Mesmo padrão do DecrementarEstoque, mas somando
    public void IncrementarEstoque(int produtoId, int quantidade)
    {
        _context.Produtos
            .Where(p => p.Id == produtoId)
            .ExecuteUpdate(setters => setters
                .SetProperty(p => p.Estoque, p => p.Estoque + quantidade));
    }

    public void AtualizarFoto(int id, string? nomeArquivo)
{
    using var conn = new MySqlConnection(_cs);
    conn.Open();
    using var cmd = new MySqlCommand(
        "UPDATE produtos SET foto = @Foto WHERE id = @Id", conn);

    // null em C# → NULL no banco (não string "null"!)
    cmd.Parameters.AddWithValue("@Foto",
        (object?)nomeArquivo ?? DBNull.Value);
    cmd.Parameters.AddWithValue("@Id", id);
    cmd.ExecuteNonQuery();
}
}