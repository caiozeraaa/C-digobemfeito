namespace Minhaapi.models;

// Erros de regra de negócio, cada um vira um código HTTP diferente no controller:
//   ArgumentException          → 400  dado inválido ("informe a forma de pagamento")
//   KeyNotFoundException       → 404  não existe ("atendimento não encontrado")
//   RegraDeNegocioException    → 409  o pedido é válido, mas o estado atual não permite
//                                     ("só dá para pagar depois do Receber", "estoque insuficiente")
//   AutorizacaoNegadaException → 403  e-mail/senha do Administrador não conferem
public class RegraDeNegocioException : Exception
{
    public RegraDeNegocioException(string mensagem) : base(mensagem) { }
}

public class AutorizacaoNegadaException : Exception
{
    public AutorizacaoNegadaException(string mensagem) : base(mensagem) { }
}

// 2FA: código errado, expirado, já usado ou tentativas esgotadas → 400.
// VoltarAoLogin = true quando o desafio "morreu" e só um novo login gera outro código.
public class CodigoInvalidoException : Exception
{
    public bool VoltarAoLogin { get; }
    public CodigoInvalidoException(string mensagem, bool voltarAoLogin = false) : base(mensagem)
        => VoltarAoLogin = voltarAoLogin;
}

// O código do 2FA não saiu por e-mail (SMTP fora do ar, rede bloqueada) → 503
public class EnvioDeEmailException : Exception
{
    public EnvioDeEmailException(string mensagem) : base(mensagem) { }
}
