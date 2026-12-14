// pdfservice: gera os pdfs com a biblioteca questpdf: o comprovante de uma venda e o resumo de um periodo.
//
// cultureinfo: formato brasileiro de dinheiro e data
using System.Globalization;
// as classes do projeto (vendaresponse, resumovendas...)
using Minhaapi.models;
// questpdf: document, page, column, row, table, text...
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

// a "pasta" logica desta classe
namespace Minhaapi.Services;

// a interface: o que este service sabe fazer. cada metodo devolve os bytes do pdf
public interface IPdfService
{
    // comprovante de uma venda
    byte[] Comprovante(VendaResponse venda);
    // resumo das vendas de um periodo
    byte[] ResumoVendas(ResumoVendas resumo);
}

// o documento e descrito em c# (linhas, colunas, tabelas) e o generatepdf() devolve os bytes,
// que o controller entrega com file(...).
// gerar no backend garante o mesmo arquivo em qualquer navegador, com os dados conferidos pelo servidor.
public class PdfService : IPdfService
{
    // formato brasileiro: "r$ 1.234,56" e datas dd/mm/aaaa
    private static readonly CultureInfo PtBr = new("pt-BR");

    // as cores do prototipo (as mesmas do css do front)
    // laranja da marca
    private static readonly Color Brasa = Color.FromHex("#C2410C");
    // laranja clarinho (fundo do total)
    private static readonly Color BrasaSuave = Color.FromHex("#FDEDE4");
    // quase preto (cabecalho)
    private static readonly Color Carvao = Color.FromHex("#1F1B18");
    // cor do texto
    private static readonly Color Texto = Color.FromHex("#292524");
    // cinza (textos secundarios)
    private static readonly Color Suave = Color.FromHex("#78716C");
    // cinza claro (linhas da tabela)
    private static readonly Color Borda = Color.FromHex("#E9E2D9");
    // vermelho e vermelho clarinho (selos estornada e cancelada)
    private static readonly Color Vermelho = Color.FromHex("#B91C1C");
    private static readonly Color VermelhoSuave = Color.FromHex("#FDE8E8");
    // ambar e ambar clarinho (selo nao paga)
    private static readonly Color Ambar = Color.FromHex("#B45309");
    private static readonly Color AmbarSuave = Color.FromHex("#FDF0DD");
    // branco
    private static readonly Color Branco = Color.FromHex("#FFFFFF");

    // funcoes pequenas de formatacao:
    // valor em reais ("r$ 37,00"); vazio vira "—"
    private static string Real(decimal? valor) => valor is decimal v ? v.ToString("C", PtBr) : "—";
    // data e hora ("09/12/2026 as 18:30")
    private static string DataHora(DateTime? d) => d is DateTime x ? x.ToString("dd/MM/yyyy 'às' HH:mm", PtBr) : "—";
    // so a data ("09/12/2026")
    private static string Data(DateOnly d) => d.ToString("dd/MM/yyyy", PtBr);

    // ---------- (1) comprovante de uma venda ----------

