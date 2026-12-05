using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface IProdutoRepository
{
    List<Produto> Listar(string? categoria, bool apenasAtivos);
    Produto? GetById(int id);
    void Add(Produto p);
    void Update(Produto p);
    void AtualizarFoto(int id, string? nomeArquivo);
    bool ExisteOutraProteinaAtiva(int idIgnorado);

    // Usados pela venda antiga (serão substituídos na reescrita do atendimento)
    void DecrementarEstoque(int produtoId, int quantidade);
    void IncrementarEstoque(int produtoId, int quantidade);
}
