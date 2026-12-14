namespace Minhaapi.models;

// erros de regra de negocio, cada um vira um codigo http diferente no controller:
//   argumentexception          → 400  dado invalido ("informe a forma de pagamento")
//   keynotfoundexception       → 404  nao existe ("atendimento nao encontrado")
//   regradenegocioexception    → 409  o pedido e valido, mas o estado atual nao permite
//                                     ("so da para pagar depois do receber", "estoque insuficiente")
//   autorizacaonegadaexception → 403  e-mail/senha do administrador nao conferem
public class RegraDeNegocioException : Exception
{
    public RegraDeNegocioException(string mensagem) : base(mensagem) { }
}

public class AutorizacaoNegadaException : Exception
{
    public AutorizacaoNegadaException(string mensagem) : base(mensagem) { }
}

// 2fa: codigo errado, expirado, ja usado ou tentativas esgotadas → 400.
// voltaraologin = true quando o desafio "morreu" e so um novo login gera outro codigo.
public class CodigoInvalidoException : Exception
{
    public bool VoltarAoLogin { get; }
    public CodigoInvalidoException(string mensagem, bool voltarAoLogin = false) : base(mensagem)
        => VoltarAoLogin = voltarAoLogin;
}

// o codigo do 2fa nao saiu por e-mail (smtp fora do ar, rede bloqueada) → 503
public class EnvioDeEmailException : Exception
{
    public EnvioDeEmailException(string mensagem) : base(mensagem) { }
}
