using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

public interface IPainelService
{
    PainelResponse Montar(string? periodo);
    PerdasDoDia Perdas(DateOnly de, DateOnly ate);
    (DateOnly De, DateOnly Ate) Intervalo(string? periodo);
}

// Indicadores do Painel do Dono (seção 4.6).
// O repositório traz as linhas do período e as somas e agrupamentos são feitos aqui, em C#,
// com LINQ: fica fácil de ler e conferir. Um mês de vendas cabe tranquilo na memória.
public class PainelService : IPainelService
{
    private readonly IPainelRepository _repo;
    private readonly IUsuarioRepository _usuarios;
    private readonly ICaixaService _caixa;

    public PainelService(IPainelRepository repo, IUsuarioRepository usuarios, ICaixaService caixa)
    {
        _repo = repo;
        _usuarios = usuarios;
        _caixa = caixa;
    }

    // "hoje" (padrão), "7" ou "30" → primeiro e último dia. Usado também pela exportação das perdas.
    // "Hoje" é o dia operacional (data do caixa aberto, regra 25), não necessariamente a do relógio
    public (DateOnly De, DateOnly Ate) Intervalo(string? periodo)
    {
        var hoje = _caixa.DiaOperacional();
        var dias = periodo switch { "7" => 7, "30" => 30, _ => 1 };
        return (hoje.AddDays(-(dias - 1)), hoje);
    }

    public PainelResponse Montar(string? periodo)
    {
        var (de, hoje) = Intervalo(periodo);
        var dias = hoje.DayNumber - de.DayNumber + 1;

        var pagas = _repo.VendasPagas(de, hoje);
        var itens = _repo.ItensVendidos(de, hoje);
        var faturamento = pagas.Sum(v => v.Total);

        // O gráfico mostra sempre pelo menos os últimos 7 dias (dias sem venda aparecem com zero)
        var inicioGrafico = hoje.AddDays(-(Math.Max(dias, 7) - 1));
        var pagasGrafico = inicioGrafico < de ? _repo.VendasPagas(inicioGrafico, hoje) : pagas;
        var porDia = new List<ValorPorDia>();
        for (var dia = inicioGrafico; dia <= hoje; dia = dia.AddDays(1))
        {
            var doDia = pagasGrafico.Where(v => v.DataOperacional == dia).ToList();
            porDia.Add(new ValorPorDia { Data = dia, Quantidade = doDia.Count, Valor = doDia.Sum(v => v.Total) });
        }

        return new PainelResponse
        {
            De = de,
            Ate = hoje,
            Faturamento = faturamento,
            QuantidadeVendas = pagas.Count,
            TicketMedio = pagas.Count > 0 ? Math.Round(faturamento / pagas.Count, 2) : 0,
            RefeicoesPorTipo = AgruparPorNome(itens.Where(i => i.Categoria == Categorias.Refeicao)),
            ProteinasExtras = itens.Where(i => i.Categoria == Categorias.Proteina).Sum(i => i.Quantidade),
            BebidasPorTipo = AgruparPorNome(itens.Where(i => i.Categoria == Categorias.Bebida)),
            FormasPagamento = pagas
                .GroupBy(v => v.FormaPagamento ?? "—")
                .Select(g => new ValorPorForma { Forma = g.Key, Quantidade = g.Count(), Valor = g.Sum(v => v.Total) })
                .OrderByDescending(f => f.Valor)
                .ToList(),
            FaturamentoPorDia = porDia,
            AtendimentosAbertos = _repo.AtendimentosAbertos(),
            EstoqueBaixo = _repo.EstoqueBaixo()
                .Select(p => new EstoqueBaixoItem { Id = p.Id, Nome = p.Nome, Estoque = p.Estoque ?? 0, EstoqueMinimo = p.EstoqueMinimo ?? 0 })
                .ToList(),
            PerdasHoje = Perdas(hoje, hoje),
            SituacaoCaixa = _caixa.SituacaoParaPainel(),
        };
    }

