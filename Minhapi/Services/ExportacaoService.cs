using System.Globalization;
using System.Text;
using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

// Arquivo pronto para download: o controller só devolve isto com File(...)
public record ArquivoCsv(byte[] Conteudo, string NomeArquivo);

public interface IExportacaoService
{
    ArquivoCsv Vendas(FiltroVendas filtro);
    ArquivoCsv Perdas(string? periodo);
}

// Exportação em CSV no formato que o Excel em português abre direto (seção Fase 6):
// separador ";" (a vírgula já é o separador decimal no Brasil), decimais com vírgula
// e BOM UTF-8 (sem ele o Excel abre "Refeição" como "RefeiÃ§Ã£o").
public class ExportacaoService : IExportacaoService
{
    private readonly IVendaService _vendas;
    private readonly IPainelService _painel;

    public ExportacaoService(IVendaService vendas, IPainelService painel)
    {
        _vendas = vendas;
        _painel = painel;
    }

    public ArquivoCsv Vendas(FiltroVendas filtro)
    {
        filtro.Limite = null; // a tela mostra até 300; o arquivo leva o período inteiro
        var vendas = _vendas.Listar(filtro).OrderBy(v => v.AbertaEm).ToList();

        var csv = new GeradorCsv();
        csv.Linha("Data", "Número", "Ficha", "Cliente", "Status", "Aberta às", "Paga às", "Forma de pagamento",
                  "Itens", "Total (R$)", "Recebido (R$)", "Troco (R$)", "Operador");
        foreach (var v in vendas)
            csv.Linha(
                v.DataOperacional.ToString("dd/MM/yyyy"),
                v.NumeroFormatado,
                v.Ficha?.ToString(),
                v.ClienteNome ?? "Balcão",
                v.Status,
                v.AbertaEm.ToString("HH:mm"),
                v.PagaEm?.ToString("HH:mm"),
                RotuloForma(v.FormaPagamento),
                v.QuantidadeItens.ToString(),
                GeradorCsv.Dinheiro(v.Total),
                GeradorCsv.Dinheiro(v.ValorRecebido),
                GeradorCsv.Dinheiro(v.Troco),
                v.Operador);

        return new ArquivoCsv(csv.ParaBytes(), $"vendas_{filtro.De:yyyy-MM-dd}_a_{filtro.Ate:yyyy-MM-dd}.csv");
    }

    public ArquivoCsv Perdas(string? periodo)
    {
        var (de, ate) = PainelService.Intervalo(periodo);
        var perdas = _painel.Perdas(de, ate);

        var csv = new GeradorCsv();
        csv.Linha("Data", "Hora", "Operador", "Tipo", "Descrição", "Momento", "Motivo", "Autorizado por", "Valor (R$)");
        foreach (var o in perdas.Ocorrencias.OrderBy(o => o.Hora))
            csv.Linha(
                o.Hora.ToString("dd/MM/yyyy"),
                o.Hora.ToString("HH:mm"),
                o.Operador,
                o.Tipo,
                o.Descricao,
                o.AposReceber ? "Depois do Receber" : "Antes do Receber",
                o.Motivo,
                o.AutorizadoPor,
                GeradorCsv.Dinheiro(o.Valor));

        return new ArquivoCsv(csv.ParaBytes(), $"perdas_{de:yyyy-MM-dd}_a_{ate:yyyy-MM-dd}.csv");
    }

    private static string? RotuloForma(string? forma) => forma switch
    {
        FormasPagamento.Debito => "Débito",
        FormasPagamento.Credito => "Crédito",
        _ => forma,
    };
}

// Monta o texto do CSV linha a linha
public class GeradorCsv
{
    private static readonly CultureInfo PtBr = new("pt-BR");
    private readonly StringBuilder _texto = new();

    public void Linha(params string?[] campos)
        => _texto.Append(string.Join(';', campos.Select(Escapar))).Append("\r\n");

    // 37.5m → "37,50" (sem "R$" e sem ponto de milhar, para o Excel tratar como número)
    public static string? Dinheiro(decimal? valor) => valor?.ToString("0.00", PtBr);

    // Campo com ; aspas ou quebra de linha vai entre aspas, e aspas internas viram "" (regra do CSV).
    // Campo começando com = + - @ ganha um ' na frente: assim o Excel não executa como fórmula
    // um texto digitado pelo usuário (motivo, nome do cliente).
    private static string Escapar(string? campo)
    {
        if (string.IsNullOrEmpty(campo)) return string.Empty;
        if ("=+-@".Contains(campo[0])) campo = "'" + campo;
        return campo.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0
            ? "\"" + campo.Replace("\"", "\"\"") + "\""
            : campo;
    }

    // UTF-8 COM BOM: os 3 bytes EF BB BF no início avisam o Excel que o arquivo é UTF-8
    public byte[] ParaBytes()
    {
        var utf8ComBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return utf8ComBom.GetPreamble().Concat(utf8ComBom.GetBytes(_texto.ToString())).ToArray();
    }
}
