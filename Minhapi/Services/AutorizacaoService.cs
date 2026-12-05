using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

public interface IAutorizacaoService
{
    // Confere e-mail e senha de um Administrador e devolve o id dele (quem autorizou)
    int ValidarAdministrador(string? email, string? senha);
}

// Autorização do Administrador para ações sensíveis (remover item depois do Receber,
// cancelar atendimento com itens, estornar).
// Por que no servidor e na MESMA requisição: se o front conferisse a senha e depois mandasse
// "autorizado = true", qualquer um poderia mandar esse "true" direto para a API.
public class AutorizacaoService : IAutorizacaoService
{
    private readonly IUsuarioRepository _usuarios;

    public AutorizacaoService(IUsuarioRepository usuarios) => _usuarios = usuarios;

    public int ValidarAdministrador(string? email, string? senha)
    {
        // Mesma mensagem para todos os casos: não revela se o e-mail existe ou se só a senha está errada
        const string negado = "Autorização negada: e-mail ou senha do Administrador incorretos.";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(senha))
            throw new AutorizacaoNegadaException("Esta ação precisa do e-mail e da senha de um Administrador.");

        var usuario = _usuarios.BuscarPorEmail(email.Trim());
        if (usuario == null || usuario.Perfil != Perfis.Administrador || !BCrypt.Net.BCrypt.Verify(senha, usuario.SenhaHash))
            throw new AutorizacaoNegadaException(negado);

        return usuario.Id;
    }
}
