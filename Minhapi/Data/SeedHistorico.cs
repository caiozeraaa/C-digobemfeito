using Minhaapi.models;

namespace Minhaapi.Data;

// Histórico de 30 dias de vendas para o Painel do Dono ter o que mostrar na demonstração.
// Roda só em Development e só num banco SEM vendas (não mistura com vendas de verdade).
// Semente fixa no Random: o mesmo histórico em qualquer máquina.
// Os valores seguem as mesmas regras da API: extras = max(0, proteínas − incluídas), total = soma dos itens ativos.
// Observação: este histórico não mexe no estoque (o estoque do seed continua o da seção 4).
// Cada dia tem o seu caixa: os dias passados ficam FECHADOS (com esperado, contado e diferença)
// e o de hoje fica ABERTO, com os atendimentos em andamento da demonstração.
public static class SeedHistorico
{
    private static readonly string[] MotivosCancelamento = { "Cliente desistiu", "Lançado no atendimento errado", "Cliente foi embora sem consumir" };
    private static readonly string[] MotivosRemocao = { "Erro de lançamento", "Cliente trocou de bebida", "Lançado em dobro" };
    private static readonly string[] MotivosEstorno = { "Cobrança em duplicidade", "Erro de cobrança", "Insatisfação do cliente" };

    public static void Executar(AppDbContext db, ILogger logger)
    {
        if (db.Vendas.Any()) return;

        var admin = db.Usuarios.FirstOrDefault(u => u.Email == "admin@churrascaria.com");
        var caixa = db.Usuarios.FirstOrDefault(u => u.Email == "caixa@churrascaria.com");
        var produtos = db.Produtos.Where(p => p.Ativo).ToList();
        var local = produtos.FirstOrDefault(p => p.Nome == "Refeição no local");
        var marmita = produtos.FirstOrDefault(p => p.Nome == "Marmita");
        var extra = produtos.FirstOrDefault(p => p.Categoria == Categorias.Proteina);
        var bebidas = new (string Nome, int Peso)[] { ("Refrigerante lata", 35), ("Água", 25), ("Refrigerante 600 ml", 15), ("Suco natural", 15), ("Água com gás", 10) }
            .Select(b => (Produto: produtos.FirstOrDefault(p => p.Nome == b.Nome), b.Peso))
            .Where(b => b.Produto != null)
            .Select(b => (Produto: b.Produto!, b.Peso))
            .ToList();
        if (admin == null || caixa == null || local == null || marmita == null || extra == null || bebidas.Count == 0) return;

        var clientes = db.Clientes.Where(c => c.Ativo).Select(c => c.Id).ToList();
        var rnd = new Random(2026);
        var rndCaixa = new Random(77); // outro sorteio só para o caixa: o histórico de vendas continua o mesmo
        var agora = DateTime.Now;
        var hoje = DateOnly.FromDateTime(agora);
        var totalVendas = 0;

        for (var d = 29; d >= 0; d--)
        {
            var data = hoje.AddDays(-d);
            var ehHoje = d == 0;
            var fimDeSemana = data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var quantidade = ehHoje ? 22 : fimDeSemana ? rnd.Next(45, 61) : rnd.Next(25, 41);

            // Hoje: vendas espalhadas nas últimas 3 horas (assim o "hoje" tem dados a qualquer hora que o seed rodar)
            var horarios = Enumerable.Range(0, quantidade)
                .Select(_ => ehHoje ? agora.AddMinutes(-rnd.Next(70, 180)) : Horario(rnd, data))
                .OrderBy(h => h)
                .ToList();

            // O caixa do dia abre antes da primeira venda (hoje: antes das vendas das últimas 3 horas)
            var caixaDoDia = new Caixa
            {
                DataOperacional = data,
                Status = StatusCaixa.Aberto,
                SaldoInicial = new[] { 100m, 150m, 200m }[rndCaixa.Next(3)],
                AbertoPorId = caixa.Id,
                AbertoEm = ehHoje ? agora.AddMinutes(-200) : horarios[0].AddMinutes(-25),
            };
            db.Caixas.Add(caixaDoDia);
            db.SaveChanges();
            var vendasDoDia = new List<Venda>();

            var refeicoesComExtras = new List<(Venda Venda, ItemVenda Refeicao, int Extras)>();
            var estornosPendentes = new List<(Venda Venda, DateTime Quando, string Motivo)>();
            var numero = 0;

            foreach (var abertura in horarios)
            {
                numero++;
                var operador = rnd.NextDouble() < 0.85 ? caixa.Id : admin.Id;
                var venda = new Venda
                {
                    Numero = numero,
                    DataOperacional = data,
                    Ficha = rnd.NextDouble() < 0.6 ? rnd.Next(1, 121) : null,
                    ClienteId = clientes.Count > 0 && rnd.NextDouble() < 0.2 ? clientes[rnd.Next(clientes.Count)] : null,
                    UsuarioId = operador,
                    CaixaId = caixaDoDia.Id,
                    AbertaEm = abertura,
                };
                vendasDoDia.Add(venda);
                var lancamento = abertura.AddMinutes(rnd.Next(1, 6));

                // Refeições (5% das vendas são só de bebidas)
                var qtdRefeicoes = rnd.NextDouble() < 0.05 ? 0 : Sortear(rnd, (1, 60), (2, 30), (3, 10));
                for (var r = 0; r < qtdRefeicoes; r++)
                {
                    var produto = rnd.NextDouble() < 0.7 ? local : marmita;
                    var proteinas = Sortear(rnd, (2, 15), (3, 45), (4, 25), (5, 12), (6, 3));
                    var item = NovoItem(produto, 1, lancamento, operador);
                    item.Proteinas = proteinas;
                    venda.Itens.Add(item);
                    refeicoesComExtras.Add((venda, item, Math.Max(0, proteinas - (produto.ProteinasIncluidas ?? 0))));
                }

                // Bebidas: cada lançamento é uma linha
                var linhasBebida = qtdRefeicoes == 0 ? rnd.Next(1, 3) : Sortear(rnd, (0, 30), (1, 45), (2, 20), (3, 5));
                for (var b = 0; b < linhasBebida; b++)
                {
                    var bebida = SortearBebida(rnd, bebidas);
                    venda.Itens.Add(NovoItem(bebida, rnd.NextDouble() < 0.8 ? 1 : 2, lancamento.AddMinutes(rnd.Next(0, 20)), operador));
                }

                // Desfecho. Hoje forçamos alguns casos para as "Perdas de hoje" aparecerem na demo.
                var sorteio = rnd.NextDouble();
                var desfecho = ehHoje && numero == 3 ? "removerAntes"
                    : ehHoje && numero == 7 ? "removerDepois"
                    : ehHoje && numero == 11 ? "cancelar"
                    : ehHoje && numero == 15 ? "estornar"
                    : sorteio < 0.03 ? "cancelar"
                    : sorteio < 0.05 ? "estornar"
                    : sorteio < 0.09 ? "removerAntes"
                    : sorteio < 0.12 ? "removerDepois"
                    : "pagar";

                var apresentada = lancamento.AddMinutes(rnd.Next(20, 45));
                if (desfecho is "removerAntes" or "removerDepois")
                    Remover(rnd, venda, desfecho == "removerDepois" ? apresentada.AddMinutes(1) : lancamento.AddMinutes(3),
                        operador, desfecho == "removerDepois" ? admin.Id : null);

                // Total = soma dos itens ativos, com as proteínas extras que serão ligadas depois
                venda.Total = venda.Itens.Where(i => !i.Removido).Sum(i => i.Subtotal)
                    + refeicoesComExtras.Where(x => x.Venda == venda && !x.Refeicao.Removido).Sum(x => x.Extras * extra.Preco);

                if (desfecho == "cancelar")
                {
                    venda.Status = StatusVenda.Cancelada;
                    venda.ApresentadaEm = rnd.NextDouble() < 0.5 ? apresentada : null;
                    venda.CanceladaEm = (venda.ApresentadaEm ?? lancamento).AddMinutes(rnd.Next(2, 10));
                    venda.CanceladaPorId = operador;
                    venda.CancelamentoAutorizadoPorId = admin.Id; // com itens: sempre com o Administrador
                    venda.MotivoCancelamento = MotivosCancelamento[rnd.Next(MotivosCancelamento.Length)];
                }
                else
                {
                    venda.ApresentadaEm = apresentada;
                    venda.PagaEm = apresentada.AddMinutes(rnd.Next(1, 8));
                    venda.PagaPorId = operador;
                    Pagar(rnd, venda);
                    venda.Status = StatusVenda.Paga;
                    if (desfecho == "estornar")
                    {
                        venda.Status = StatusVenda.Estornada;
                        estornosPendentes.Add((venda, venda.PagaEm.Value.AddMinutes(rnd.Next(5, 25)), MotivosEstorno[rnd.Next(MotivosEstorno.Length)]));
                    }
                }

                db.Vendas.Add(venda);
                totalVendas++;
            }

            // 1º SaveChanges: gera os ids das refeições e das vendas do dia
            db.SaveChanges();

            // 2º: as proteínas extras apontam para a refeição (item_pai_id) e os estornos para a venda
            foreach (var (venda, refeicao, extras) in refeicoesComExtras.Where(x => x.Extras > 0))
            {
                var itemExtra = NovoItem(extra, extras, refeicao.LancadoEm, refeicao.LancadoPorId);
                itemExtra.ItemPaiId = refeicao.Id;
                // Se a refeição foi removida, a extra saiu junto (mesma ação)
                itemExtra.Removido = refeicao.Removido;
                itemExtra.RemovidoEm = refeicao.RemovidoEm;
                itemExtra.RemovidoPorId = refeicao.RemovidoPorId;
                itemExtra.RemocaoAutorizadaPorId = refeicao.RemocaoAutorizadaPorId;
                itemExtra.MotivoRemocao = refeicao.MotivoRemocao;
                itemExtra.RemovidoAposReceber = refeicao.RemovidoAposReceber;
                venda.Itens.Add(itemExtra);
            }
            foreach (var (venda, quando, motivo) in estornosPendentes)
                db.Estornos.Add(new Estorno
                {
                    VendaId = venda.Id, Valor = venda.Total, Motivo = motivo, DevolveuEstoque = false,
                    SolicitadoPorId = venda.PagaPorId ?? caixa.Id, AutorizadoPorId = admin.Id, CaixaId = caixaDoDia.Id, CriadoEm = quando,
                });
            db.SaveChanges();

            FecharCaixaDoDia(db, rndCaixa, caixaDoDia, vendasDoDia, estornosPendentes.Select(e => e.Venda).ToList(),
                horarios[^1], ehHoje, agora, caixa.Id, admin.Id);
        }

        // Dois atendimentos em andamento hoje, para a demonstração da tela de Atendimento
        var proximo = db.Vendas.Where(v => v.DataOperacional == hoje).Max(v => (int?)v.Numero) ?? 0;
        var lata = bebidas[0].Produto;
        var caixaHoje = db.Caixas.First(c => c.Status == StatusCaixa.Aberto);
        var aberta = new Venda { Numero = proximo + 1, DataOperacional = hoje, Ficha = 7, UsuarioId = caixa.Id, CaixaId = caixaHoje.Id, AbertaEm = agora.AddMinutes(-12), Status = StatusVenda.Aberta };
        aberta.Itens.Add(NovoItem(lata, 1, agora.AddMinutes(-10), caixa.Id));
        aberta.Total = aberta.Itens.Sum(i => i.Subtotal);
        var apresentadaHoje = new Venda { Numero = proximo + 2, DataOperacional = hoje, Ficha = 15, ClienteId = clientes.FirstOrDefault() is int c && c > 0 ? c : null, UsuarioId = caixa.Id, CaixaId = caixaHoje.Id, AbertaEm = agora.AddMinutes(-40), ApresentadaEm = agora.AddMinutes(-3), Status = StatusVenda.Apresentada };
        var refeicaoHoje = NovoItem(local, 1, agora.AddMinutes(-38), caixa.Id);
        refeicaoHoje.Proteinas = 3;
        apresentadaHoje.Itens.Add(refeicaoHoje);
        apresentadaHoje.Itens.Add(NovoItem(lata, 2, agora.AddMinutes(-37), caixa.Id));
        apresentadaHoje.Total = apresentadaHoje.Itens.Sum(i => i.Subtotal);
        db.Vendas.AddRange(aberta, apresentadaHoje);
        db.SaveChanges();

        logger.LogInformation("Seed: histórico de {Quantidade} vendas em 30 dias criado.", totalVendas + 2);
    }

