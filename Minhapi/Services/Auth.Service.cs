// authservice: o login. confere a senha, faz o 2fa do administrador e gera o token jwt.

// classes para montar o token jwt
using System.IdentityModel.Tokens.Jwt;
// webutility.htmlencode: protege o nome dentro do html do e-mail
using System.Net;
// claims: as informacoes que vao dentro do token
using System.Security.Claims;
// randomnumbergenerator: sorteio seguro do codigo de 6 digitos
using System.Security.Cryptography;
// encoding: transforma a chave (texto) em bytes
using System.Text;
// regex: confere se o codigo tem exatamente 6 digitos
using System.Text.RegularExpressions;
// symmetricsecuritykey e signingcredentials (a assinatura do token)
using Microsoft.IdentityModel.Tokens;
// as classes do projeto
using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

// a "pasta" logica desta classe
namespace Minhaapi.Services;

// implementa a interface iauthservice
public class AuthService : IAuthService
{
    // o codigo do 2fa vale 10 minutos
    private const int MinutosDeValidade = 10;
    // e aceita no maximo 5 tentativas
    private const int MaximoDeTentativas = 5;

    // usuarios no banco
    private readonly IUsuarioRepository _repo;
    // codigos do 2fa no banco
    private readonly ICodigoVerificacaoRepository _codigos;
    // envio de e-mail
    private readonly IEmailService _email;
    // leitura do appsettings (chave do jwt, validade...)
    private readonly IConfiguration _config;
    // escrever no log
    private readonly ILogger<AuthService> _logger;

    // construtor: a injecao de dependencia entrega tudo pronto
    public AuthService(IUsuarioRepository repo, ICodigoVerificacaoRepository codigos, IEmailService email,
        IConfiguration config, ILogger<AuthService> logger)
    {
        _repo = repo;
        _codigos = codigos;
        _email = email;
        _config = config;
        _logger = logger;
    }

    // o 2fa do administrador vem ligado; da para desligar no appsettings (reserva para a demo)
    private bool DoisFatoresLigado => _config.GetValue("Autenticacao:DoisFatoresAdministrador", true);

    // login com e-mail e senha. async porque pode esperar o envio do e-mail do codigo.
    public async Task<LoginResponse> Login(LoginRequest req, CancellationToken cancelamento = default)
    {
        // 1. busca o usuario ativo pelo e-mail; se nao achar, erro 401
        var usuario = _repo.BuscarPorEmail(req.Email)
            ?? throw new UnauthorizedAccessException("Credenciais inválidas.");

        // 2. compara a senha digitada com o hash guardado no banco (bcrypt).
        // o banco nunca tem a senha pura, so o hash.
        bool senhaOk = BCrypt.Net.BCrypt.Verify(req.Senha, usuario.SenhaHash);
        // senha errada: erro 401, com a mesma mensagem (nao conta se o erro foi o e-mail ou a senha)
        if (!senhaOk)
            throw new UnauthorizedAccessException("Credenciais inválidas.");

        // 3. administrador: a senha sozinha nao basta. manda o codigo e devolve so o desafio (sem token).
        if (usuario.Perfil == Perfis.Administrador && DoisFatoresLigado)
            return await IniciarDesafio(usuario, cancelamento);

        // 4. caixa: login direto, ja recebe o token
        return Resposta(usuario);
    }

    // ---------- 2fa ----------

