using System.Globalization;
using Minhaapi.models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Minhaapi.Services;

public interface IPdfService
{
    byte[] Comprovante(VendaResponse venda);
    byte[] ResumoVendas(ResumoVendas resumo);
}

// Gera os PDFs com o QuestPDF: o documento é descrito em C# (linhas, colunas, tabelas)
// e o GeneratePdf() devolve os bytes, que o controller entrega com File(...).
// Gerar no backend garante o mesmo arquivo para qualquer navegador, com os dados conferidos pelo servidor.
public class PdfService : IPdfService
{
    // pt-BR: "R$ 1.234,56" e datas dd/MM/yyyy
    private static readonly CultureInfo PtBr = new("pt-BR");

    // Cores do protótipo (as mesmas variáveis do index.css do front)
    private static readonly Color Brasa = Color.FromHex("#C2410C");
    private static readonly Color BrasaSuave = Color.FromHex("#FDEDE4");
    private static readonly Color Carvao = Color.FromHex("#1F1B18");
    private static readonly Color Texto = Color.FromHex("#292524");
    private static readonly Color Suave = Color.FromHex("#78716C");
    private static readonly Color Borda = Color.FromHex("#E9E2D9");
    private static readonly Color Vermelho = Color.FromHex("#B91C1C");
    private static readonly Color VermelhoSuave = Color.FromHex("#FDE8E8");
    private static readonly Color Ambar = Color.FromHex("#B45309");
    private static readonly Color AmbarSuave = Color.FromHex("#FDF0DD");
    private static readonly Color Branco = Color.FromHex("#FFFFFF");

    private static string Real(decimal? valor) => valor is decimal v ? v.ToString("C", PtBr) : "—";
    private static string DataHora(DateTime? d) => d is DateTime x ? x.ToString("dd/MM/yyyy 'às' HH:mm", PtBr) : "—";
    private static string Data(DateOnly d) => d.ToString("dd/MM/yyyy", PtBr);

    // ---------- (1) Comprovante de uma venda ----------

