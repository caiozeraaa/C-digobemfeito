using Minhaapi.models;
using Minhaapi.Services;

public class ProdutoService : IProdutoService
{
    private readonly ProdutoRepository _repo;

    public ProdutoService(ProdutoRepository repo)
        => _repo = repo;

    public IEnumerable<Produto> GetAll()
        => _repo.GetAll();

    public Produto? GetById(int id)
        => _repo.GetById(id);

    public Produto Create(Produto produto)
    {
        if (produto.Preco < 0)
            throw new ArgumentException("Preço Inválido");

        _repo.Add(produto);
        return produto;
    }

    public Produto? Update(int id, Produto p)
    {
        if (_repo.GetById(id) == null)
            return null;

        p.Id = id;
        _repo.Update(p);
        return p;
    }

    public void Delete(int id)
    {
        var produto = _repo.GetById(id);
        if (produto != null)
            _repo.Delete(id);
    }
}