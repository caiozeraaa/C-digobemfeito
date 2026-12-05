namespace Minhaapi.models;

// 2FA do Administrador: um "desafio" por login. O Id é o identificador que o front devolve
// junto com o código. O código em si NUNCA é guardado, só o hash (igual à senha).
public class CodigoVerificacao
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string CodigoHash { get; set; } = string.Empty;
    public DateTime ExpiraEm { get; set; }
    public DateTime? UsadoEm { get; set; }   // uso único: preenchido na verificação que deu certo
    public int Tentativas { get; set; }      // no máximo 5 (conta também a tentativa certa)
}
