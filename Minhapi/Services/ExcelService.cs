// excelservice: gera as planilhas .xlsx (vendas, clientes e produtos) com a biblioteca closedxml (licenca mit).
//
// closedxml: cria e formata arquivos do excel
using ClosedXML.Excel;
// as classes do projeto (vendaresponse, cliente, produto...)
using Minhaapi.models;

// a "pasta" logica desta classe
namespace Minhaapi.Services;

// a interface: o que este service sabe fazer. cada metodo devolve os bytes do arquivo .xlsx
public interface IExcelService
{
    // planilha de vendas (com a aba resumo)
    byte[] Vendas(List<VendaResponse> vendas, DateOnly de, DateOnly ate);
    // planilha de clientes
    byte[] Clientes(List<Cliente> clientes);
    // planilha de produtos (com o estoque)
    byte[] Produtos(List<Produto> produtos);
}

// diferente do csv, aqui cada celula tem um tipo: valor vai como numero (o excel soma, ordena e
// filtra) e data como data. o "r$" e so o formato de exibicao da celula, nao faz parte do valor.
public class ExcelService : IExcelService
{
    // os tipos de coluna: cada um define o formato da celula
    // enum: uma lista fixa de opcoes
    private enum Tipo { Texto, Inteiro, Dinheiro, Data, DataHora }

    // record: uma classe pequena so com dados. cada coluna tem titulo, tipo e se entra na soma do total
    private record Coluna(string Titulo, Tipo Tipo, bool Somar = false);

    // formatos com separadores "invariantes": o excel em portugues mostra "r$ 1.234,56" e "11/12/2026"
    // dinheiro: o valor fica como numero, e o "r$" e so a forma de mostrar
    private const string FormatoDinheiro = "\"R$\" #,##0.00";
    // data: dia/mes/ano
    private const string FormatoData = "dd/mm/yyyy";
    // data e hora
    private const string FormatoDataHora = "dd/mm/yyyy hh:mm";

    // as cores da marca (as mesmas do site)
    private static readonly XLColor Brasa = XLColor.FromHtml("#C2410C");
    // cor clarinha da linha de totais
    private static readonly XLColor BrasaSuave = XLColor.FromHtml("#FDEDE4");

    // planilha de vendas: aba "vendas" com uma linha por venda e aba "resumo" com os totais
    public byte[] Vendas(List<VendaResponse> vendas, DateOnly de, DateOnly ate)
    {
        // cria o arquivo do excel na memoria. using: libera a memoria no fim
        using var wb = new XLWorkbook();

        // as colunas da aba vendas: titulo, tipo e se soma no total
        var colunas = new[]
        {
            new Coluna("Data", Tipo.Data), new Coluna("Número", Tipo.Texto), new Coluna("Ficha", Tipo.Inteiro),
            new Coluna("Cliente", Tipo.Texto), new Coluna("Status", Tipo.Texto), new Coluna("Aberta em", Tipo.DataHora),
            new Coluna("Paga em", Tipo.DataHora), new Coluna("Forma de pagamento", Tipo.Texto),
            new Coluna("Itens", Tipo.Inteiro, Somar: true), new Coluna("Total", Tipo.Dinheiro, Somar: true),
            new Coluna("Recebido", Tipo.Dinheiro, Somar: true), new Coluna("Troco", Tipo.Dinheiro, Somar: true),
            new Coluna("Operador", Tipo.Texto),
        };
        // cada venda vira uma linha, na mesma ordem das colunas acima
        var linhas = vendas.Select(v => new object?[]
        {
            v.DataOperacional, v.NumeroFormatado, v.Ficha, v.ClienteNome ?? "Balcão", v.Status, v.AbertaEm,
            v.PagaEm, FormasPagamento.Rotulo(v.FormaPagamento), v.QuantidadeItens, v.Total, v.ValorRecebido, v.Troco,
            v.Operador,
        });
        // escreve a aba vendas. a soma aqui inclui todas as linhas filtradas (ate canceladas); o faturamento fica no resumo
        Tabela(wb.Worksheets.Add("Vendas"), colunas, linhas, rotuloTotal: "Soma das linhas");

        // aba "resumo": faturamento por forma de pagamento (so vendas pagas, a mesma regra do painel)
        // cria a segunda aba
        var ws = wb.Worksheets.Add("Resumo");
        // titulo na celula a1 (linha 1, coluna 1)
        ws.Cell(1, 1).Value = "Resumo das vendas";
        // titulo em negrito, maior e na cor da marca
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Brasa);
        // o periodo na linha 2 (um dia so, ou "de ... a ...")
        ws.Cell(2, 1).Value = de == ate ? $"Período: {de:dd/MM/yyyy}" : $"Período: {de:dd/MM/yyyy} a {ate:dd/MM/yyyy}";
        // uma observacao na linha 3
        ws.Cell(3, 1).Value = "Faturamento considera só as vendas pagas; canceladas e estornadas aparecem à parte.";
        // observacao em italico
        ws.Cell(3, 1).Style.Font.SetItalic();

