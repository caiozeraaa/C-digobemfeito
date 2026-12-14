using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

public interface IAutorizacaoService
{
    // confere e-mail e senha de um administrador e devolve o id dele (quem autorizou)
    int ValidarAdministrador(string? email, string? senha);
}

// autorizacao do administrador para acoes sensiveis (remover item depois do receber,
// cancelar atendimento com itens, estornar).
// por que no servidor e na mesma requisicao: se o front conferisse a senha e depois mandasse
// "autorizado = true", qualquer um poderia mandar esse "true" direto para a api.
public class AutorizacaoService : IAutorizacaoService
{
    private readonly IUsuarioRepository _usuarios;

    public AutorizacaoService(IUsuarioRepository usuarios) => _usuarios = usuarios;

    public int ValidarAdministrador(string? email, string? senha)
    {
        // mesma mensagem para todos os casos: nao revela se o e-mail existe ou se so a senha esta errada
        const string negado = "Autorização negada: e-mail ou senha do Administrador incorretos.";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(senha))
            throw new AutorizacaoNegadaException("Esta ação precisa do e-mail e da senha de um Administrador.");

        var usuario = _usuarios.BuscarPorEmail(email.Trim());
        if (usuario == null || usuario.Perfil != Perfis.Administrador || !BCrypt.Net.BCrypt.Verify(senha, usuario.SenhaHash))
            throw new AutorizacaoNegadaException(negado);

        return usuario.Id;
    }
}
