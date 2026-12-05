using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Minhaapi.Data;
using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface IEstoqueRepository
{
    // Só adiciona ao contexto: quem grava é o Salvar() de quem chamou (a venda ou a movimentação manual),
    // assim o histórico entra na MESMA transação da mudança de estoque.
    void Registrar(MovimentacaoEstoque movimentacao);
    List<MovimentacaoEstoqueResponse> Listar(int? produtoId, DateTime inicio, DateTime fim, int limite);
    void Salvar();
    IDbContextTransaction IniciarTransacao();
}

public class EstoqueRepository : IEstoqueRepository
{
    private readonly AppDbContext _db;

    public EstoqueRepository(AppDbContext db) => _db = db;

    public void Registrar(MovimentacaoEstoque movimentacao) => _db.MovimentacoesEstoque.Add(movimentacao);

    // Junta produto, usuário e venda numa consulta só (LEFT JOIN na venda, que é opcional)
    public List<MovimentacaoEstoqueResponse> Listar(int? produtoId, DateTime inicio, DateTime fim, int limite)
    {
        var consulta = _db.MovimentacoesEstoque.AsNoTracking()
            .Where(m => m.CriadoEm >= inicio && m.CriadoEm < fim);
        if (produtoId is int id) consulta = consulta.Where(m => m.ProdutoId == id);

        var linhas = (from m in consulta
                      join p in _db.Produtos on m.ProdutoId equals p.Id
                      join u in _db.Usuarios on m.UsuarioId equals u.Id
                      join v in _db.Vendas on m.VendaId equals v.Id into vendas
                      from v in vendas.DefaultIfEmpty()
                      orderby m.CriadoEm descending, m.Id descending
                      select new { m, Produto = p.Nome, Usuario = u.Nome, Numero = (int?)v.Numero, Data = (DateOnly?)v.DataOperacional })
                     .Take(limite)
                     .ToList();

        return linhas.Select(x => new MovimentacaoEstoqueResponse
        {
            Id = x.m.Id,
            ProdutoId = x.m.ProdutoId,
            Produto = x.Produto,
            Tipo = x.m.Tipo,
            Quantidade = x.m.Quantidade,
            EstoqueDepois = x.m.EstoqueDepois,
            Motivo = x.m.Motivo,
            Usuario = x.Usuario,
            Venda = x.Numero is int n ? $"#{n:000} de {x.Data:dd/MM}" : null,
            CriadoEm = x.m.CriadoEm,
        }).ToList();
    }

    public void Salvar() => _db.SaveChanges();

    public IDbContextTransaction IniciarTransacao() => _db.Database.BeginTransaction();
}
