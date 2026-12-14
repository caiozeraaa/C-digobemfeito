using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Minhaapi.Services;

// secao "email" do appsettings. a senha fica so no appsettings.development.json (fora do git).
// trocar de gmail para outro provedor (brevo, por exemplo) e so mudar estes valores.
public class ConfiguracaoEmail
{
    public string Modo { get; set; } = "Log";          // "log" (nao envia, escreve no console) ou "smtp"
    public string Host { get; set; } = "smtp.gmail.com";
    public int Porta { get; set; } = 587;
    public bool UsarStartTls { get; set; } = true;     // gmail na 587 exige starttls
    public string? Usuario { get; set; }
    public string? Senha { get; set; }                 // no gmail: "senha de app", nao a senha da conta
    public string? Remetente { get; set; }
    public string NomeRemetente { get; set; } = "Sabor e Brasa";
    public string? EmailAdministrador { get; set; }     // recebe os alertas de cancelamento e estorno

    public bool EnviaDeVerdade => string.Equals(Modo, "Smtp", StringComparison.OrdinalIgnoreCase);
}

// texto simples (aparece no modo log e em leitores de e-mail sem html) + versao html
public record MensagemEmail(string Para, string Assunto, string Texto, string Html);

// a unica abstracao de e-mail do sistema: usada pela venda (comprovante e alertas) e pelo 2fa
public interface IEmailService
{
    Task EnviarAsync(MensagemEmail mensagem, CancellationToken cancelamento = default);
}

// modo "log": nao envia nada, escreve o e-mail no console da api.
// e a reserva da demonstracao: se a rede da sala bloquear o gmail, troca-se so o modo.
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

// modo "smtp": envia de verdade com mailkit (o smtpclient do .net nao e mais recomendado pela microsoft)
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
        // starttls obriga a criptografia: se o servidor nao oferecer, falha em vez de mandar a senha aberta
        await smtp.ConnectAsync(_config.Host, _config.Porta,
            _config.UsarStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancelamento);
        if (!string.IsNullOrEmpty(_config.Usuario))
            await smtp.AuthenticateAsync(_config.Usuario, _config.Senha ?? "", cancelamento);
        await smtp.SendAsync(new SendRequest(email), cancelamento); // mailkit 5: a mensagem vai dentro de um sendrequest
        await smtp.DisconnectAsync(true, cancelamento);
        _logger.LogInformation("E-mail enviado para {Para}: {Assunto}", m.Para, m.Assunto);
    }
}
