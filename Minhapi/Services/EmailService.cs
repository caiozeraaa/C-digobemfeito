using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Minhaapi.Services;

// Seção "Email" do appsettings. A senha fica SÓ no appsettings.Development.json (fora do Git).
// Trocar de Gmail para outro provedor (Brevo, por exemplo) é só mudar estes valores.
public class ConfiguracaoEmail
{
    public string Modo { get; set; } = "Log";          // "Log" (não envia, escreve no console) ou "Smtp"
    public string Host { get; set; } = "smtp.gmail.com";
    public int Porta { get; set; } = 587;
    public bool UsarStartTls { get; set; } = true;     // Gmail na 587 exige STARTTLS
    public string? Usuario { get; set; }
    public string? Senha { get; set; }                 // no Gmail: "senha de app", não a senha da conta
    public string? Remetente { get; set; }
    public string NomeRemetente { get; set; } = "Sabor e Brasa";
    public string? EmailAdministrador { get; set; }     // recebe os alertas de cancelamento e estorno

    public bool EnviaDeVerdade => string.Equals(Modo, "Smtp", StringComparison.OrdinalIgnoreCase);
}

// Texto simples (aparece no modo Log e em leitores de e-mail sem HTML) + versão HTML
public record MensagemEmail(string Para, string Assunto, string Texto, string Html);

// A ÚNICA abstração de e-mail do sistema: usada pela venda (comprovante e alertas) e pelo 2FA
public interface IEmailService
{
    Task EnviarAsync(MensagemEmail mensagem, CancellationToken cancelamento = default);
}

// Modo "Log": não envia nada, escreve o e-mail no console da API.
// É a reserva da demonstração: se a rede da sala bloquear o Gmail, troca-se só o Modo.
public class EmailLogService : IEmailService
{
    private readonly ILogger<EmailLogService> _logger;

    public EmailLogService(ILogger<EmailLogService> logger) => _logger = logger;

    public Task EnviarAsync(MensagemEmail m, CancellationToken cancelamento = default)
    {
        _logger.LogInformation("E-mail (modo Log, não enviado)\nPara: {Para}\nAssunto: {Assunto}\n{Texto}", m.Para, m.Assunto, m.Texto);
        return Task.CompletedTask;
    }
}

// Modo "Smtp": envia de verdade com MailKit (o SmtpClient do .NET não é mais recomendado pela Microsoft)
public class EmailSmtpService : IEmailService
{
    private readonly ConfiguracaoEmail _config;
    private readonly ILogger<EmailSmtpService> _logger;

    public EmailSmtpService(ConfiguracaoEmail config, ILogger<EmailSmtpService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task EnviarAsync(MensagemEmail m, CancellationToken cancelamento = default)
    {
        var remetente = !string.IsNullOrWhiteSpace(_config.Remetente) ? _config.Remetente : _config.Usuario
            ?? throw new InvalidOperationException("Configure Email:Remetente ou Email:Usuario.");
        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(_config.NomeRemetente, remetente));
        email.To.Add(MailboxAddress.Parse(m.Para));
        email.Subject = m.Assunto;
        email.Body = new BodyBuilder { TextBody = m.Texto, HtmlBody = m.Html }.ToMessageBody();

        using var smtp = new SmtpClient { Timeout = 15000 };
        // StartTls obriga a criptografia: se o servidor não oferecer, falha em vez de mandar a senha aberta
        await smtp.ConnectAsync(_config.Host, _config.Porta,
            _config.UsarStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancelamento);
        if (!string.IsNullOrEmpty(_config.Usuario))
            await smtp.AuthenticateAsync(_config.Usuario, _config.Senha ?? "", cancelamento);
        await smtp.SendAsync(new SendRequest(email), cancelamento); // MailKit 5: a mensagem vai dentro de um SendRequest
        await smtp.DisconnectAsync(true, cancelamento);
        _logger.LogInformation("E-mail enviado para {Para}: {Assunto}", m.Para, m.Assunto);
    }
}
