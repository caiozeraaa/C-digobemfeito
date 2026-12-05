using Microsoft.EntityFrameworkCore;
using Minhaapi.Data;
using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface IPainelRepository
{
    List<Venda> VendasPagas(DateOnly de, DateOnly ate);
    List<ItemVenda> ItensVendidos(DateOnly de, DateOnly ate);
    int AtendimentosAbertos();
    List<Produto> EstoqueBaixo();
    List<(ItemVenda Item, Venda Venda)> ItensRemovidosEntre(DateTime inicio, DateTime fim);
    List<Venda> CanceladasEntre(DateTime inicio, DateTime fim);
    List<(Estorno Estorno, Venda Venda)> EstornosEntre(DateTime inicio, DateTime fim);
}

// Consultas do Painel do Dono. Todas só LEEM (AsNoTracking).
public class PainelRepository : IPainelRepository
{
    private readonly AppDbContext _db;

    public PainelRepository(AppDbContext db) => _db = db;

    public List<Venda> VendasPagas(DateOnly de, DateOnly ate)
        => _db.Vendas.AsNoTracking()
            .Where(v => v.Status == StatusVenda.Paga && v.DataOperacional >= de && v.DataOperacional <= ate)
            .ToList();

    // Itens não removidos das vendas pagas do período
    public List<ItemVenda> ItensVendidos(DateOnly de, DateOnly ate)
        => _db.ItensVenda.AsNoTracking()
            .Where(i => !i.Removido && _db.Vendas.Any(v => v.Id == i.VendaId && v.Status == StatusVenda.Paga
                                                          && v.DataOperacional >= de && v.DataOperacional <= ate))
            .ToList();

    public int AtendimentosAbertos()
        => _db.Vendas.Count(v => v.Status == StatusVenda.Aberta || v.Status == StatusVenda.Apresentada);

    public List<Produto> EstoqueBaixo()
        => _db.Produtos.AsNoTracking()
            .Where(p => p.Categoria == Categorias.Bebida && p.Ativo && p.Estoque <= p.EstoqueMinimo)
            .OrderBy(p => p.Estoque)
            .ToList();

    public List<(ItemVenda Item, Venda Venda)> ItensRemovidosEntre(DateTime inicio, DateTime fim)
        => _db.ItensVenda.AsNoTracking()
            .Where(i => i.Removido && i.RemovidoEm >= inicio && i.RemovidoEm < fim)
            .Join(_db.Vendas, i => i.VendaId, v => v.Id, (i, v) => new { i, v })
            .AsEnumerable()
            .Select(x => (x.i, x.v))
            .ToList();

    public List<Venda> CanceladasEntre(DateTime inicio, DateTime fim)
        => _db.Vendas.AsNoTracking()
            .Where(v => v.Status == StatusVenda.Cancelada && v.CanceladaEm >= inicio && v.CanceladaEm < fim)
            .ToList();

    public List<(Estorno Estorno, Venda Venda)> EstornosEntre(DateTime inicio, DateTime fim)
        => _db.Estornos.AsNoTracking()
            .Where(e => e.CriadoEm >= inicio && e.CriadoEm < fim)
            .Join(_db.Vendas, e => e.VendaId, v => v.Id, (e, v) => new { e, v })
            .AsEnumerable()
            .Select(x => (x.e, x.v))
            .ToList();
}
