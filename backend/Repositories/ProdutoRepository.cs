using Microsoft.EntityFrameworkCore;
using Minhaapi.Data;
using Minhaapi.models;
using Minhaapi.Repositories;

public class ProdutoRepository : IProdutoRepository
{
    private readonly AppDbContext _context;

    public ProdutoRepository(AppDbContext context) => _context = context;

    public List<Produto> Listar(string? categoria, bool apenasAtivos)
    {
        var consulta = _context.Produtos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(categoria))
            consulta = consulta.Where(p => p.Categoria == categoria);
        if (apenasAtivos)
            consulta = consulta.Where(p => p.Ativo);
        return consulta.OrderBy(p => p.Categoria).ThenBy(p => p.Nome).ToList();
    }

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

    public void AtualizarFoto(int id, string? nomeArquivo)
    {
        _context.Produtos
            .Where(p => p.Id == id)
            .ExecuteUpdate(s => s.SetProperty(p => p.Foto, nomeArquivo));
    }

    // Existe outro produto ativo na categoria Proteína? (só pode haver a "Proteína extra")
    public bool ExisteOutraProteinaAtiva(int idIgnorado)
        => _context.Produtos.Any(p => p.Categoria == Categorias.Proteina && p.Ativo && p.Id != idIgnorado);

    public void DecrementarEstoque(int produtoId, int quantidade)
    {
        _context.Produtos
            .Where(p => p.Id == produtoId)
            .ExecuteUpdate(s => s.SetProperty(p => p.Estoque, p => p.Estoque - quantidade));
    }

    public void IncrementarEstoque(int produtoId, int quantidade)
    {
        _context.Produtos
            .Where(p => p.Id == produtoId)
            .ExecuteUpdate(s => s.SetProperty(p => p.Estoque, p => p.Estoque + quantidade));
    }
}
