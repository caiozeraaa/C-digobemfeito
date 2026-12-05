using Minhaapi.models;

namespace Minhaapi.Services
{
    public interface IClienteService
    {
        List<Cliente> Listar(string? busca, bool apenasAtivos);
        Cliente? GetById(int id);
        Cliente Criar(ClienteRequest req);
        Cliente Atualizar(int id, ClienteRequest req);
        Cliente AlterarAtivo(int id, bool ativo);
    }
}
