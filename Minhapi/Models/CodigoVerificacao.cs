namespace Minhaapi.models;

// 2fa do administrador: um "desafio" por login. o id e o identificador que o front devolve
// junto com o codigo. o codigo em si nunca e guardado, so o hash (igual a senha).
public class CodigoVerificacao
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string CodigoHash { get; set; } = string.Empty;
    public DateTime ExpiraEm { get; set; }
    public DateTime? UsadoEm { get; set; }   // uso unico: preenchido na verificacao que deu certo
    public int Tentativas { get; set; }      // no maximo 5 (conta tambem a tentativa certa)
}