    // Sangria nos dias com bastante dinheiro, às vezes um suprimento (com o Administrador).
    // Dias passados: fecha com o esperado da regra 29 e, em alguns dias, uma pequena diferença.
    private static void FecharCaixaDoDia(AppDbContext db, Random rnd, Caixa caixa, List<Venda> vendas, List<Venda> estornadas,
        DateTime ultimaVenda, bool ehHoje, DateTime agora, int operador, int admin)
    {
        var dinheiro = vendas.Where(v => v.PagaEm != null && v.FormaPagamento == FormasPagamento.Dinheiro).Sum(v => v.Total);
        var movimentos = new List<MovimentoCaixa>();
        if (!ehHoje && rnd.NextDouble() < 0.15)
            movimentos.Add(new MovimentoCaixa { CaixaId = caixa.Id, Tipo = TiposMovimentoCaixa.Suprimento, Valor = 50m, Motivo = "Troco em moedas",
                UsuarioId = operador, AutorizadoPorId = admin, CriadoEm = caixa.AbertoEm.AddMinutes(40) });
        if (ehHoje || dinheiro > 250m)
            movimentos.Add(new MovimentoCaixa { CaixaId = caixa.Id, Tipo = TiposMovimentoCaixa.Sangria, Valor = ehHoje ? 100m : rnd.NextDouble() < 0.5 ? 150m : 200m,
                Motivo = "Depósito no cofre", UsuarioId = operador, CriadoEm = ehHoje ? agora.AddMinutes(-60) : ultimaVenda.AddMinutes(-90) });
        db.MovimentosCaixa.AddRange(movimentos);

        if (!ehHoje)
        {
            var esperado = caixa.SaldoInicial + dinheiro
                + movimentos.Where(m => m.Tipo == TiposMovimentoCaixa.Suprimento).Sum(m => m.Valor)
                - movimentos.Where(m => m.Tipo == TiposMovimentoCaixa.Sangria).Sum(m => m.Valor)
                - estornadas.Where(v => v.FormaPagamento == FormasPagamento.Dinheiro).Sum(v => v.Total);
            var diferenca = rnd.NextDouble() < 0.2 ? new[] { -10m, -5m, -2m, 1m, 3m }[rnd.Next(5)] : 0m;
            caixa.Status = StatusCaixa.Fechado;
            caixa.FechadoPorId = rnd.NextDouble() < 0.8 ? operador : admin;
            caixa.FechadoEm = ultimaVenda.AddMinutes(40);
            caixa.ValorEsperado = esperado;
            caixa.ValorContado = esperado + diferenca;
            caixa.Diferenca = diferenca;
        }
        db.SaveChanges();
    }

