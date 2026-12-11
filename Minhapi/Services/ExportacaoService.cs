using System.Globalization;
using System.Text;
using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

// Arquivo pronto para download: o controller só devolve isto com File(...)
public record ArquivoExportado(byte[] Conteudo, string NomeArquivo, string TipoConteudo = TiposArquivo.Csv);

public static class TiposArquivo
{
    public const string Csv = "text/csv; charset=utf-8";
    public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
}

public interface IExportacaoService
{
    ArquivoExportado Vendas(FiltroVendas filtro, string? formato = null);
    ArquivoExportado Perdas(string? periodo);
    ArquivoExportado Clientes(string? busca, bool apenasAtivos, string? formato);
    ArquivoExportado Produtos(string? categoria, bool apenasAtivos, string? formato);
}

// Exportação em CSV no formato que o Excel em português abre direto (seção Fase 6):
// separador ";" (a vírgula já é o separador decimal no Brasil), decimais com vírgula
// e BOM UTF-8 (sem ele o Excel abre "Refeição" como "RefeiÃ§Ã£o").
public class ExportacaoService : IExportacaoService
{
    private readonly IVendaService _vendas;
    private readonly IPainelService _painel;
    private readonly IClienteService _clientes;
    private readonly IProdutoService _produtos;
    private readonly IExcelService _excel;

    public ExportacaoService(IVendaService vendas, IPainelService painel, IClienteService clientes,
        IProdutoService produtos, IExcelService excel)
    {
        _vendas = vendas;
        _painel = painel;
        _clientes = clientes;
        _produtos = produtos;
        _excel = excel;
    }

    // ?formato=csv (padrão, como antes) ou ?formato=xlsx (Excel)
    private static bool EhExcel(string? formato) => formato?.Trim().ToLowerInvariant() switch
    {
        null or "" or "csv" => false,
        "xlsx" or "excel" => true,
        _ => throw new ArgumentException("Formato inválido. Use csv ou xlsx."),
    };

    public ArquivoExportado Vendas(FiltroVendas filtro, string? formato = null)
    {
        var excel = EhExcel(formato);
        filtro.Limite = null; // a tela mostra até 300; o arquivo leva o período inteiro
        var vendas = _vendas.Listar(filtro).OrderBy(v => v.AbertaEm).ToList();
        var nome = $"vendas_{filtro.De:yyyy-MM-dd}_a_{filtro.Ate:yyyy-MM-dd}";

        // Listar já preencheu De/Ate quando vieram vazios (padrão: hoje)
        if (excel)
            return new ArquivoExportado(_excel.Vendas(vendas, filtro.De!.Value, filtro.Ate!.Value), nome + ".xlsx", TiposArquivo.Xlsx);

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
                FormasPagamento.Rotulo(v.FormaPagamento),
                v.QuantidadeItens.ToString(),
                GeradorCsv.Dinheiro(v.Total),
                GeradorCsv.Dinheiro(v.ValorRecebido),
                GeradorCsv.Dinheiro(v.Troco),
                v.Operador);

        return new ArquivoExportado(csv.ParaBytes(), nome + ".csv");
    }

    public ArquivoExportado Clientes(string? busca, bool apenasAtivos, string? formato)
    {
        var excel = EhExcel(formato);
        var clientes = _clientes.Listar(busca, apenasAtivos).OrderBy(c => c.Nome).ToList();
        var nome = $"clientes_{DateTime.Now:yyyy-MM-dd}";
        if (excel) return new ArquivoExportado(_excel.Clientes(clientes), nome + ".xlsx", TiposArquivo.Xlsx);

        var csv = new GeradorCsv();
        csv.Linha("Nome", "Telefone", "E-mail", "CPF", "CEP", "Endereço", "Bairro", "Cidade", "Situação");
        foreach (var c in clientes)
            csv.Linha(c.Nome, c.Telefone, c.Email, c.Cpf, c.Cep,
                string.Join(", ", new[] { c.Logradouro, c.Numero }.Where(p => !string.IsNullOrWhiteSpace(p))),
                c.Bairro, c.Cidade, c.Ativo ? "Ativo" : "Inativo");
        return new ArquivoExportado(csv.ParaBytes(), nome + ".csv");
    }

    public ArquivoExportado Produtos(string? categoria, bool apenasAtivos, string? formato)
    {
        var excel = EhExcel(formato);
        var produtos = _produtos.Listar(categoria, apenasAtivos).OrderBy(p => p.Categoria).ThenBy(p => p.Nome).ToList();
        var nome = $"produtos_{DateTime.Now:yyyy-MM-dd}";
        if (excel) return new ArquivoExportado(_excel.Produtos(produtos), nome + ".xlsx", TiposArquivo.Xlsx);

        var csv = new GeradorCsv();
        csv.Linha("Nome", "Categoria", "Preço (R$)", "Proteínas incluídas", "Estoque", "Estoque mínimo", "Situação");
        foreach (var p in produtos)
            csv.Linha(p.Nome, p.Categoria, GeradorCsv.Dinheiro(p.Preco), p.ProteinasIncluidas?.ToString(),
                p.Estoque?.ToString(), p.EstoqueMinimo?.ToString(), p.Ativo ? "Ativo" : "Inativo");
        return new ArquivoExportado(csv.ParaBytes(), nome + ".csv");
    }

    public ArquivoExportado Perdas(string? periodo)
    {
        var (de, ate) = _painel.Intervalo(periodo);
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

        return new ArquivoExportado(csv.ParaBytes(), $"perdas_{de:yyyy-MM-dd}_a_{ate:yyyy-MM-dd}.csv");
    }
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
