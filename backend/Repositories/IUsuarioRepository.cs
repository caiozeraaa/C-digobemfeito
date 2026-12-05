using Minhaapi.models;

namespace Minhaapi.Repositories;
public interface IUsuarioRepository
{
    // Retorna null se não encontrar
    Usuario? BuscarPorEmail(string email);
}