    // 80% no almoço (11h–15h), 20% no jantar (18h–21h30)
    private static DateTime Horario(Random rnd, DateOnly data)
    {
        var minutos = rnd.NextDouble() < 0.8 ? rnd.Next(11 * 60, 15 * 60) : rnd.Next(18 * 60, 21 * 60 + 30);
        return data.ToDateTime(TimeOnly.MinValue).AddMinutes(minutos);
    }

    private static int Sortear(Random rnd, params (int Valor, int Peso)[] opcoes)
    {
        var alvo = rnd.Next(opcoes.Sum(o => o.Peso));
        foreach (var (valor, peso) in opcoes)
        {
            if (alvo < peso) return valor;
            alvo -= peso;
        }
        return opcoes[^1].Valor;
    }

    private static Produto SortearBebida(Random rnd, List<(Produto Produto, int Peso)> bebidas)
    {
        var alvo = rnd.Next(bebidas.Sum(b => b.Peso));
        foreach (var (produto, peso) in bebidas)
        {
            if (alvo < peso) return produto;
            alvo -= peso;
        }
        return bebidas[^1].Produto;
    }

    private static ItemVenda NovoItem(Produto p, int quantidade, DateTime quando, int usuarioId) => new()
    {
        ProdutoId = p.Id,
        Categoria = p.Categoria,
        NomeProduto = p.Nome,
        PrecoUnitario = p.Preco,
        Quantidade = quantidade,
        Subtotal = p.Preco * quantidade,
        LancadoEm = quando,
        LancadoPorId = usuarioId,
    };

