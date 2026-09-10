using Minhaapi.models;

namespace Minhaapi.Services;

public interface IVendaService
{
    IEnumerable<Venda> GetAll();
    Venda? GetById(int id);
    Venda Create(int clienteId, int produtoId, int quantidade);
}