    // gera o pdf do comprovante
    public byte[] Comprovante(VendaResponse v)
    {
        // os itens que valem, em ordem (proteina extra logo abaixo da refeicao)
        var itens = ItensEmOrdem(v.Itens);
        // soma dos itens
        var subtotal = itens.Sum(i => i.Subtotal);

        // document.create: descreve o documento; doc.page: uma pagina (o questpdf quebra em mais paginas se precisar)
        return Document.Create(doc => doc.Page(page =>
        {
            // tamanho a4, margens, fonte padrao
            ConfigurarPagina(page);
            // cabecalho: faixa escura com o nome da casa e o numero do atendimento
            page.Header().Element(c => Cabecalho(c, "Comprovante de venda", $"Atendimento {v.NumeroFormatado}"));
            // conteudo: uma coluna, com os blocos um embaixo do outro
            page.Content().PaddingVertical(14).Column(col =>
            {
                // espaco entre os blocos
                col.Spacing(14);

                // o selo (estornada, cancelada ou nao paga), se a venda nao for uma venda paga normal
                var selo = Selo(v);
                // se tem selo, ele e o primeiro bloco
                if (selo is not null) col.Item().Element(selo);

                // dados do atendimento, em duas colunas
                col.Item().Row(row =>
                {
                    // espaco entre as duas colunas
                    row.Spacing(20);
                    // coluna da esquerda
                    row.RelativeItem().Column(c =>
                    {
                        // espaco entre as linhas
                        c.Spacing(3);
                        // numero, ficha e data
                        Campo(c, "Número", v.NumeroFormatado);
                        Campo(c, "Ficha", v.Ficha?.ToString() ?? "—");
                        Campo(c, "Data e hora", DataHora(v.PagaEm ?? v.AbertaEm));
                    });
                    // coluna da direita
                    row.RelativeItem().Column(c =>
                    {
                        c.Spacing(3);
                        // atendente, cliente ("balcao" se nao tiver) e situacao
                        Campo(c, "Atendente", v.Operador ?? "—");
                        Campo(c, "Cliente", v.ClienteNome ?? "Balcão");
                        Campo(c, "Situação", v.Status);
                    });
                });

                // tabela de itens: a proteina extra aparece logo abaixo da refeicao dela
                col.Item().Table(t =>
                {
                    // as colunas da tabela: item (ocupa o resto), qtd., preco unit. e total (larguras fixas)
                    t.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn();
                        c.ConstantColumn(45);
                        c.ConstantColumn(85);
                        c.ConstantColumn(85);
                    });
                    // a linha de titulos da tabela
                    t.Header(h =>
                    {
                        h.Cell().Element(CelulaTitulo).Text("Item");
                        h.Cell().Element(CelulaTitulo).AlignRight().Text("Qtd.");
                        h.Cell().Element(CelulaTitulo).AlignRight().Text("Preço unit.");
                        h.Cell().Element(CelulaTitulo).AlignRight().Text("Total");
                    });
                    // uma linha para cada item
                    foreach (var i in itens)
                    {
                        // e proteina extra? (tem item pai)
                        var extra = i.ItemPaiId is not null;
                        // o nome que aparece: refeicao com "(4 proteinas)" ou "+ proteina extra"
                        var nome = !extra ? NomeComProteinas(i)
                            : i.Nome.StartsWith("Proteína", StringComparison.OrdinalIgnoreCase) ? $"+ {i.Nome}"
                            : $"+ Proteína extra: {i.Nome}";
                        // proteina extra: mais para a direita, em italico e cinza
                        if (extra) t.Cell().Element(Celula).PaddingLeft(14).Text(nome).Italic().FontColor(Suave);
                        // item normal
                        else t.Cell().Element(Celula).Text(nome);
                        // quantidade, preco unitario e total, alinhados a direita
                        t.Cell().Element(Celula).AlignRight().Text(i.Quantidade.ToString());
                        t.Cell().Element(Celula).AlignRight().Text(Real(i.PrecoUnitario));
                        t.Cell().Element(Celula).AlignRight().Text(Real(i.Subtotal));
                    }
                    // venda sem itens: uma linha avisando
                    if (itens.Count == 0)
                        t.Cell().ColumnSpan(4).Element(Celula).Text("Nenhum item lançado.").FontColor(Suave);
                });

                // totais e pagamento, alinhados a direita
                col.Item().AlignRight().Width(260).Column(c =>
                // espaco entre as linhas
                {
                    c.Spacing(3);
                    // subtotal
                    Linha(c, "Subtotal", Real(subtotal));
                    // o total, com fundo laranja clarinho e em negrito
                    c.Item().Background(BrasaSuave).Padding(6).Row(r =>
                    {
                        r.RelativeItem().Text("TOTAL").Bold().FontColor(Brasa);
                        r.AutoItem().Text(Real(v.Total)).Bold().FontSize(13).FontColor(Brasa);
                    });
                    // forma de pagamento, valor recebido e troco
                    Linha(c, "Forma de pagamento", FormasPagamento.Rotulo(v.FormaPagamento) ?? "—");
                    Linha(c, "Valor recebido", Real(v.ValorRecebido));
                    Linha(c, "Troco", Real(v.Troco));
                });
            });
            // rodape: data de geracao e "pagina x de y"
            page.Footer().Element(Rodape);
        // generatepdf: monta o pdf e devolve os bytes
        })).GeneratePdf();
    }

    // itens nao removidos; cada refeicao seguida das proteinas extras dela (itempaiid)
    private static List<ItemVendaResponse> ItensEmOrdem(List<ItemVendaResponse> todos)
    {
        // so os itens nao removidos, em ordem de lancamento
        var ativos = todos.Where(i => !i.Removido).OrderBy(i => i.Id).ToList();
        // a lista na ordem final
        var ordem = new List<ItemVendaResponse>();
        // para cada item principal (que nao e proteina extra)
        foreach (var principal in ativos.Where(i => i.ItemPaiId is null))
        {
            // coloca o item
            ordem.Add(principal);
            // e logo depois as proteinas extras dele
            ordem.AddRange(ativos.Where(i => i.ItemPaiId == principal.Id));
        }
        ordem.AddRange(ativos.Except(ordem)); // seguranca: extra cujo pai nao esta na lista
        // devolve a lista ordenada
        return ordem;
    }

    // nome da refeicao com a quantidade de proteinas: "refeicao no local (4 proteinas)"
    private static string NomeComProteinas(ItemVendaResponse i)
        => i.Proteinas is int p && p > 0 ? $"{i.Nome} ({p} {(p == 1 ? "proteína" : "proteínas")})" : i.Nome;

    // selo grande no topo quando a venda nao e uma venda paga normal
    private static Action<IContainer>? Selo(VendaResponse v)
    {
        // venda paga normal: sem selo
        if (v.Status == StatusVenda.Paga) return null;

        // o titulo do selo, as cores e as linhas de detalhe
        string titulo;
        Color cor, fundo;
        var linhas = new List<string>();
        // escolhe o selo pelo status da venda
        switch (v.Status)
        {
            // estornada: vermelho, com data, motivo, quem autorizou e valor
            case StatusVenda.Estornada:
                titulo = "ESTORNADA";
                cor = Vermelho; fundo = VermelhoSuave;
                linhas.Add($"Estornada em {DataHora(v.Estorno?.CriadoEm)}");
                linhas.Add($"Motivo: {v.Estorno?.Motivo ?? "—"}");
                linhas.Add($"Autorizado por: {v.Estorno?.AutorizadoPor ?? "—"}");
                linhas.Add($"Valor estornado: {Real(v.Estorno?.Valor)}");
                break;
            // cancelada: vermelho, com data, motivo e quem autorizou
            case StatusVenda.Cancelada:
                titulo = "CANCELADA";
                cor = Vermelho; fundo = VermelhoSuave;
                linhas.Add($"Cancelada em {DataHora(v.CanceladaEm)}");
                linhas.Add($"Motivo: {v.MotivoCancelamento ?? "—"}");
                linhas.Add($"Autorizado por: {v.CancelamentoAutorizadoPor ?? "—"}");
                break;
            default: // aberta ou apresentada: nao paga
                titulo = "NÃO PAGA";
                cor = Ambar; fundo = AmbarSuave;
                linhas.Add("Atendimento ainda em andamento. Este documento não comprova pagamento.");
                break;
        }

        // desenha o selo: borda grossa, fundo clarinho e espacamento interno
        return c => c.Border(2, cor).Background(fundo).Padding(10).Column(col =>
        {
            // espaco entre as linhas
            col.Spacing(2);
            // o titulo grande
            col.Item().Text(titulo).FontSize(24).Bold().FontColor(cor);
            // as linhas de detalhe
            foreach (var l in linhas) col.Item().Text(l).FontColor(cor);
        });
    }

    // ---------- (2) resumo de vendas por periodo ----------

    // gera o pdf do resumo do periodo (so o administrador acessa)
    public byte[] ResumoVendas(ResumoVendas r)
    {
        // o periodo em texto: um dia so, ou "de ... a ..."
        var periodo = r.De == r.Ate ? Data(r.De) : $"{Data(r.De)} a {Data(r.Ate)}";

        return Document.Create(doc => doc.Page(page =>
        {
            // a4, margens, fonte
            ConfigurarPagina(page);
            // cabecalho com o periodo
            page.Header().Element(c => Cabecalho(c, "Resumo de vendas", $"Período: {periodo}"));
            // conteudo em blocos, um embaixo do outro
            page.Content().PaddingVertical(14).Column(col =>
            {
                // espaco entre os blocos
                col.Spacing(16);

                // indicadores principais (os mesmos do painel)
                col.Item().Row(row =>
                {
                    // tres cartoes lado a lado
                    row.Spacing(10);
                    // faturamento, quantidade de vendas pagas e ticket medio
                    Indicador(row.RelativeItem(), "Faturamento", Real(r.Faturamento));
                    Indicador(row.RelativeItem(), "Vendas pagas", r.QuantidadeVendas.ToString());
                    Indicador(row.RelativeItem(), "Ticket médio", Real(r.TicketMedio));
                });

                // duas tabelas lado a lado
                col.Item().Row(row =>
                {
                    row.Spacing(20);
                    // esquerda: totais por forma de pagamento, com a linha de total
                    row.RelativeItem().Column(c =>
                    {
                        Secao(c, "Por forma de pagamento");
                        Tabela3(c, "Forma", "Vendas", "Valor",
                            r.FormasPagamento.Select(f => (FormasPagamento.Rotulo(f.Forma) ?? f.Forma, f.Quantidade, f.Valor)),
                            ("Total", r.QuantidadeVendas, r.Faturamento));
                    });
                    // direita: cancelamentos e estornos (quantidade e valor)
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

                // itens vendidos: refeicoes por tipo, proteinas extras e bebidas por tipo
                col.Item().Column(c =>
                {
                    Secao(c, "Itens vendidos (vendas pagas)");
                    // monta as linhas: cada refeicao, depois as proteinas extras, depois cada bebida
                    var linhas = r.Refeicoes.Select(x => (x.Nome, x.Quantidade, x.Valor))
                        .Append(("Proteínas extras", r.ProteinasExtras, r.ValorProteinasExtras))
                        .Concat(r.Bebidas.Select(x => ($"Bebida: {x.Nome}", x.Quantidade, x.Valor)));
                    // a tabela com a linha de total das bebidas
                    Tabela3(c, "Item", "Qtd.", "Valor", linhas,
                        ("Bebidas (total)", r.Bebidas.Sum(b => b.Quantidade), r.Bebidas.Sum(b => b.Valor)));
                });

                // a lista de todas as vendas do periodo
                col.Item().Column(c =>
                {
                    Secao(c, $"Vendas do período ({r.Vendas.Count})");
                    // tabela de 7 colunas
                    c.Item().Table(t =>
                    {
                        // larguras: cliente ocupa o resto, as outras sao fixas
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
                        // linha de titulos (repete no topo de cada pagina)
                        t.Header(h =>
                        {
                            foreach (var titulo in new[] { "Data", "Nº", "Ficha", "Cliente", "Status", "Forma" })
                                h.Cell().Element(CelulaTitulo).Text(titulo);
                            h.Cell().Element(CelulaTitulo).AlignRight().Text("Total");
                        });
                        // uma linha por venda
                        foreach (var v in r.Vendas)
                        {
                            // cancelada e estornada aparecem em vermelho
                            var corStatus = v.Status is StatusVenda.Cancelada or StatusVenda.Estornada ? Vermelho : Texto;
                            // data, numero, ficha, cliente, status, forma e total
                            t.Cell().Element(Celula).Text(Data(v.DataOperacional));
                            t.Cell().Element(Celula).Text(v.NumeroFormatado);
                            t.Cell().Element(Celula).Text(v.Ficha?.ToString() ?? "—");
                            t.Cell().Element(Celula).Text(v.ClienteNome ?? "Balcão");
                            t.Cell().Element(Celula).Text(v.Status).FontColor(corStatus);
                            t.Cell().Element(Celula).Text(FormasPagamento.Rotulo(v.FormaPagamento) ?? "—");
                            t.Cell().Element(Celula).AlignRight().Text(Real(v.Total));
                        }
                        // periodo sem vendas: uma linha avisando
                        if (r.Vendas.Count == 0)
                            t.Cell().ColumnSpan(7).Element(Celula).Text("Nenhuma venda no período.").FontColor(Suave);
                    });
                });
            });
            // rodape com "pagina x de y"
            page.Footer().Element(Rodape);
        // monta o pdf e devolve os bytes
        })).GeneratePdf();
    }

    // ---------- pecas em comum ----------

    // configuracao comum das paginas
    private static void ConfigurarPagina(PageDescriptor page)
    {
        // papel a4
        page.Size(PageSizes.A4);
        // margem de 32 pontos
        page.Margin(32);
        // fundo branco
        page.PageColor(Branco);
        // fonte padrao: tamanho 10, cor do texto
        page.DefaultTextStyle(x => x.FontSize(10).FontColor(Texto));
    }

    // cabecalho: faixa escura com o nome da casa na cor da marca
    private static void Cabecalho(IContainer c, string titulo, string subtitulo)
        // fundo escuro com espaco interno
        => c.Background(Carvao).Padding(14).Row(row =>
        {
            // esquerda: "sabor e brasa" grande e laranja, "churrascaria" embaixo
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("Sabor e Brasa").FontSize(22).Bold().FontColor(Brasa);
                col.Item().Text("Churrascaria").FontSize(9).FontColor(Branco);
            });
            // direita: o titulo e o subtitulo do documento
            row.AutoItem().AlignRight().AlignMiddle().Column(col =>
            {
                col.Item().AlignRight().Text(titulo).FontSize(13).SemiBold().FontColor(Branco);
                col.Item().AlignRight().Text(subtitulo).FontSize(10).FontColor(Branco);
            });
        });

    // rodape: data de geracao e "pagina x de y"
    private static void Rodape(IContainer c)
        // linha fina em cima, texto pequeno e cinza
        => c.BorderTop(1).BorderColor(Borda).PaddingTop(6).DefaultTextStyle(x => x.FontSize(8).FontColor(Suave)).Row(row =>
        {
            // esquerda: quando o pdf foi gerado
            row.RelativeItem().Text($"Sabor e Brasa · gerado em {DataHora(DateTime.Now)}");
            // direita: "pagina x de y" (o questpdf preenche os numeros)
            row.AutoItem().Text(t =>
            {
                t.Span("Página ");
                t.CurrentPageNumber();
                t.Span(" de ");
                t.TotalPages();
            });
        });

    // estilo das celulas de titulo das tabelas: fundo escuro, letra branca
    private static IContainer CelulaTitulo(IContainer c)
        => c.Background(Carvao).PaddingVertical(5).PaddingHorizontal(6)
            .DefaultTextStyle(x => x.SemiBold().FontColor(Branco).FontSize(9));

    // estilo das celulas normais: linha fina embaixo e espaco interno
    private static IContainer Celula(IContainer c)
        => c.BorderBottom(1).BorderColor(Borda).PaddingVertical(4).PaddingHorizontal(6);

    // uma linha "rotulo: valor" (rotulo cinza, valor em negrito)
    private static void Campo(ColumnDescriptor col, string rotulo, string valor)
        => col.Item().Text(t =>
        {
            t.Span($"{rotulo}: ").FontColor(Suave);
            t.Span(valor).SemiBold();
        });

    // uma linha com o rotulo a esquerda e o valor a direita (usada nos totais)
    private static void Linha(ColumnDescriptor col, string rotulo, string valor)
        => col.Item().PaddingHorizontal(6).Row(r =>
        {
            r.RelativeItem().Text(rotulo).FontColor(Suave);
            r.AutoItem().Text(valor);
        });

    // titulo de uma secao, em laranja
    private static void Secao(ColumnDescriptor col, string titulo)
        => col.Item().PaddingBottom(4).Text(titulo).FontSize(12).SemiBold().FontColor(Brasa);

    // um cartao com um numero grande (faturamento, vendas, ticket medio)
    private static void Indicador(IContainer c, string rotulo, string valor)
        => c.Border(1, Borda).Background(BrasaSuave).Padding(10).Column(col =>
        {
            col.Item().Text(rotulo).FontSize(9).FontColor(Suave);
            col.Item().Text(valor).FontSize(16).Bold().FontColor(Brasa);
        });

    // tabela de tres colunas (nome, quantidade, valor) com linha de total opcional
    private static void Tabela3(ColumnDescriptor col, string c1, string c2, string c3,
        IEnumerable<(string Nome, int Qtd, decimal Valor)> linhas, (string Nome, int Qtd, decimal Valor)? total)
        => col.Item().Table(t =>
        {
            // colunas: nome (ocupa o resto), quantidade e valor
            t.ColumnsDefinition(d =>
            {
                d.RelativeColumn();
                d.ConstantColumn(50);
                d.ConstantColumn(85);
            });
            // linha de titulos
            t.Header(h =>
            {
                h.Cell().Element(CelulaTitulo).Text(c1);
                h.Cell().Element(CelulaTitulo).AlignRight().Text(c2);
                h.Cell().Element(CelulaTitulo).AlignRight().Text(c3);
            });
            // marca se teve pelo menos uma linha
            var algum = false;
            // uma linha para cada item
            foreach (var (nome, qtd, valor) in linhas)
            {
                algum = true;
                t.Cell().Element(Celula).Text(nome);
                t.Cell().Element(Celula).AlignRight().Text(qtd.ToString());
                t.Cell().Element(Celula).AlignRight().Text(Real(valor));
            }
            // nenhuma linha: avisa
            if (!algum)
                t.Cell().ColumnSpan(3).Element(Celula).Text("Nada no período.").FontColor(Suave);
            // linha de total em negrito, se foi pedida
            if (total is { } tot)
            {
                t.Cell().Element(Celula).Text(tot.Nome).Bold();
                t.Cell().Element(Celula).AlignRight().Text(tot.Qtd.ToString()).Bold();
                t.Cell().Element(Celula).AlignRight().Text(Real(tot.Valor)).Bold();
            }
        });
}
