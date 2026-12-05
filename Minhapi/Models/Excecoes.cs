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