        // so as vendas pagas entram no faturamento
        var pagas = vendas.Where(v => v.Status == StatusVenda.Paga).ToList();
        // agrupa as pagas por forma de pagamento: nome, quantidade e soma
        var porForma = pagas
            // agrupa pelo nome da forma (pix, dinheiro...)
            .GroupBy(v => FormasPagamento.Rotulo(v.FormaPagamento) ?? "—")
            // cada grupo vira uma linha: forma, quantidade de vendas, soma dos totais
            .Select(g => new object?[] { g.Key, g.Count(), g.Sum(v => v.Total) })
            // ordena da forma que mais faturou para a que menos faturou
            .OrderByDescending(l => (decimal)l[2]!);
        // escreve a tabela do resumo a partir da linha 5 e guarda o numero da linha de total
        var fim = Tabela(ws, new[]
        {
            new Coluna("Forma de pagamento", Tipo.Texto), new Coluna("Vendas pagas", Tipo.Inteiro, Somar: true),
            new Coluna("Faturamento", Tipo.Dinheiro, Somar: true),
        }, porForma, linhaInicial: 5);

        // ticket medio = faturamento / vendas pagas, calculado pelo proprio excel a partir da linha de total
        // duas linhas abaixo do total
        var linha = fim + 2;
        // o rotulo
        ws.Cell(linha, 1).Value = "Ticket médio";
        // a formula: se nao tem venda, 0; senao, faturamento / quantidade
        ws.Cell(linha, 3).FormulaA1 = $"IF(B{fim}=0,0,C{fim}/B{fim})";
        // mostra em reais
        ws.Cell(linha, 3).Style.NumberFormat.Format = FormatoDinheiro;
        // uma linha para as canceladas e outra para as estornadas
        foreach (var (rotulo, status) in new[] { ("Canceladas", StatusVenda.Cancelada), ("Estornadas", StatusVenda.Estornada) })
        {
            // desce uma linha
            linha++;
            // as vendas com aquele status
            var lista = vendas.Where(v => v.Status == status).ToList();
            // rotulo, quantidade e valor
            ws.Cell(linha, 1).Value = rotulo;
            ws.Cell(linha, 2).Value = lista.Count;
            ws.Cell(linha, 3).Value = lista.Sum(v => v.Total);
            ws.Cell(linha, 3).Style.NumberFormat.Format = FormatoDinheiro;
        }
        // os rotulos em negrito
        ws.Range(fim + 2, 1, linha, 1).Style.Font.SetBold();
        // larguras das colunas do resumo
        ws.Column(1).Width = 24;
        ws.Columns(2, 3).Width = 16;

