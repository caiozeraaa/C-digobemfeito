using System.Globalization;
using System.Net;
using System.Text;
using Minhaapi.models;

namespace Minhaapi.Services;

public interface IEmailVendaService
{
    void Comprovante(VendaResponse venda, string emailCliente);
    void AlertaCancelamento(VendaResponse venda);
    void AlertaEstorno(VendaResponse venda);
}

// Monta os e-mails da venda e coloca na fila (o envio é em segundo plano, ver FilaDeEmails).
// Chamado pelo VendaService DEPOIS do Commit.
public class EmailVendaService : IEmailVendaService
{
    private static readonly CultureInfo PtBr = new("pt-BR");
    private readonly IFilaDeEmails _fila;
    private readonly ConfiguracaoEmail _config;
    private readonly ILogger<EmailVendaService> _logger;

    public EmailVendaService(IFilaDeEmails fila, ConfiguracaoEmail config, ILogger<EmailVendaService> logger)
    {
        _fila = fila;
        _config = config;
        _logger = logger;
    }

    // Comprovante para o cliente: itens, total e forma de pagamento
    public void Comprovante(VendaResponse v, string emailCliente)
    {
        var itens = v.Itens.Where(i => !i.Removido).ToList();
        var primeiroNome = (v.ClienteNome ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "cliente";
        var quando = $"{v.PagaEm:dd/MM/yyyy} às {v.PagaEm:HH:mm}";
        var pagamento = FormasPagamento.Rotulo(v.FormaPagamento)
            + (v.ValorRecebido is decimal recebido ? $" · Recebido {Moeda(recebido)} · Troco {Moeda(v.Troco ?? 0)}" : "");

        var texto = new StringBuilder()
            .AppendLine($"Olá, {primeiroNome}!")
            .AppendLine($"Obrigado pela visita. Este é o comprovante da venda {v.NumeroFormatado} de {quando}.")
            .AppendLine();
        foreach (var i in itens) texto.AppendLine($"{i.Quantidade}× {NomeDoItem(i)} .... {Moeda(i.Subtotal)}");
        texto.AppendLine().AppendLine($"Total: {Moeda(v.Total)}").AppendLine($"Pagamento: {pagamento}");

        var linhas = string.Concat(itens.Select(i =>
            $"<tr><td style=\"padding:6px 0\">{i.Quantidade}× {H(NomeDoItem(i))}</td>" +
            $"<td style=\"padding:6px 0;text-align:right\">{Moeda(i.Subtotal)}</td></tr>"));
        var html = Moldura($"Comprovante da venda {v.NumeroFormatado}",
            $"<p>Olá, {H(primeiroNome)}!</p><p>Obrigado pela visita. Este é o comprovante da venda " +
            $"<strong>{v.NumeroFormatado}</strong> de {quando}.</p>" +
            $"<table style=\"width:100%;border-collapse:collapse;font-size:15px\">{linhas}" +
            $"<tr><td style=\"padding:10px 0;border-top:2px solid #E7DDD1\"><strong>Total</strong></td>" +
            $"<td style=\"padding:10px 0;border-top:2px solid #E7DDD1;text-align:right;color:#C2410C\"><strong>{Moeda(v.Total)}</strong></td></tr></table>" +
            $"<p style=\"color:#78716C\">Pagamento: {H(pagamento)}</p>");

        _fila.Enfileirar(new MensagemEmail(emailCliente, $"Sabor e Brasa · Comprovante da venda {v.NumeroFormatado}", texto.ToString(), html));
    }

    // Alerta para o administrador. Cancelamento de atendimento vazio não gera alerta (não houve perda).
    public void AlertaCancelamento(VendaResponse v)
    {
        if (v.QuantidadeItens == 0 && v.Total == 0) return;
        Alerta($"Atendimento {v.NumeroFormatado} cancelado ({Moeda(v.Total)})", new()
        {
            ["Atendimento"] = $"{v.NumeroFormatado}" + (v.Ficha is int f ? $" · ficha {f}" : ""),
            ["Valor"] = Moeda(v.Total),
            ["Quando"] = $"{v.CanceladaEm:dd/MM/yyyy HH:mm}",
            ["Cancelado por"] = v.CanceladaPor ?? "—",
            ["Autorizado por"] = v.CancelamentoAutorizadoPor ?? "—",
            ["Motivo"] = v.MotivoCancelamento ?? "—",
        });
    }

    public void AlertaEstorno(VendaResponse v)
    {
        var e = v.Estorno;
        Alerta($"Venda {v.NumeroFormatado} estornada ({Moeda(e?.Valor ?? v.Total)})", new()
        {
            ["Venda"] = $"{v.NumeroFormatado} de {v.DataOperacional:dd/MM/yyyy}",
            ["Valor"] = $"{Moeda(e?.Valor ?? v.Total)} em {FormasPagamento.Rotulo(v.FormaPagamento)}",
            ["Quando"] = $"{e?.CriadoEm:dd/MM/yyyy HH:mm}",
            ["Pedido por"] = e?.SolicitadoPor ?? "—",
            ["Autorizado por"] = e?.AutorizadoPor ?? "—",
            ["Motivo"] = e?.Motivo ?? "—",
            ["Bebidas voltaram ao estoque"] = e?.DevolveuEstoque == true ? "Sim" : "Não",
        });
    }

    private void Alerta(string assunto, Dictionary<string, string> campos)
    {
        if (string.IsNullOrWhiteSpace(_config.EmailAdministrador))
        {
            _logger.LogInformation("Alerta não enviado: Email:EmailAdministrador não configurado ({Assunto}).", assunto);
            return;
        }
        var texto = string.Join("\n", campos.Select(c => $"{c.Key}: {c.Value}"));
        var linhas = string.Concat(campos.Select(c =>
            $"<tr><td style=\"padding:5px 12px 5px 0;color:#78716C;white-space:nowrap\">{H(c.Key)}</td><td style=\"padding:5px 0\">{H(c.Value)}</td></tr>"));
        var html = Moldura("⚠️ " + assunto, $"<table style=\"border-collapse:collapse;font-size:15px\">{linhas}</table>");
        _fila.Enfileirar(new MensagemEmail(_config.EmailAdministrador, "Sabor e Brasa · " + assunto, texto, html));
    }

    // "Refeição no local (4 proteínas)"
    private static string NomeDoItem(ItemVendaResponse i)
        => i.Proteinas is int p ? $"{i.Nome} ({p} {(p == 1 ? "proteína" : "proteínas")})" : i.Nome;

    // Cabeçalho e rodapé com as cores da marca. CSS inline porque os leitores de e-mail ignoram <style>.
    private static string Moldura(string titulo, string corpo)
        => "<div style=\"font-family:Arial,sans-serif;max-width:520px;margin:auto;color:#1C1917\">" +
           "<div style=\"background:#1F1B18;color:#fff;padding:18px 22px;border-radius:12px 12px 0 0\">" +
           "<strong style=\"font-size:18px\">Sabor e <span style=\"color:#F97316\">Brasa</span></strong></div>" +
           $"<div style=\"border:1px solid #E7DDD1;border-top:0;padding:20px 22px;border-radius:0 0 12px 12px\"><h2 style=\"margin-top:0;font-size:18px\">{H(titulo)}</h2>{corpo}</div>" +
           "<p style=\"color:#A8A29E;font-size:12px;text-align:center\">E-mail automático do sistema Sabor e Brasa.</p></div>";

    // Nome do cliente, motivo etc. foram digitados por pessoas: escapamos para não virar HTML
    private static string H(string texto) => WebUtility.HtmlEncode(texto);

    private static string Moeda(decimal valor) => valor.ToString("C", PtBr);
}