    // cria o codigo, guarda o hash no banco e manda o codigo por e-mail
    private async Task<LoginResponse> IniciarDesafio(Usuario usuario, CancellationToken cancelamento)
    {
        // sorteio criptografico (o random comum e previsivel). "d6" mantem os zeros a esquerda: 004213.
        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        // o registro do desafio
        var desafio = new CodigoVerificacao
        {
            // de quem e o codigo
            UsuarioId = usuario.Id,
            // no banco vai so o hash do codigo, igual a senha
            CodigoHash = BCrypt.Net.BCrypt.HashPassword(codigo),
            // vale ate daqui a 10 minutos
            ExpiraEm = DateTime.Now.AddMinutes(MinutosDeValidade),
        };
        // grava no banco (e invalida os codigos anteriores deste usuario)
        _codigos.Criar(desafio);

        // para a demo: o codigo pode ir para outra caixa de entrada (o e-mail do seed nao existe de verdade)
        var redirecionar = _config["Autenticacao:EnviarCodigoPara"];
        // se nao configurou outro destino, manda para o e-mail do proprio usuario
        var destino = string.IsNullOrWhiteSpace(redirecionar) ? usuario.Email : redirecionar.Trim();
        try
        {
            // aqui o envio e aguardado (diferente do comprovante): sem o e-mail nao ha como entrar
            await _email.EnviarAsync(MensagemDoCodigo(destino, usuario.Nome, codigo), cancelamento);
        }
        // se o envio falhar
        catch (Exception ex)
        {
            // registra o erro no log
            _logger.LogError(ex, "Falha ao enviar o código do 2FA para {Destino}", destino);
            // e avisa a tela com uma mensagem clara (vira 503 no controller)
            throw new EnvioDeEmailException("Não foi possível enviar o código por e-mail. Tente de novo em instantes.");
        }

        // devolve o desafio, sem token: a tela troca para "digite o codigo"
        return new LoginResponse
        {
            // avisa a tela que precisa do codigo
            Exige2FA = true,
            // o numero do desafio (vai junto com o codigo na verificacao)
            DesafioId = desafio.Id,
            // ate quando vale (a tela mostra a contagem)
            ExpiraEm = desafio.ExpiraEm,
            // para onde o codigo foi, escondendo parte do e-mail
            EmailMascarado = Mascarar(destino),
            Nome = usuario.Nome,
            Perfil = usuario.Perfil,
        };
    }

    // confere o codigo de 6 digitos. se estiver certo, devolve o token.
    public LoginResponse VerificarCodigo(VerificarCodigoRequest req)
    {
        // pega o codigo digitado (vazio se nao veio) e tira os espacos
        var codigo = (req.Codigo ?? "").Trim();
        // precisa ter exatamente 6 digitos. erro de formato nao gasta tentativa.
        if (!Regex.IsMatch(codigo, "^[0-9]{6}$"))
            throw new CodigoInvalidoException("Digite os 6 dígitos do código.");

        // busca o desafio; se nao existir, manda voltar ao login
        var desafio = _codigos.BuscarPorId(req.DesafioId)
            ?? throw new CodigoInvalidoException("Código inválido. Faça login novamente.", voltarAoLogin: true);
        // codigo ja usado: volta ao login
        if (desafio.UsadoEm != null)
            throw new CodigoInvalidoException("Este código já foi usado. Faça login novamente.", voltarAoLogin: true);
        // passou dos 10 minutos: pede para reenviar
        if (desafio.ExpiraEm <= DateTime.Now)
            throw new CodigoInvalidoException("Código expirado. Clique em \"Reenviar código\".");

        // conta a tentativa antes de conferir, com um update atomico no banco:
        // nao da para passar de 5 tentativas nem mandando varias ao mesmo tempo
        if (!_codigos.RegistrarTentativa(desafio.Id, MaximoDeTentativas))
            throw new CodigoInvalidoException("Número máximo de tentativas atingido. Faça login novamente.", voltarAoLogin: true);

        // compara o codigo digitado com o hash do banco
        if (!BCrypt.Net.BCrypt.Verify(codigo, desafio.CodigoHash))
        {
            // codigo errado: calcula quantas tentativas ainda restam
            var restantes = MaximoDeTentativas - (_codigos.BuscarPorId(desafio.Id)?.Tentativas ?? MaximoDeTentativas);
            // acabaram: volta ao login
            if (restantes <= 0)
                throw new CodigoInvalidoException("Código inválido e as 5 tentativas acabaram. Faça login novamente.", voltarAoLogin: true);
            // ainda tem: mostra quantas faltam
            throw new CodigoInvalidoException($"Código inválido. Tentativas restantes: {restantes}.");
        }

        // uso unico: marca como usado. se dois pedidos certos chegarem juntos, so um recebe o token.
        if (!_codigos.MarcarUsado(desafio.Id))
            throw new CodigoInvalidoException("Este código já foi usado. Faça login novamente.", voltarAoLogin: true);

        // busca o usuario dono do codigo (precisa estar ativo)
        var usuario = _codigos.Usuario(desafio.UsuarioId)
            ?? throw new CodigoInvalidoException("Usuário inativo. Fale com o responsável.", voltarAoLogin: true);
        // tudo certo: devolve o token
        return Resposta(usuario);
    }

