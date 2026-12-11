using ClosedXML.Excel;
using Minhaapi.models;

namespace Minhaapi.Services;

public interface IExcelService
{
    byte[] Vendas(List<VendaResponse> vendas, DateOnly de, DateOnly ate);
    byte[] Clientes(List<Cliente> clientes);
    byte[] Produtos(List<Produto> produtos);
}

// Planilhas .xlsx com o ClosedXML (licença MIT).
// Diferente do CSV, aqui cada célula tem um TIPO: valores vão como número (o Excel soma, ordena e
// filtra), datas como data. O "R$" é só o formato de exibição da célula, não faz parte do valor.
public class ExcelService : IExcelService
{
    // Tipo de cada coluna: define o formato da célula
    private enum Tipo { Texto, Inteiro, Dinheiro, Data, DataHora }

    private record Coluna(string Titulo, Tipo Tipo, bool Somar = false);

    // Formatos com separadores "invariantes": o Excel em português mostra "R$ 1.234,56" e "11/12/2026"
    private const string FormatoDinheiro = "\"R$\" #,##0.00";
    private const string FormatoData = "dd/mm/yyyy";
    private const string FormatoDataHora = "dd/mm/yyyy hh:mm";

    private static readonly XLColor Brasa = XLColor.FromHtml("#C2410C");
    private static readonly XLColor BrasaSuave = XLColor.FromHtml("#FDEDE4");

    public byte[] Vendas(List<VendaResponse> vendas, DateOnly de, DateOnly ate)
    {
        using var wb = new XLWorkbook();

        var colunas = new[]
        {
            new Coluna("Data", Tipo.Data), new Coluna("Número", Tipo.Texto), new Coluna("Ficha", Tipo.Inteiro),
            new Coluna("Cliente", Tipo.Texto), new Coluna("Status", Tipo.Texto), new Coluna("Aberta em", Tipo.DataHora),
            new Coluna("Paga em", Tipo.DataHora), new Coluna("Forma de pagamento", Tipo.Texto),
            new Coluna("Itens", Tipo.Inteiro, Somar: true), new Coluna("Total", Tipo.Dinheiro, Somar: true),
            new Coluna("Recebido", Tipo.Dinheiro, Somar: true), new Coluna("Troco", Tipo.Dinheiro, Somar: true),
            new Coluna("Operador", Tipo.Texto),
        };
        var linhas = vendas.Select(v => new object?[]
        {
            v.DataOperacional, v.NumeroFormatado, v.Ficha, v.ClienteNome ?? "Balcão", v.Status, v.AbertaEm,
            v.PagaEm, FormasPagamento.Rotulo(v.FormaPagamento), v.QuantidadeItens, v.Total, v.ValorRecebido, v.Troco,
            v.Operador,
        });
        // A soma da aba Vendas inclui todas as linhas filtradas (até canceladas); o faturamento fica no Resumo
        Tabela(wb.Worksheets.Add("Vendas"), colunas, linhas, rotuloTotal: "Soma das linhas");

        // Aba "Resumo": faturamento por forma de pagamento (só vendas pagas, a mesma regra do Painel)
        var ws = wb.Worksheets.Add("Resumo");
        ws.Cell(1, 1).Value = "Resumo das vendas";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Brasa);
        ws.Cell(2, 1).Value = de == ate ? $"Período: {de:dd/MM/yyyy}" : $"Período: {de:dd/MM/yyyy} a {ate:dd/MM/yyyy}";
        ws.Cell(3, 1).Value = "Faturamento considera só as vendas pagas; canceladas e estornadas aparecem à parte.";
        ws.Cell(3, 1).Style.Font.SetItalic();