    // Remove um item (nunca o último ativo). Depois do Receber vai com o Administrador e motivo.
    private static void Remover(Random rnd, Venda venda, DateTime quando, int operador, int? autorizadoPor)
    {
        var candidatos = venda.Itens.Where(i => !i.Removido).ToList();
        if (candidatos.Count < 2) return;
        var item = candidatos[rnd.Next(candidatos.Count)];
        item.Removido = true;
        item.RemovidoEm = quando;
        item.RemovidoPorId = operador;
        item.RemocaoAutorizadaPorId = autorizadoPor;
        item.RemovidoAposReceber = autorizadoPor != null;
        item.MotivoRemocao = autorizadoPor != null || rnd.NextDouble() < 0.5 ? MotivosRemocao[rnd.Next(MotivosRemocao.Length)] : null;
    }

    // 40% Pix, 25% crédito, 20% débito, 15% dinheiro (com troco calculado como na API)
    private static void Pagar(Random rnd, Venda venda)
    {
        var forma = Sortear(rnd, (0, 40), (1, 25), (2, 20), (3, 15));
        venda.FormaPagamento = forma switch { 0 => FormasPagamento.Pix, 1 => FormasPagamento.Credito, 2 => FormasPagamento.Debito, _ => FormasPagamento.Dinheiro };
        if (venda.FormaPagamento != FormasPagamento.Dinheiro) return;

        var arredondar = Sortear(rnd, (0, 30), (5, 20), (10, 20), (50, 20), (100, 10));
        var recebido = arredondar == 0 ? venda.Total : Math.Ceiling(venda.Total / arredondar) * arredondar;
        venda.ValorRecebido = recebido;
        venda.Troco = recebido - venda.Total;
    }
}