    // monta o e-mail com o codigo: uma versao em texto e outra em html
    private static MensagemEmail MensagemDoCodigo(string para, string nome, string codigo)
    {
        // versao em texto simples
        var texto = $"Olá, {nome}.\n\nSeu código de acesso ao Sabor e Brasa é: {codigo}\n\n" +
                    $"Ele vale por {MinutosDeValidade} minutos e só pode ser usado uma vez.\n" +
                    "Se não foi você que tentou entrar, troque sua senha.";
        // versao em html (com as cores da marca). htmlencode protege o nome contra codigo html.
        var html = "<div style=\"font-family:Arial,sans-serif;max-width:480px;margin:auto;color:#1C1917\">" +
                   "<h2 style=\"color:#C2410C;margin:0 0 12px\">Sabor e Brasa</h2>" +
                   $"<p>Olá, {WebUtility.HtmlEncode(nome)}.</p><p>Seu código de acesso é:</p>" +
                   $"<p style=\"font-size:32px;font-weight:bold;letter-spacing:8px;margin:8px 0 16px\">{codigo}</p>" +
                   $"<p style=\"color:#78716C;font-size:14px\">Vale por {MinutosDeValidade} minutos e só pode ser usado uma vez. " +
                   "Se não foi você que tentou entrar, troque sua senha.</p></div>";
        // destinatario, assunto (sem o codigo), texto e html
        return new MensagemEmail(para, "Sabor e Brasa · Seu código de acesso", texto, html);
    }

    // "fulano@gmail.com" vira "fu***@gmail.com": mostra para onde foi sem expor o endereco inteiro
    private static string Mascarar(string email)
    {
        // posicao do @
        var arroba = email.IndexOf('@');
        // e-mail estranho (sem @): esconde tudo
        if (arroba <= 0) return "***";
        // a parte antes do @
        var nome = email[..arroba];
        // mostra 1 ou 2 letras, depois ***, depois o @ e o dominio
        return (nome.Length <= 2 ? nome[..1] : nome[..2]) + "***" + email[arroba..];
    }

    // ---------- token ----------

    // a resposta do login: o token e os dados do usuario para a tela
    private LoginResponse Resposta(Usuario usuario) => new()
    {
        Token  = GerarToken(usuario),
        Id     = usuario.Id,
        Nome   = usuario.Nome,
        Email  = usuario.Email,
        Perfil = usuario.Perfil
    };

    // gera o token jwt do usuario
    private string GerarToken(Usuario u)
    {
        // 1. a chave secreta (do appsettings) em bytes
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        // 2. o algoritmo da assinatura: hmac-sha256
        var creds = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        // 3. claims: as informacoes que vao dentro do token
        var claims = new[]
        {
            // o id do usuario
            new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
            // o nome
            new Claim(ClaimTypes.Name,  u.Nome),
            // o e-mail
            new Claim(ClaimTypes.Email, u.Email),
            // o perfil vai como "role": e o que o [authorize(roles = "administrador")] confere
            new Claim(ClaimTypes.Role, u.Perfil)
        };

        // 4. a validade, lida do appsettings (em minutos)
        var expira = DateTime.UtcNow.AddMinutes(
            double.Parse(_config["Jwt:ExpiresInMinutes"]!));

        // 5. monta o token com emissor, publico, claims, validade e assinatura
        var token = new JwtSecurityToken(
            issuer:   _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims:   claims,
            expires:  expira,
            signingCredentials: creds);

        // 6. transforma no texto "xxx.yyy.zzz" que o front guarda e manda em toda requisicao
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
