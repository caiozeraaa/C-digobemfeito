using Minhaapi.models;

namespace Minhaapi.Repositories;
public interface IUsuarioRepository
{
    // Retorna null se não encontrar
    Usuario? BuscarPorEmail(string email);

    // Nomes dos usuários (para mostrar "quem fez" e "quem autorizou" nas respostas)
    Dictionary<int, string> NomesPorIds(IEnumerable<int> ids);
}
