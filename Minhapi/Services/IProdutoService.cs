using Minhaapi.models;

namespace Minhaapi.Services
{
    public interface IProdutoService
    {
        List<Produto> Listar(string? categoria, bool apenasAtivos);
        Produto? GetById(int id);
        Produto Criar(ProdutoRequest req, int usuarioId);
        Produto Atualizar(int id, ProdutoRequest req, int usuarioId);
        Produto AlterarAtivo(int id, bool ativo);
        Task<string> SalvarFoto(int id, IFormFile arquivo);
        void RemoverFoto(int id);
    }
}
