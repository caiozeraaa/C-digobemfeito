using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Minhaapi.Data;
using Minhaapi.models;

namespace Minhaapi.Repositories;

public class FiltroVendas
{
    public DateOnly? De { get; set; }
    public DateOnly? Ate { get; set; }
    public string? Status { get; set; }
    public string? FormaPagamento { get; set; }
    public string? Busca { get; set; }        // numero do atendimento, ficha ou nome do cliente
    public bool ApenasAbertas { get; set; }   // aberta ou apresentada, de qualquer dia
    public int? Limite { get; set; } = 300;   // a tela mostra no maximo 300; a exportacao usa null (sem limite)
}

public interface IVendaRepository
{
    Venda? BuscarComItens(int id);
    Venda? TravarEBuscar(int id);
    List<Venda> Listar(FiltroVendas filtro);
    int ProximoNumero(DateOnly data);
    bool FichaEmUso(int ficha, int? ignorarVendaId);
    void Adicionar(Venda venda);
    void Descartar(Venda venda);
    Estorno? BuscarEstorno(int vendaId);
    bool ExisteEstorno(int vendaId);
    void AdicionarEstorno(Estorno estorno);
    void Salvar();
    IDbContextTransaction IniciarTransacao();
}

public class VendaRepository : IVendaRepository
{
    private readonly AppDbContext _db;

    public VendaRepository(AppDbContext db) => _db = db;

    // com rastreamento (sem asnotracking): o service altera a venda e os itens e depois chama salvar()
    public Venda? BuscarComItens(int id)
        => _db.Vendas.Include(v => v.Itens).Include(v => v.Cliente).FirstOrDefault(v => v.Id == id);

    // usado no inicio de toda alteracao de atendimento, ja dentro da transacao.
    // select ... for update trava a linha desta venda ate o commit: se dois pedidos mexerem
    // no mesmo atendimento ao mesmo tempo (dois cliques, dois caixas), o segundo espera o
    // primeiro terminar e ja enxerga os itens novos. sem isso, um total poderia sobrescrever o outro.
    public Venda? TravarEBuscar(int id)
    {
        _db.Database.ExecuteSqlInterpolated($"SELECT id FROM vendas WHERE id = {id} FOR UPDATE");
        return BuscarComItens(id);
    }

    public List<Venda> Listar(FiltroVendas f)
    {
        var consulta = _db.Vendas.AsNoTracking().Include(v => v.Itens).Include(v => v.Cliente).AsQueryable();

        if (f.ApenasAbertas)
            consulta = consulta.Where(v => v.Status == StatusVenda.Aberta || v.Status == StatusVenda.Apresentada);
        else
        {
            if (f.De.HasValue) consulta = consulta.Where(v => v.DataOperacional >= f.De.Value);
            if (f.Ate.HasValue) consulta = consulta.Where(v => v.DataOperacional <= f.Ate.Value);
        }

        if (!string.IsNullOrWhiteSpace(f.Status)) consulta = consulta.Where(v => v.Status == f.Status);
        if (!string.IsNullOrWhiteSpace(f.FormaPagamento)) consulta = consulta.Where(v => v.FormaPagamento == f.FormaPagamento);

        if (!string.IsNullOrWhiteSpace(f.Busca))
        {
            var texto = f.Busca.Trim().TrimStart('#');
            // numero: procura pelo numero do atendimento ou pela ficha. texto: pelo nome do cliente.
            consulta = int.TryParse(texto, out var numero)
                ? consulta.Where(v => v.Numero == numero || v.Ficha == numero)
                : consulta.Where(v => v.Cliente != null && v.Cliente.Nome.Contains(texto));
        }

        var ordenada = consulta.OrderByDescending(v => v.AbertaEm);
        return (f.Limite is int limite ? ordenada.Take(limite) : ordenada).ToList();
    }

    public int ProximoNumero(DateOnly data)
        => (_db.Vendas.Where(v => v.DataOperacional == data).Max(v => (int?)v.Numero) ?? 0) + 1;

    // uma ficha fisica nao pode estar em dois atendimentos abertos ao mesmo tempo
    public bool FichaEmUso(int ficha, int? ignorarVendaId)
        => _db.Vendas.Any(v => v.Ficha == ficha
                            && (v.Status == StatusVenda.Aberta || v.Status == StatusVenda.Apresentada)
                            && v.Id != ignorarVendaId);

    public void Adicionar(Venda venda)
    {
        _db.Vendas.Add(venda);
        _db.SaveChanges();
    }

    // tira a venda da memoria do ef (usado quando o insert falhou e vamos tentar de novo)
    public void Descartar(Venda venda) => _db.Entry(venda).State = EntityState.Detached;

    public Estorno? BuscarEstorno(int vendaId)
        => _db.Estornos.AsNoTracking().FirstOrDefault(e => e.VendaId == vendaId);

    public bool ExisteEstorno(int vendaId) => _db.Estornos.Any(e => e.VendaId == vendaId);

    public void AdicionarEstorno(Estorno estorno) => _db.Estornos.Add(estorno);

    public void Salvar() => _db.SaveChanges();

    public IDbContextTransaction IniciarTransacao() => _db.Database.BeginTransaction();
}
