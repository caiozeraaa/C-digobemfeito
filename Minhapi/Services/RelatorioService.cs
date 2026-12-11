using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

public interface IRelatorioService
{
    ResumoVendas ResumoVendas(DateOnly? de, DateOnly? ate);
}

// Junta os números do resumo de vendas. Reaproveita as consultas do Painel (IPainelRepository)
// e as perdas do PainelService: assim o relatório e o Painel nunca divergem.
public class RelatorioService : IRelatorioService
{
    private readonly IPainelRepository _painelRepo;
    private readonly IPainelService _painel;
    private readonly IVendaService _vendas;
    private readonly ICaixaService _caixa;

    public RelatorioService(IPainelRepository painelRepo, IPainelService painel, IVendaService vendas, ICaixaService caixa)
    {
        _painelRepo = painelRepo;
        _painel = painel;
        _vendas = vendas;
        _caixa = caixa;
    }

    public ResumoVendas ResumoVendas(DateOnly? de, DateOnly? ate)
    {
        // Sem datas: o dia operacional (o mesmo "hoje" do Painel)
        var inicio = de ?? ate ?? _caixa.DiaOperacional();
        var fim = ate ?? inicio;
        if (fim < inicio) throw new ArgumentException("A data final não pode ser antes da inicial.");
        if (fim.DayNumber - inicio.DayNumber > 366) throw new ArgumentException("Escolha um período de até um ano.");

        var pagas = _painelRepo.VendasPagas(inicio, fim);
        var itens = _painelRepo.ItensVendidos(inicio, fim);
        var perdas = _painel.Perdas(inicio, fim).Ocorrencias;
        var faturamento = pagas.Sum(v => v.Total);
        var proteinas = itens.Where(i => i.Categoria == Categorias.Proteina).ToList();

        return new ResumoVendas
        {
            De = inicio,
            Ate = fim,
            Faturamento = faturamento,
            QuantidadeVendas = pagas.Count,
            TicketMedio = pagas.Count > 0 ? Math.Round(faturamento / pagas.Count, 2) : 0,
            FormasPagamento = pagas
                .GroupBy(v => v.FormaPagamento ?? "—")
                .Select(g => new ValorPorForma { Forma = g.Key, Quantidade = g.Count(), Valor = g.Sum(v => v.Total) })
                .OrderByDescending(f => f.Valor)
                .ToList(),
            Refeicoes = AgruparPorNome(itens.Where(i => i.Categoria == Categorias.Refeicao)),
            ProteinasExtras = proteinas.Sum(i => i.Quantidade),
            ValorProteinasExtras = proteinas.Sum(i => i.Subtotal),
            Bebidas = AgruparPorNome(itens.Where(i => i.Categoria == Categorias.Bebida)),
            Cancelamentos = perdas.Count(o => o.Tipo == "Cancelamento"),
            ValorCancelado = perdas.Where(o => o.Tipo == "Cancelamento").Sum(o => o.Valor),
            Estornos = perdas.Count(o => o.Tipo == "Estorno"),
            ValorEstornado = perdas.Where(o => o.Tipo == "Estorno").Sum(o => o.Valor),
            Vendas = _vendas.Listar(new FiltroVendas { De = inicio, Ate = fim, Limite = null })
                .OrderBy(v => v.DataOperacional).ThenBy(v => v.Numero)
                .ToList(),
        };
    }

    private static List<QuantidadePorNome> AgruparPorNome(IEnumerable<ItemVenda> itens)
        => itens.GroupBy(i => i.NomeProduto)
            .Select(g => new QuantidadePorNome { Nome = g.Key, Quantidade = g.Sum(i => i.Quantidade), Valor = g.Sum(i => i.Subtotal) })
            .OrderByDescending(x => x.Quantidade)
            .ToList();
}
