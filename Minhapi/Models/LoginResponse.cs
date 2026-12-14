// resposta do login e da verificacao do codigo.
// caixa: vem com o token. administrador (2fa ligado): vem sem token e com o desafio;
// o token so sai em post /api/auth/2fa/verificar.
public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Perfil { get; set; } = string.Empty;

    public bool Exige2FA { get; set; }
    public int? DesafioId { get; set; }
    public DateTime? ExpiraEm { get; set; }
    public string? EmailMascarado { get; set; }   // "ca***@gmail.com": para onde o codigo foi
}
