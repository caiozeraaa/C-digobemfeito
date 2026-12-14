using Microsoft.AspNetCore.SignalR;
using Minhaapi.Hubs;
using Minhaapi.models;

namespace Minhaapi.Services;

// o que vai para o navegador: o tipo do evento e uma frase pronta para o aviso na tela
public record AvisoPainel(string Tipo, string Mensagem);

public interface INotificacaoService
{
    void VendaPaga(VendaResponse venda);
    void VendaCancelada(VendaResponse venda);
    void VendaEstornada(VendaResponse venda);
    void EstoqueMinimo(Produto bebida);
}

// avisa os paineis abertos (signalr) de que os numeros mudaram.
// e chamado depois do commit: o painel so recarrega quando o dado ja esta gravado no banco.
public class NotificacaoService : INotificacaoService
{
    private readonly IHubContext<PainelHub> _hub;
    private readonly ILogger<NotificacaoService> _logger;

    public NotificacaoService(IHubContext<PainelHub> hub, ILogger<NotificacaoService> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public void VendaPaga(VendaResponse v)
        => Enviar("VendaPaga", $"Venda {v.NumeroFormatado} paga: {Moeda(v.Total)} em {FormasPagamento.Rotulo(v.FormaPagamento)}");

    public void VendaCancelada(VendaResponse v)
        => Enviar("VendaCancelada", $"Atendimento {v.NumeroFormatado} cancelado por {v.CanceladaPor ?? "—"}");

    public void VendaEstornada(VendaResponse v)
        => Enviar("VendaEstornada", $"Venda {v.NumeroFormatado} estornada: {Moeda(v.Total)}");

    public void EstoqueMinimo(Produto p)
        => Enviar("EstoqueMinimo", $"{p.Nome} chegou ao estoque mínimo ({p.Estoque} em estoque)");

    private void Enviar(string tipo, string mensagem)
    {
        // se o aviso falhar, a venda nao pode falhar junto (ela ja foi gravada).
        // por isso o erro so vai para o log.
        try
        {
            _hub.Clients.All.SendAsync("PainelAtualizado", new AvisoPainel(tipo, mensagem)).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Não foi possível avisar o painel ({Tipo}).", tipo);
        }
    }

    private static string Moeda(decimal valor) => valor.ToString("C", new System.Globalization.CultureInfo("pt-BR"));
}
