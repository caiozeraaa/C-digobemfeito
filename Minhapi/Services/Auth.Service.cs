using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.IdentityModel.Tokens;
using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

namespace Minhaapi.Services;

public class AuthService : IAuthService
{
    private const int MinutosDeValidade = 10;
    private const int MaximoDeTentativas = 5;

    private readonly IUsuarioRepository _repo;
    private readonly ICodigoVerificacaoRepository _codigos;
    private readonly IEmailService _email;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IUsuarioRepository repo, ICodigoVerificacaoRepository codigos, IEmailService email,
        IConfiguration config, ILogger<AuthService> logger)
    {
        _repo = repo;
        _codigos = codigos;
        _email = email;
        _config = config;
        _logger = logger;
    }

    // 2FA do Administrador ligado por padrão; dá para desligar no appsettings (reserva da demo)
    private bool DoisFatoresLigado => _config.GetValue("Autenticacao:DoisFatoresAdministrador", true);

    public async Task<LoginResponse> Login(LoginRequest req, CancellationToken cancelamento = default)
    {
        // 1. Busca o usuário ativo pelo e-mail
        var usuario = _repo.BuscarPorEmail(req.Email)
            ?? throw new UnauthorizedAccessException("Credenciais inválidas.");

        // 2. Compara a senha digitada com o hash do banco
        bool senhaOk = BCrypt.Net.BCrypt.Verify(req.Senha, usuario.SenhaHash);
        if (!senhaOk)
            throw new UnauthorizedAccessException("Credenciais inválidas.");

        // 3. Administrador: a senha sozinha não basta. Manda o código e devolve só o desafio (sem token).
        if (usuario.Perfil == Perfis.Administrador && DoisFatoresLigado)
            return await IniciarDesafio(usuario, cancelamento);

        // 4. Caixa: login direto
        return Resposta(usuario);
    }

    // ---------- 2FA (Fase 10) ----------

    private async Task<LoginResponse> IniciarDesafio(Usuario usuario, CancellationToken cancelamento)
    {
        // Gerador criptográfico (Random comum é previsível). "D6" mantém os zeros à esquerda: 004213.
        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var desafio = new CodigoVerificacao
        {
            UsuarioId = usuario.Id,
            CodigoHash = BCrypt.Net.BCrypt.HashPassword(codigo), // no banco, só o hash
            ExpiraEm = DateTime.Now.AddMinutes(MinutosDeValidade),
        };
        _codigos.Criar(desafio); // também invalida os códigos anteriores desse usuário

        // Para a demo: o código pode ir para outra caixa de entrada (o e-mail do seed não existe de verdade)
        var redirecionar = _config["Autenticacao:EnviarCodigoPara"];
        var destino = string.IsNullOrWhiteSpace(redirecionar) ? usuario.Email : redirecionar.Trim();
        try
        {
            // Aqui o envio é aguardado (diferente do comprovante): sem o e-mail não há como entrar
            await _email.EnviarAsync(MensagemDoCodigo(destino, usuario.Nome, codigo), cancelamento);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar o código do 2FA para {Destino}", destino);
            throw new EnvioDeEmailException("Não foi possível enviar o código por e-mail. Tente de novo em instantes.");
        }

        return new LoginResponse
        {
            Exige2FA = true,
            DesafioId = desafio.Id,
            ExpiraEm = desafio.ExpiraEm,
            EmailMascarado = Mascarar(destino),
            Nome = usuario.Nome,
            Perfil = usuario.Perfil,
        };
    }

    public LoginResponse VerificarCodigo(VerificarCodigoRequest req)
    {
        var codigo = (req.Codigo ?? "").Trim();
        if (!Regex.IsMatch(codigo, "^[0-9]{6}$"))
            throw new CodigoInvalidoException("Digite os 6 dígitos do código."); // não gasta tentativa

        var desafio = _codigos.BuscarPorId(req.DesafioId)
            ?? throw new CodigoInvalidoException("Código inválido. Faça login novamente.", voltarAoLogin: true);
        if (desafio.UsadoEm != null)
            throw new CodigoInvalidoException("Este código já foi usado. Faça login novamente.", voltarAoLogin: true);
        if (desafio.ExpiraEm <= DateTime.Now)
            throw new CodigoInvalidoException("Código expirado. Clique em \"Reenviar código\".");

        // A tentativa é contada antes de conferir (UPDATE atômico): não dá para passar de 5 nem em paralelo
        if (!_codigos.RegistrarTentativa(desafio.Id, MaximoDeTentativas))
            throw new CodigoInvalidoException("Número máximo de tentativas atingido. Faça login novamente.", voltarAoLogin: true);

        if (!BCrypt.Net.BCrypt.Verify(codigo, desafio.CodigoHash))
        {
            var restantes = MaximoDeTentativas - (_codigos.BuscarPorId(desafio.Id)?.Tentativas ?? MaximoDeTentativas);
            if (restantes <= 0)
                throw new CodigoInvalidoException("Código inválido e as 5 tentativas acabaram. Faça login novamente.", voltarAoLogin: true);
            throw new CodigoInvalidoException($"Código inválido. Tentativas restantes: {restantes}.");
        }

        // Uso único: se dois pedidos certos chegarem juntos, só um recebe o token
        if (!_codigos.MarcarUsado(desafio.Id))
            throw new CodigoInvalidoException("Este código já foi usado. Faça login novamente.", voltarAoLogin: true);

        var usuario = _codigos.Usuario(desafio.UsuarioId)
            ?? throw new CodigoInvalidoException("Usuário inativo. Fale com o responsável.", voltarAoLogin: true);
        return Resposta(usuario);
    }

    private static MensagemEmail MensagemDoCodigo(string para, string nome, string codigo)
    {
        var texto = $"Olá, {nome}.\n\nSeu código de acesso ao Sabor e Brasa é: {codigo}\n\n" +
                    $"Ele vale por {MinutosDeValidade} minutos e só pode ser usado uma vez.\n" +
                    "Se não foi você que tentou entrar, troque sua senha.";
        var html = "<div style=\"font-family:Arial,sans-serif;max-width:480px;margin:auto;color:#1C1917\">" +
                   "<h2 style=\"color:#C2410C;margin:0 0 12px\">Sabor e Brasa</h2>" +
                   $"<p>Olá, {WebUtility.HtmlEncode(nome)}.</p><p>Seu código de acesso é:</p>" +
                   $"<p style=\"font-size:32px;font-weight:bold;letter-spacing:8px;margin:8px 0 16px\">{codigo}</p>" +
                   $"<p style=\"color:#78716C;font-size:14px\">Vale por {MinutosDeValidade} minutos e só pode ser usado uma vez. " +
                   "Se não foi você que tentou entrar, troque sua senha.</p></div>";
        return new MensagemEmail(para, "Sabor e Brasa · Seu código de acesso", texto, html);
    }

    // "caiokelvin@gmail.com" → "ca***@gmail.com": mostra para onde foi sem expor o endereço inteiro
    private static string Mascarar(string email)
    {
        var arroba = email.IndexOf('@');
        if (arroba <= 0) return "***";
        var nome = email[..arroba];
        return (nome.Length <= 2 ? nome[..1] : nome[..2]) + "***" + email[arroba..];
    }

    // ---------- Token ----------

    private LoginResponse Resposta(Usuario usuario) => new()
    {
        Token  = GerarToken(usuario),
        Id     = usuario.Id,
        Nome   = usuario.Nome,
        Email  = usuario.Email,
        Perfil = usuario.Perfil
    };

    private string GerarToken(Usuario u)
    {
        // 1. Chave secreta em bytes
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        // 2. Algoritmo da assinatura: HMAC-SHA256
        var creds = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        // 3. Claims: o que vai no Payload
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
            new Claim(ClaimTypes.Name,  u.Nome),
            new Claim(ClaimTypes.Email, u.Email),
            // O perfil vai no token como "role": é o que o [Authorize(Roles = "Administrador")] confere.
            new Claim(ClaimTypes.Role, u.Perfil)
        };

        // 4. Expiração lida do appsettings
        var expira = DateTime.UtcNow.AddMinutes(
            double.Parse(_config["Jwt:ExpiresInMinutes"]!));

        // 5. Monta o token
        var token = new JwtSecurityToken(
            issuer:   _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims:   claims,
            expires:  expira,
            signingCredentials: creds);

        // 6. Converte para a string "xxx.yyy.zzz"
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
