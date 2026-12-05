using Minhaapi.Data;
using Minhaapi.Repositories;

// Reescrito com EF Core (antes era SQL manual com MySqlConnector).
public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _db;

    public UsuarioRepository(AppDbContext db) => _db = db;

    public Usuario? BuscarPorEmail(string email)
        => _db.Usuarios.FirstOrDefault(u => u.Email == email && u.Ativo);
}