        // transforma a planilha em bytes para o download
        return Salvar(wb);
    }

    // planilha de clientes (sem linha de total, nao tem o que somar)
    public byte[] Clientes(List<Cliente> clientes)
    {
        // cria o arquivo na memoria
        using var wb = new XLWorkbook();
        // as colunas: tudo texto (telefone e cpf como texto para nao perder o zero da frente)
        var colunas = new[]
        {
            new Coluna("Nome", Tipo.Texto), new Coluna("Telefone", Tipo.Texto), new Coluna("E-mail", Tipo.Texto),
            new Coluna("CPF", Tipo.Texto), new Coluna("CEP", Tipo.Texto), new Coluna("Endereço", Tipo.Texto),
            new Coluna("Bairro", Tipo.Texto), new Coluna("Cidade", Tipo.Texto), new Coluna("Situação", Tipo.Texto),
        };
        // cada cliente vira uma linha
        var linhas = clientes.Select(c => new object?[]
        {
            c.Nome, c.Telefone, c.Email, c.Cpf, c.Cep, Endereco(c), c.Bairro, c.Cidade, c.Ativo ? "Ativo" : "Inativo",
        });
        // escreve a tabela, sem linha de total
        Tabela(wb.Worksheets.Add("Clientes"), colunas, linhas, linhaDeTotal: false);
        // devolve os bytes
        return Salvar(wb);
    }

    // planilha de produtos, com o estoque
    public byte[] Produtos(List<Produto> produtos)
    {
        // cria o arquivo na memoria
        using var wb = new XLWorkbook();
        // as colunas: o preco em reais e o estoque somado no total
        var colunas = new[]
        {
            new Coluna("Nome", Tipo.Texto), new Coluna("Categoria", Tipo.Texto), new Coluna("Preço", Tipo.Dinheiro),
            new Coluna("Proteínas incluídas", Tipo.Inteiro), new Coluna("Estoque", Tipo.Inteiro, Somar: true),
            new Coluna("Estoque mínimo", Tipo.Inteiro), new Coluna("Situação", Tipo.Texto),
        };
        // cada produto vira uma linha
        var linhas = produtos.Select(p => new object?[]
        {
            p.Nome, CategoriaRotulo(p.Categoria), p.Preco, p.ProteinasIncluidas, p.Estoque, p.EstoqueMinimo,
            p.Ativo ? "Ativo" : "Inativo",
        });
        // escreve a tabela (com a linha de total)
        Tabela(wb.Worksheets.Add("Produtos"), colunas, linhas);
        // devolve os bytes
        return Salvar(wb);
    }

    // escreve cabecalho + linhas + (opcional) linha de totais com soma. devolve o numero da ultima linha.
    // o cabecalho fica congelado e com filtro automatico.
    private static int Tabela(IXLWorksheet ws, Coluna[] colunas, IEnumerable<object?[]> linhas,
        int linhaInicial = 1, bool linhaDeTotal = true, string rotuloTotal = "Total")
    {
        // escreve os titulos das colunas na primeira linha da tabela
        for (var c = 0; c < colunas.Length; c++)
            ws.Cell(linhaInicial, c + 1).Value = colunas[c].Titulo;
        // a faixa de celulas do cabecalho
        var cabecalho = ws.Range(linhaInicial, 1, linhaInicial, colunas.Length);
        // cabecalho em negrito, letra branca e fundo na cor da marca
        cabecalho.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Brasa);

        // comeca na linha do cabecalho e vai descendo
        var linha = linhaInicial;
        // para cada linha de dados
        foreach (var valores in linhas)
        {
            // desce uma linha
            linha++;
            // escreve cada valor na sua coluna, com o tipo certo
            for (var c = 0; c < colunas.Length; c++)
                Escrever(ws.Cell(linha, c + 1), valores[c], colunas[c].Tipo);
        }
        // guarda a ultima linha com dados (para a formula de soma)
        var ultimaComDados = linha;

        // congela a primeira linha: o cabecalho fica sempre visivel ao rolar
        if (linhaInicial == 1) ws.SheetView.FreezeRows(1);
        // liga o filtro automatico (as setinhas no cabecalho)
        ws.Range(linhaInicial, 1, ultimaComDados, colunas.Length).SetAutoFilter();

        // linha de totais (se pediu)
        if (linhaDeTotal)
        {
            // desce uma linha
            linha++;
            // o rotulo na primeira coluna ("total" ou "soma das linhas")
            ws.Cell(linha, 1).Value = rotuloTotal;
            // para cada coluna
            for (var c = 0; c < colunas.Length; c++)
            {
                // so as colunas marcadas para somar
                if (!colunas[c].Somar) continue;
                // a letra da coluna (1 = a, 2 = b...)
                var letra = XLHelper.GetColumnLetterFromNumber(c + 1);
                // a celula do total
                var celula = ws.Cell(linha, c + 1);
                // a formula: sum(j2:j273) no arquivo; o excel em portugues mostra como soma. sem dados, 0.
                celula.FormulaA1 = ultimaComDados > linhaInicial
                    ? $"SUM({letra}{linhaInicial + 1}:{letra}{ultimaComDados})"
                    : "0";
                // se a coluna e dinheiro, mostra em reais
                if (colunas[c].Tipo == Tipo.Dinheiro) celula.Style.NumberFormat.Format = FormatoDinheiro;
            }
            // a faixa da linha de total
            var total = ws.Range(linha, 1, linha, colunas.Length);
            // em negrito e com fundo clarinho
            total.Style.Font.SetBold().Fill.SetBackgroundColor(BrasaSuave);
            // uma linha fina em cima, na cor da marca
            total.Style.Border.SetTopBorder(XLBorderStyleValues.Thin).Border.SetTopBorderColor(Brasa);
        }

        // largura pelo conteudo, com folga para a setinha do filtro e um limite para textos longos
        // para cada coluna da tabela
        foreach (var col in ws.Columns(1, colunas.Length))
        {
            // ajusta a largura ao maior texto da coluna
            col.AdjustToContents(linhaInicial, linha);
            // soma 3 de folga e limita em 45
            col.Width = Math.Min(col.Width + 3, 45);
        }
        // devolve o numero da ultima linha
        return linha;
    }

    // escreve um valor na celula com o tipo certo: numero, data ou texto
    private static void Escrever(IXLCell celula, object? valor, Tipo tipo)
    {
        // olha o tipo do valor
        switch (valor)
        {
            // vazio: deixa a celula em branco
            case null:
                return;
            // decimal (dinheiro): grava como numero
            case decimal d:
                celula.Value = d;
                break;
            // inteiro: grava como numero
            case int i:
                celula.Value = i;
                break;
            // so data: grava como data (meia-noite)
            case DateOnly data:
                celula.Value = data.ToDateTime(TimeOnly.MinValue);
                break;
            // data e hora: grava como data
            case DateTime dataHora:
                celula.Value = dataHora;
                break;
            default:
                // qualquer outro valor vai como texto: "=..." digitado pelo usuario nao vira formula,
                // e telefone, cpf e cep nao perdem o zero a esquerda
                celula.Value = valor.ToString();
                break;
        }
        // o formato de exibicao da celula, de acordo com o tipo da coluna
        celula.Style.NumberFormat.Format = tipo switch
        {
            // r$ 1.234,56
            Tipo.Dinheiro => FormatoDinheiro,
            // 11/12/2026
            Tipo.Data => FormatoData,
            // 11/12/2026 18:30
            Tipo.DataHora => FormatoDataHora,
            // numero inteiro
            Tipo.Inteiro => "0",
            // "@" = texto
            _ => "@",
        };
    }

    // junta rua e numero ("rua das acacias, 120"); vazio se nao tiver
    private static string? Endereco(Cliente c)
    {
        // pega so as partes preenchidas
        var partes = new[] { c.Logradouro, c.Numero }.Where(p => !string.IsNullOrWhiteSpace(p));
        // junta com virgula
        var texto = string.Join(", ", partes);
        // devolve null se ficou vazio
        return texto.Length == 0 ? null : texto;
    }

    // troca o nome da categoria do banco (sem acento) pelo nome com acento
    private static string CategoriaRotulo(string categoria) => categoria switch
    {
        Categorias.Refeicao => "Refeição",
        Categorias.Proteina => "Proteína",
        _ => categoria,
    };

    // salva a planilha num bloco de memoria e devolve os bytes
    private static byte[] Salvar(XLWorkbook wb)
    {
        // calcula as formulas antes de salvar: o arquivo ja vai com os totais prontos
        // (inclusive para quem abre num programa que nao recalcula). memorystream: um "arquivo" na memoria
        using var memoria = new MemoryStream();
        wb.SaveAs(memoria, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        // devolve os bytes do arquivo
        return memoria.ToArray();
    }
}
