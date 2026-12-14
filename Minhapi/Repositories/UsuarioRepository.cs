using Minhaapi.Data;
using Minhaapi.Repositories;

// reescrito com ef core (antes era sql manual com mysqlconnector).
public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _db;

    public UsuarioRepository(AppDbContext db) => _db = db;

    public Usuario? BuscarPorEmail(string email)
        => _db.Usuarios.FirstOrDefault(u => u.Email == email && u.Ativo);

    public Dictionary<int, string> NomesPorIds(IEnumerable<int> ids)
    {
        var lista = ids.Distinct().ToList();
        return _db.Usuarios.Where(u => lista.Contains(u.Id)).ToDictionary(u => u.Id, u => u.Nome);
    }
}