    // Agrupa pelo nome copiado no item (o nome do produto no momento da venda)
    private static List<QuantidadePorNome> AgruparPorNome(IEnumerable<ItemVenda> itens)
        => itens.GroupBy(i => i.NomeProduto)
            .Select(g => new QuantidadePorNome { Nome = g.Key, Quantidade = g.Sum(i => i.Quantidade), Valor = g.Sum(i => i.Subtotal) })
            .OrderByDescending(x => x.Quantidade)
            .ToList();

    // Remoções, cancelamentos e estornos entre dois dias (inclusive). No painel: só hoje.
    public PerdasDoDia Perdas(DateOnly de, DateOnly ate)
    {
        var inicio = de.ToDateTime(TimeOnly.MinValue);
        var fim = ate.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var removidos = _repo.ItensRemovidosEntre(inicio, fim);
        var canceladas = _repo.CanceladasEntre(inicio, fim);
        var estornos = _repo.EstornosEntre(inicio, fim);

        // Nomes de quem fez e de quem autorizou, numa consulta só
        var ids = removidos.SelectMany(r => new[] { r.Item.RemovidoPorId, r.Item.RemocaoAutorizadaPorId })
            .Concat(canceladas.SelectMany(v => new[] { v.CanceladaPorId, v.CancelamentoAutorizadoPorId }))
            .Concat(estornos.SelectMany(e => new int?[] { e.Estorno.SolicitadoPorId, e.Estorno.AutorizadoPorId }))
            .OfType<int>();
        var nomes = _usuarios.NomesPorIds(ids);
        string Nome(int? id) => id is int x && nomes.TryGetValue(x, out var n) ? n : "—";

        var ocorrencias = new List<Ocorrencia>();
        foreach (var (item, venda) in removidos)
            ocorrencias.Add(new Ocorrencia
            {
                Hora = item.RemovidoEm ?? inicio,
                Operador = Nome(item.RemovidoPorId),
                Tipo = "Item removido",
                Descricao = $"{item.Quantidade}× {item.NomeProduto} ({Numero(venda)})",
                AposReceber = item.RemovidoAposReceber,
                Motivo = item.MotivoRemocao,
                AutorizadoPor = item.RemocaoAutorizadaPorId is null ? null : Nome(item.RemocaoAutorizadaPorId),
                Valor = item.Subtotal,
            });
        foreach (var venda in canceladas)
            ocorrencias.Add(new Ocorrencia
            {
                Hora = venda.CanceladaEm ?? inicio,
                Operador = Nome(venda.CanceladaPorId),
                Tipo = "Cancelamento",
                Descricao = $"Atendimento {Numero(venda)}",
                AposReceber = venda.ApresentadaEm != null,
                Motivo = venda.MotivoCancelamento,
                AutorizadoPor = venda.CancelamentoAutorizadoPorId is null ? null : Nome(venda.CancelamentoAutorizadoPorId),
                Valor = venda.Total,
            });
        foreach (var (estorno, venda) in estornos)
            ocorrencias.Add(new Ocorrencia
            {
                Hora = estorno.CriadoEm,
                Operador = Nome(estorno.SolicitadoPorId),
                Tipo = "Estorno",
                Descricao = $"Venda {Numero(venda)}",
                AposReceber = true,
                Motivo = estorno.Motivo,
                AutorizadoPor = Nome(estorno.AutorizadoPorId),
                Valor = estorno.Valor,
            });

        return new PerdasDoDia
        {
            Total = ocorrencias.Sum(o => o.Valor),
            Ocorrencias = ocorrencias.OrderByDescending(o => o.Hora).ToList(),
            PorOperador = ocorrencias
                .GroupBy(o => o.Operador)
                .Select(g => new PerdaPorOperador
                {
                    Operador = g.Key,
                    ItensRemovidosAntes = g.Count(o => o.Tipo == "Item removido" && !o.AposReceber),
                    ItensRemovidosDepois = g.Count(o => o.Tipo == "Item removido" && o.AposReceber),
                    Cancelamentos = g.Count(o => o.Tipo == "Cancelamento"),
                    Estornos = g.Count(o => o.Tipo == "Estorno"),
                    Valor = g.Sum(o => o.Valor),
                })
                .OrderByDescending(p => p.Valor)
                .ToList(),
        };
    }

    private static string Numero(Venda v) => $"#{v.Numero:000}" + (v.Ficha is int f ? $" · ficha {f}" : "");
}
