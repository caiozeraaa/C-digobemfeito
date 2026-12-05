using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface IProdutoRepository
{
    IEnumerable<Produto> GetAll();
    Produto? GetById(int id);
    void Add(Produto p);
    void Update(Produto p);
    void Delete(int id);
    void DecrementarEstoque(int produtoId, int quantidade);
    void IncrementarEstoque(int produtoId, int quantidade); 
    void AtualizarFoto(int id, string? nomeArquivo);
}