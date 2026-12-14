using Minhaapi.models;

namespace Minhaapi.Repositories;
public interface IUsuarioRepository
{
    // retorna null se nao encontrar
    Usuario? BuscarPorEmail(string email);

    // nomes dos usuarios (para mostrar "quem fez" e "quem autorizou" nas respostas)
    Dictionary<int, string> NomesPorIds(IEnumerable<int> ids);
}