        var pagas = vendas.Where(v => v.Status == StatusVenda.Paga).ToList();
        var porForma = pagas
            .GroupBy(v => FormasPagamento.Rotulo(v.FormaPagamento) ?? "—")
            .Select(g => new object?[] { g.Key, g.Count(), g.Sum(v => v.Total) })
            .OrderByDescending(l => (decimal)l[2]!);
        var fim = Tabela(ws, new[]
        {
            new Coluna("Forma de pagamento", Tipo.Texto), new Coluna("Vendas pagas", Tipo.Inteiro, Somar: true),
            new Coluna("Faturamento", Tipo.Dinheiro, Somar: true),
        }, porForma, linhaInicial: 5);

        // Ticket médio = faturamento ÷ vendas pagas, calculado pelo próprio Excel a partir da linha de total
        var linha = fim + 2;
        ws.Cell(linha, 1).Value = "Ticket médio";
        ws.Cell(linha, 3).FormulaA1 = $"IF(B{fim}=0,0,C{fim}/B{fim})";
        ws.Cell(linha, 3).Style.NumberFormat.Format = FormatoDinheiro;
        foreach (var (rotulo, status) in new[] { ("Canceladas", StatusVenda.Cancelada), ("Estornadas", StatusVenda.Estornada) })
        {
            linha++;
            var lista = vendas.Where(v => v.Status == status).ToList();
            ws.Cell(linha, 1).Value = rotulo;
            ws.Cell(linha, 2).Value = lista.Count;
            ws.Cell(linha, 3).Value = lista.Sum(v => v.Total);
            ws.Cell(linha, 3).Style.NumberFormat.Format = FormatoDinheiro;
        }
        ws.Range(fim + 2, 1, linha, 1).Style.Font.SetBold();
        ws.Column(1).Width = 24;
        ws.Columns(2, 3).Width = 16;