    public byte[] Comprovante(VendaResponse v)
    {
        var itens = ItensEmOrdem(v.Itens);
        var subtotal = itens.Sum(i => i.Subtotal);

        return Document.Create(doc => doc.Page(page =>
        {
            ConfigurarPagina(page);
            page.Header().Element(c => Cabecalho(c, "Comprovante de venda", $"Atendimento {v.NumeroFormatado}"));
            page.Content().PaddingVertical(14).Column(col =>
            {
                col.Spacing(14);

                var selo = Selo(v);
                if (selo is not null) col.Item().Element(selo);

                // Dados do atendimento, em duas colunas
                col.Item().Row(row =>
                {
                    row.Spacing(20);
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(3);
                        Campo(c, "Número", v.NumeroFormatado);
                        Campo(c, "Ficha", v.Ficha?.ToString() ?? "—");
                        Campo(c, "Data e hora", DataHora(v.PagaEm ?? v.AbertaEm));
                    });
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(3);
                        Campo(c, "Atendente", v.Operador ?? "—");
                        Campo(c, "Cliente", v.ClienteNome ?? "Balcão");
                        Campo(c, "Situação", v.Status);
                    });
                });

                // Itens: a proteína extra aparece logo abaixo da refeição dela
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn();
                        c.ConstantColumn(45);
                        c.ConstantColumn(85);
                        c.ConstantColumn(85);
                    });
                    t.Header(h =>
                    {
                        h.Cell().Element(CelulaTitulo).Text("Item");
                        h.Cell().Element(CelulaTitulo).AlignRight().Text("Qtd.");
                        h.Cell().Element(CelulaTitulo).AlignRight().Text("Preço unit.");
                        h.Cell().Element(CelulaTitulo).AlignRight().Text("Total");
                    });
                    foreach (var i in itens)
                    {
                        var extra = i.ItemPaiId is not null;
                        var nome = !extra ? NomeComProteinas(i)
                            : i.Nome.StartsWith("Proteína", StringComparison.OrdinalIgnoreCase) ? $"+ {i.Nome}"
                            : $"+ Proteína extra: {i.Nome}";
                        if (extra) t.Cell().Element(Celula).PaddingLeft(14).Text(nome).Italic().FontColor(Suave);
                        else t.Cell().Element(Celula).Text(nome);
                        t.Cell().Element(Celula).AlignRight().Text(i.Quantidade.ToString());
                        t.Cell().Element(Celula).AlignRight().Text(Real(i.PrecoUnitario));
                        t.Cell().Element(Celula).AlignRight().Text(Real(i.Subtotal));
                    }
                    if (itens.Count == 0)
                        t.Cell().ColumnSpan(4).Element(Celula).Text("Nenhum item lançado.").FontColor(Suave);
                });

                // Totais e pagamento, alinhados à direita
                col.Item().AlignRight().Width(260).Column(c =>
                {
                    c.Spacing(3);
                    Linha(c, "Subtotal", Real(subtotal));
                    c.Item().Background(BrasaSuave).Padding(6).Row(r =>
                    {
                        r.RelativeItem().Text("TOTAL").Bold().FontColor(Brasa);
                        r.AutoItem().Text(Real(v.Total)).Bold().FontSize(13).FontColor(Brasa);
                    });
                    Linha(c, "Forma de pagamento", FormasPagamento.Rotulo(v.FormaPagamento) ?? "—");
                    Linha(c, "Valor recebido", Real(v.ValorRecebido));
                    Linha(c, "Troco", Real(v.Troco));
                });
            });
            page.Footer().Element(Rodape);
        })).GeneratePdf();
    }

    // Itens não removidos; cada refeição seguida das proteínas extras dela (ItemPaiId)
    private static List<ItemVendaResponse> ItensEmOrdem(List<ItemVendaResponse> todos)
    {
        var ativos = todos.Where(i => !i.Removido).OrderBy(i => i.Id).ToList();
        var ordem = new List<ItemVendaResponse>();
        foreach (var principal in ativos.Where(i => i.ItemPaiId is null))
        {
            ordem.Add(principal);
            ordem.AddRange(ativos.Where(i => i.ItemPaiId == principal.Id));
        }
        ordem.AddRange(ativos.Except(ordem)); // segurança: extra cujo pai não está na lista
        return ordem;
    }

    private static string NomeComProteinas(ItemVendaResponse i)
        => i.Proteinas is int p && p > 0 ? $"{i.Nome} ({p} {(p == 1 ? "proteína" : "proteínas")})" : i.Nome;

    // Selo grande no topo quando a venda não é uma venda paga normal
    private static Action<IContainer>? Selo(VendaResponse v)
    {
        if (v.Status == StatusVenda.Paga) return null;

        string titulo;
        Color cor, fundo;
        var linhas = new List<string>();
        switch (v.Status)
        {
            case StatusVenda.Estornada:
                titulo = "ESTORNADA";
                cor = Vermelho; fundo = VermelhoSuave;
                linhas.Add($"Estornada em {DataHora(v.Estorno?.CriadoEm)}");
                linhas.Add($"Motivo: {v.Estorno?.Motivo ?? "—"}");
                linhas.Add($"Autorizado por: {v.Estorno?.AutorizadoPor ?? "—"}");
                linhas.Add($"Valor estornado: {Real(v.Estorno?.Valor)}");
                break;
            case StatusVenda.Cancelada:
                titulo = "CANCELADA";
                cor = Vermelho; fundo = VermelhoSuave;
                linhas.Add($"Cancelada em {DataHora(v.CanceladaEm)}");
                linhas.Add($"Motivo: {v.MotivoCancelamento ?? "—"}");
                linhas.Add($"Autorizado por: {v.CancelamentoAutorizadoPor ?? "—"}");
                break;
            default: // Aberta ou Apresentada
                titulo = "NÃO PAGA";
                cor = Ambar; fundo = AmbarSuave;
                linhas.Add("Atendimento ainda em andamento. Este documento não comprova pagamento.");
                break;
        }

        return c => c.Border(2, cor).Background(fundo).Padding(10).Column(col =>
        {
            col.Spacing(2);
            col.Item().Text(titulo).FontSize(24).Bold().FontColor(cor);
            foreach (var l in linhas) col.Item().Text(l).FontColor(cor);
        });
    }

    // ---------- (2) Resumo de vendas por período ----------

    public byte[] ResumoVendas(ResumoVendas r)
    {
        var periodo = r.De == r.Ate ? Data(r.De) : $"{Data(r.De)} a {Data(r.Ate)}";

        return Document.Create(doc => doc.Page(page =>
        {
            ConfigurarPagina(page);
            page.Header().Element(c => Cabecalho(c, "Resumo de vendas", $"Período: {periodo}"));
            page.Content().PaddingVertical(14).Column(col =>
            {
                col.Spacing(16);

                // Indicadores principais (os mesmos do Painel)
                col.Item().Row(row =>
                {
                    row.Spacing(10);
                    Indicador(row.RelativeItem(), "Faturamento", Real(r.Faturamento));
                    Indicador(row.RelativeItem(), "Vendas pagas", r.QuantidadeVendas.ToString());
                    Indicador(row.RelativeItem(), "Ticket médio", Real(r.TicketMedio));
                });

                col.Item().Row(row =>
                {
                    row.Spacing(20);
                    row.RelativeItem().Column(c =>
                    {
                        Secao(c, "Por forma de pagamento");
                        Tabela3(c, "Forma", "Vendas", "Valor",
                            r.FormasPagamento.Select(f => (FormasPagamento.Rotulo(f.Forma) ?? f.Forma, f.Quantidade, f.Valor)),
                            ("Total", r.QuantidadeVendas, r.Faturamento));
                    });
                    row.RelativeItem().Column(c =>
                    {
                        Secao(c, "Cancelamentos e estornos");
                        Tabela3(c, "Ocorrência", "Qtd.", "Valor", new[]
                        {
                            ("Cancelamentos", r.Cancelamentos, r.ValorCancelado),
                            ("Estornos", r.Estornos, r.ValorEstornado),
                        }, null);
                    });
                });

                col.Item().Column(c =>
                {
                    Secao(c, "Itens vendidos (vendas pagas)");
                    var linhas = r.Refeicoes.Select(x => (x.Nome, x.Quantidade, x.Valor))
                        .Append(("Proteínas extras", r.ProteinasExtras, r.ValorProteinasExtras))
                        .Concat(r.Bebidas.Select(x => ($"Bebida: {x.Nome}", x.Quantidade, x.Valor)));
                    Tabela3(c, "Item", "Qtd.", "Valor", linhas,
                        ("Bebidas (total)", r.Bebidas.Sum(b => b.Quantidade), r.Bebidas.Sum(b => b.Valor)));
                });

                col.Item().Column(c =>
                {
                    Secao(c, $"Vendas do período ({r.Vendas.Count})");
                    c.Item().Table(t =>
                    {
                        t.ColumnsDefinition(d =>
                        {
                            d.ConstantColumn(70);
                            d.ConstantColumn(38);
                            d.ConstantColumn(36);
                            d.RelativeColumn();
                            d.ConstantColumn(66);
                            d.ConstantColumn(58);
                            d.ConstantColumn(72);
                        });
                        t.Header(h =>
                        {
                            foreach (var titulo in new[] { "Data", "Nº", "Ficha", "Cliente", "Status", "Forma" })
                                h.Cell().Element(CelulaTitulo).Text(titulo);
                            h.Cell().Element(CelulaTitulo).AlignRight().Text("Total");
                        });
                        foreach (var v in r.Vendas)
                        {
                            var corStatus = v.Status is StatusVenda.Cancelada or StatusVenda.Estornada ? Vermelho : Texto;
                            t.Cell().Element(Celula).Text(Data(v.DataOperacional));
                            t.Cell().Element(Celula).Text(v.NumeroFormatado);
                            t.Cell().Element(Celula).Text(v.Ficha?.ToString() ?? "—");
                            t.Cell().Element(Celula).Text(v.ClienteNome ?? "Balcão");
                            t.Cell().Element(Celula).Text(v.Status).FontColor(corStatus);
                            t.Cell().Element(Celula).Text(FormasPagamento.Rotulo(v.FormaPagamento) ?? "—");
                            t.Cell().Element(Celula).AlignRight().Text(Real(v.Total));
                        }
                        if (r.Vendas.Count == 0)
                            t.Cell().ColumnSpan(7).Element(Celula).Text("Nenhuma venda no período.").FontColor(Suave);
                    });
                });
            });
            page.Footer().Element(Rodape);
        })).GeneratePdf();
    }

    // ---------- Peças em comum ----------

    private static void ConfigurarPagina(PageDescriptor page)
    {
        page.Size(PageSizes.A4);
        page.Margin(32);
        page.PageColor(Branco);
        page.DefaultTextStyle(x => x.FontSize(10).FontColor(Texto));
    }

    // Faixa com o nome da casa na cor da marca
    private static void Cabecalho(IContainer c, string titulo, string subtitulo)
        => c.Background(Carvao).Padding(14).Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("Sabor e Brasa").FontSize(22).Bold().FontColor(Brasa);
                col.Item().Text("Churrascaria").FontSize(9).FontColor(Branco);
            });
            row.AutoItem().AlignRight().AlignMiddle().Column(col =>
            {
                col.Item().AlignRight().Text(titulo).FontSize(13).SemiBold().FontColor(Branco);
                col.Item().AlignRight().Text(subtitulo).FontSize(10).FontColor(Branco);
            });
        });

    // Data de geração e "página X de Y"
    private static void Rodape(IContainer c)
        => c.BorderTop(1).BorderColor(Borda).PaddingTop(6).DefaultTextStyle(x => x.FontSize(8).FontColor(Suave)).Row(row =>
        {
            row.RelativeItem().Text($"Sabor e Brasa · gerado em {DataHora(DateTime.Now)}");
            row.AutoItem().Text(t =>
            {
                t.Span("Página ");
                t.CurrentPageNumber();
                t.Span(" de ");
                t.TotalPages();
            });
        });

    private static IContainer CelulaTitulo(IContainer c)
        => c.Background(Carvao).PaddingVertical(5).PaddingHorizontal(6)
            .DefaultTextStyle(x => x.SemiBold().FontColor(Branco).FontSize(9));

    private static IContainer Celula(IContainer c)
        => c.BorderBottom(1).BorderColor(Borda).PaddingVertical(4).PaddingHorizontal(6);

    private static void Campo(ColumnDescriptor col, string rotulo, string valor)
        => col.Item().Text(t =>
        {
            t.Span($"{rotulo}: ").FontColor(Suave);
            t.Span(valor).SemiBold();
        });

    private static void Linha(ColumnDescriptor col, string rotulo, string valor)
        => col.Item().PaddingHorizontal(6).Row(r =>
        {
            r.RelativeItem().Text(rotulo).FontColor(Suave);
            r.AutoItem().Text(valor);
        });

    private static void Secao(ColumnDescriptor col, string titulo)
        => col.Item().PaddingBottom(4).Text(titulo).FontSize(12).SemiBold().FontColor(Brasa);

    private static void Indicador(IContainer c, string rotulo, string valor)
        => c.Border(1, Borda).Background(BrasaSuave).Padding(10).Column(col =>
        {
            col.Item().Text(rotulo).FontSize(9).FontColor(Suave);
            col.Item().Text(valor).FontSize(16).Bold().FontColor(Brasa);
        });

    // Tabela de três colunas (nome, quantidade, valor) com linha de total opcional
    private static void Tabela3(ColumnDescriptor col, string c1, string c2, string c3,
        IEnumerable<(string Nome, int Qtd, decimal Valor)> linhas, (string Nome, int Qtd, decimal Valor)? total)
        => col.Item().Table(t =>
        {
            t.ColumnsDefinition(d =>
            {
                d.RelativeColumn();
                d.ConstantColumn(50);
                d.ConstantColumn(85);
            });
            t.Header(h =>
            {
                h.Cell().Element(CelulaTitulo).Text(c1);
                h.Cell().Element(CelulaTitulo).AlignRight().Text(c2);
                h.Cell().Element(CelulaTitulo).AlignRight().Text(c3);
            });
            var algum = false;
            foreach (var (nome, qtd, valor) in linhas)
            {
                algum = true;
                t.Cell().Element(Celula).Text(nome);
                t.Cell().Element(Celula).AlignRight().Text(qtd.ToString());
                t.Cell().Element(Celula).AlignRight().Text(Real(valor));
            }
            if (!algum)
                t.Cell().ColumnSpan(3).Element(Celula).Text("Nada no período.").FontColor(Suave);
            if (total is { } tot)
            {
                t.Cell().Element(Celula).Text(tot.Nome).Bold();
                t.Cell().Element(Celula).AlignRight().Text(tot.Qtd.ToString()).Bold();
                t.Cell().Element(Celula).AlignRight().Text(Real(tot.Valor)).Bold();
            }
        });
}
