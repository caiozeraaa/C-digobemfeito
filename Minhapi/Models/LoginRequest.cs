public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Senha { get; set; } = string.Empty;
}

public class VerificarCodigoRequest
{
    public int DesafioId { get; set; }
    public string Codigo { get; set; } = string.Empty;
}
