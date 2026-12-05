using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface IClienteRepository
{
    List<Cliente> Listar(string? busca, bool apenasAtivos);
    Cliente? GetById(int id);
    void Add(Cliente cliente);
    void Update(Cliente cliente);
}
