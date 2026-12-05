using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Minhaapi.Data;
using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface ICaixaRepository
{
    Caixa? Aberto();
    Caixa? TravarAberto();
    Caixa? BuscarPorId(int id);
    List<Caixa> Listar(DateOnly de, DateOnly ate);
    void Adicionar(Caixa caixa);
    void AdicionarMovimento(MovimentoCaixa movimento);
    List<MovimentoCaixa> Movimentos(int caixaId);
    int AtendimentosAbertos();
    List<Venda> VendasDoCaixa(int caixaId);
    List<(Estorno Estorno, Venda Venda)> EstornosDoCaixa(int caixaId);
    void Salvar();
    IDbContextTransaction IniciarTransacao();
}

public class CaixaRepository : ICaixaRepository
{
    private readonly AppDbContext _db;

    public CaixaRepository(AppDbContext db) => _db = db;

    // Só para ler (sem travar)
    public Caixa? Aberto()
        => _db.Caixas.AsNoTracking().FirstOrDefault(c => c.Status == StatusCaixa.Aberto);

    // Usado DENTRO de uma transação por tudo que depende do caixa aberto (abrir atendimento,
    // estorno, sangria, suprimento, fechamento). O FOR UPDATE faz essas ações acontecerem
    // uma de cada vez: um atendimento não consegue "entrar" num caixa que está sendo fechado.
    public Caixa? TravarAberto()
    {
        _db.Database.ExecuteSqlRaw("SELECT id FROM caixas WHERE status = 'Aberto' FOR UPDATE");
        return _db.Caixas.FirstOrDefault(c => c.Status == StatusCaixa.Aberto);
    }

    public Caixa? BuscarPorId(int id) => _db.Caixas.AsNoTracking().FirstOrDefault(c => c.Id == id);

    public List<Caixa> Listar(DateOnly de, DateOnly ate)
        => _db.Caixas.AsNoTracking()
            .Where(c => c.DataOperacional >= de && c.DataOperacional <= ate)
            .OrderByDescending(c => c.AbertoEm)
            .ToList();

    public void Adicionar(Caixa caixa)
    {
        _db.Caixas.Add(caixa);
        _db.SaveChanges();
    }

    public void AdicionarMovimento(MovimentoCaixa movimento) => _db.MovimentosCaixa.Add(movimento);

    public List<MovimentoCaixa> Movimentos(int caixaId)
        => _db.MovimentosCaixa.AsNoTracking().Where(m => m.CaixaId == caixaId).OrderBy(m => m.CriadoEm).ToList();

    // Qualquer atendimento em andamento impede o fechamento (regra 30)
    public int AtendimentosAbertos()
        => _db.Vendas.Count(v => v.Status == StatusVenda.Aberta || v.Status == StatusVenda.Apresentada);

    public List<Venda> VendasDoCaixa(int caixaId)
        => _db.Vendas.AsNoTracking().Where(v => v.CaixaId == caixaId).OrderBy(v => v.AbertaEm).ToList();

    public List<(Estorno Estorno, Venda Venda)> EstornosDoCaixa(int caixaId)
        => _db.Estornos.AsNoTracking()
            .Where(e => e.CaixaId == caixaId)
            .Join(_db.Vendas.AsNoTracking(), e => e.VendaId, v => v.Id, (e, v) => new { e, v })
            .OrderBy(x => x.e.CriadoEm)
            .AsEnumerable()
            .Select(x => (x.e, x.v))
            .ToList();

    public void Salvar() => _db.SaveChanges();

    public IDbContextTransaction IniciarTransacao() => _db.Database.BeginTransaction();
}
