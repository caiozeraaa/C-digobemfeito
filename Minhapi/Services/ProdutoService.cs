using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

public class ProdutoService : IProdutoService
{
    private readonly IProdutoRepository _repo;
    private readonly IFotoService _fotoService;

    public ProdutoService(
        IProdutoRepository repo,
        IFotoService fotoService)
    {
        _repo        = repo;
        _fotoService = fotoService;
    }

    // ✅ CORRIGIDO (Fase 2.1): rollback em caso de falha do repositório
    public async Task<string> SalvarFoto(int id, IFormFile arquivo)
    {
        var produto = _repo.GetById(id)
            ?? throw new KeyNotFoundException("Produto não encontrado.");

        var antiga = produto.Foto;
        var nome = await _fotoService.SalvarAsync(arquivo);

        try
        {
            _repo.AtualizarFoto(id, nome);
        }
        catch
        {
            _fotoService.Deletar(nome);
            throw;
        }

        _fotoService.Deletar(antiga);

        return _fotoService.LerBase64(nome)!;
    }

    public void RemoverFoto(int id)
    {
        var produto = _repo.GetById(id)
            ?? throw new KeyNotFoundException("Produto não encontrado.");

        if (string.IsNullOrEmpty(produto.Foto)) return;

        _fotoService.Deletar(produto.Foto);
        _repo.AtualizarFoto(id, null);
    }

    public IEnumerable<Produto> GetAll()
    {
        var produtos = _repo.GetAll().ToList();
        foreach (var p in produtos)
            p.FotoBase64 = _fotoService.LerBase64(p.Foto);
        return produtos;
    }

    public Produto? GetById(int id)
    {
        var produto = _repo.GetById(id);
        if (produto == null) return null;
        produto.FotoBase64 = _fotoService.LerBase64(produto.Foto);
        return produto;
    }

    public Produto Create(Produto produto)
    {
        if (produto.Preco < 0)
            throw new ArgumentException("Preço Inválido");

        _repo.Add(produto);
        return produto;
    }

    // ✅ CORRIGIDO (Fase 2.2): preserva Foto e preenche FotoBase64
    public Produto? Update(int id, Produto p)
    {
        var existente = _repo.GetById(id);
        if (existente == null)
            return null;

        p.Id = id;
        p.Foto = existente.Foto;
        _repo.Update(p);
        p.FotoBase64 = _fotoService.LerBase64(p.Foto);
        return p;
    }

    // ✅ CORRIGIDO (Fase 2.3): apaga arquivo só após sucesso do banco
    public bool Delete(int id)
    {
        var produto = _repo.GetById(id);
        if (produto == null)
            return false;

        var fotoDoProduto = produto.Foto;
        _repo.Delete(id);
        _fotoService.Deletar(fotoDoProduto);
        return true;
    }
}