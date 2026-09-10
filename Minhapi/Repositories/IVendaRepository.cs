using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface IVendaRepository
{
    IEnumerable<Venda> GetAll();
    Venda? GetById(int id);
    void Add(Venda venda);
}
