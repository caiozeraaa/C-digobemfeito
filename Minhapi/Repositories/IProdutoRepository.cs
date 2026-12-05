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

    // A "Proteína extra": o único produto ativo da categoria Proteína (null se não houver)
    Produto? BuscarProteinaExtra();

    // Baixa de estoque atômica. Devolve false se não havia estoque suficiente.
    bool BaixarEstoque(int produtoId, int quantidade, bool permitirNegativo);
    void DevolverEstoque(int produtoId, int quantidade);
    void DefinirEstoque(int produtoId, int? estoque);
    int EstoqueAtual(int produtoId);
    Produto? TravarProduto(int produtoId);
}
