using System.Threading.Channels;

namespace Minhaapi.Services;

public interface IFilaDeEmails
{
    void Enfileirar(MensagemEmail mensagem);
}

// Fila de e-mails da venda, enviada em segundo plano.
// Por quê: falar com o Gmail leva 1 a 3 segundos. Se o envio fosse dentro do "Pagar",
// o caixa ficaria esperando, e uma falha no Gmail derrubaria a venda. Aqui o Pagar só
// coloca a mensagem na fila (instantâneo) e este serviço envia depois, registrando erro no log.
public class FilaDeEmails : BackgroundService, IFilaDeEmails
{
    private readonly Channel<MensagemEmail> _canal = Channel.CreateUnbounded<MensagemEmail>();
    private readonly IEmailService _email;
    private readonly ILogger<FilaDeEmails> _logger;

    public FilaDeEmails(IEmailService email, ILogger<FilaDeEmails> logger)
    {
        _email = email;
        _logger = logger;
    }

    public void Enfileirar(MensagemEmail mensagem) => _canal.Writer.TryWrite(mensagem);

    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        await foreach (var mensagem in _canal.Reader.ReadAllAsync(parar))
        {
            try
            {
                await _email.EnviarAsync(mensagem, parar);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Só log: a venda já foi gravada e continua valendo
                _logger.LogError(ex, "Falha ao enviar e-mail para {Para} ({Assunto}).", mensagem.Para, mensagem.Assunto);
            }
        }
    }
}
