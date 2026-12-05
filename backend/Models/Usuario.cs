// A tabela usuarios substituiu a antiga funcionario: quem usa o sistema é um usuário com um perfil.
public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty;
    public string Perfil { get; set; } = Minhaapi.models.Perfis.Caixa;
    public bool Ativo { get; set; } = true;
}