        return Salvar(wb);
    }

    public byte[] Clientes(List<Cliente> clientes)
    {
        using var wb = new XLWorkbook();
        var colunas = new[]
        {
            new Coluna("Nome", Tipo.Texto), new Coluna("Telefone", Tipo.Texto), new Coluna("E-mail", Tipo.Texto),
            new Coluna("CPF", Tipo.Texto), new Coluna("CEP", Tipo.Texto), new Coluna("Endereço", Tipo.Texto),
            new Coluna("Bairro", Tipo.Texto), new Coluna("Cidade", Tipo.Texto), new Coluna("Situação", Tipo.Texto),
        };
        var linhas = clientes.Select(c => new object?[]
        {
            c.Nome, c.Telefone, c.Email, c.Cpf, c.Cep, Endereco(c), c.Bairro, c.Cidade, c.Ativo ? "Ativo" : "Inativo",
        });
        Tabela(wb.Worksheets.Add("Clientes"), colunas, linhas, linhaDeTotal: false);
        return Salvar(wb);
    }

    public byte[] Produtos(List<Produto> produtos)
    {
        using var wb = new XLWorkbook();
        var colunas = new[]
        {
            new Coluna("Nome", Tipo.Texto), new Coluna("Categoria", Tipo.Texto), new Coluna("Preço", Tipo.Dinheiro),
            new Coluna("Proteínas incluídas", Tipo.Inteiro), new Coluna("Estoque", Tipo.Inteiro, Somar: true),
            new Coluna("Estoque mínimo", Tipo.Inteiro), new Coluna("Situação", Tipo.Texto),
        };
        var linhas = produtos.Select(p => new object?[]
        {
            p.Nome, CategoriaRotulo(p.Categoria), p.Preco, p.ProteinasIncluidas, p.Estoque, p.EstoqueMinimo,
            p.Ativo ? "Ativo" : "Inativo",
        });
        Tabela(wb.Worksheets.Add("Produtos"), colunas, linhas);
        return Salvar(wb);
    }

    // Escreve cabeçalho + linhas + (opcional) linha de totais com SOMA. Devolve o número da linha de totais
    // (ou da última linha, sem totais). O cabeçalho fica congelado e com filtro automático.
    private static int Tabela(IXLWorksheet ws, Coluna[] colunas, IEnumerable<object?[]> linhas,
        int linhaInicial = 1, bool linhaDeTotal = true, string rotuloTotal = "Total")
    {
        for (var c = 0; c < colunas.Length; c++)
            ws.Cell(linhaInicial, c + 1).Value = colunas[c].Titulo;
        var cabecalho = ws.Range(linhaInicial, 1, linhaInicial, colunas.Length);
        cabecalho.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Brasa);

        var linha = linhaInicial;
        foreach (var valores in linhas)
        {
            linha++;
            for (var c = 0; c < colunas.Length; c++)
                Escrever(ws.Cell(linha, c + 1), valores[c], colunas[c].Tipo);
        }
        var ultimaComDados = linha;

        if (linhaInicial == 1) ws.SheetView.FreezeRows(1);
        ws.Range(linhaInicial, 1, ultimaComDados, colunas.Length).SetAutoFilter();

        if (linhaDeTotal)
        {
            linha++;
            ws.Cell(linha, 1).Value = rotuloTotal;
            for (var c = 0; c < colunas.Length; c++)
            {
                if (!colunas[c].Somar) continue;
                var letra = XLHelper.GetColumnLetterFromNumber(c + 1);
                var celula = ws.Cell(linha, c + 1);
                // SUM no arquivo; o Excel em português mostra como SOMA
                celula.FormulaA1 = ultimaComDados > linhaInicial
                    ? $"SUM({letra}{linhaInicial + 1}:{letra}{ultimaComDados})"
                    : "0";
                if (colunas[c].Tipo == Tipo.Dinheiro) celula.Style.NumberFormat.Format = FormatoDinheiro;
            }
            var total = ws.Range(linha, 1, linha, colunas.Length);
            total.Style.Font.SetBold().Fill.SetBackgroundColor(BrasaSuave);
            total.Style.Border.SetTopBorder(XLBorderStyleValues.Thin).Border.SetTopBorderColor(Brasa);
        }

        // Largura pelo conteúdo, com folga para a setinha do filtro e um limite para textos longos
        foreach (var col in ws.Columns(1, colunas.Length))
        {
            col.AdjustToContents(linhaInicial, linha);
            col.Width = Math.Min(col.Width + 3, 45);
        }
        return linha;
    }

    // Cada valor vai com o tipo certo: número, data ou texto
    private static void Escrever(IXLCell celula, object? valor, Tipo tipo)
    {
        switch (valor)
        {
            case null:
                return;
            case decimal d:
                celula.Value = d;
                break;
            case int i:
                celula.Value = i;
                break;
            case DateOnly data:
                celula.Value = data.ToDateTime(TimeOnly.MinValue);
                break;
            case DateTime dataHora:
                celula.Value = dataHora;
                break;
            default:
                // Texto sempre como texto: "=..." digitado pelo usuário não vira fórmula,
                // e telefone/CPF/CEP não perdem o zero à esquerda
                celula.Value = valor.ToString();
                break;
        }
        celula.Style.NumberFormat.Format = tipo switch
        {
            Tipo.Dinheiro => FormatoDinheiro,
            Tipo.Data => FormatoData,
            Tipo.DataHora => FormatoDataHora,
            Tipo.Inteiro => "0",
            _ => "@",
        };
    }

    private static string? Endereco(Cliente c)
    {
        var partes = new[] { c.Logradouro, c.Numero }.Where(p => !string.IsNullOrWhiteSpace(p));
        var texto = string.Join(", ", partes);
        return texto.Length == 0 ? null : texto;
    }

    private static string CategoriaRotulo(string categoria) => categoria switch
    {
        Categorias.Refeicao => "Refeição",
        Categorias.Proteina => "Proteína",
        _ => categoria,
    };

    private static byte[] Salvar(XLWorkbook wb)
    {
        // Calcula as fórmulas antes de salvar: o arquivo já vai com os totais prontos
        // (inclusive para quem abre num visualizador que não recalcula)
        using var memoria = new MemoryStream();
        wb.SaveAs(memoria, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        return memoria.ToArray();
    }
}
