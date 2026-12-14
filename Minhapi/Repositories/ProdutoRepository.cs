// produtorepository: o unico lugar que consulta e grava a tabela de produtos no banco.
// o repository nao decide regra nenhuma: so busca e grava.

// entity framework core: asnotracking, executeupdate, executesqlinterpolated
using Microsoft.EntityFrameworkCore;
// o appdbcontext (a classe que representa o banco)
using Minhaapi.Data;
// as classes produto e categorias
using Minhaapi.models;
// a interface iprodutorepository
using Minhaapi.Repositories;

// implementa a interface iprodutorepository (o "contrato" do que esta classe faz)
public class ProdutoRepository : IProdutoRepository
{
    // o acesso ao banco
    private readonly AppDbContext _context;

    // construtor: recebe o appdbcontext pela injecao de dependencia
    public ProdutoRepository(AppDbContext context) => _context = context;

    // lista os produtos, com filtro opcional de categoria e de ativos
    public List<Produto> Listar(string? categoria, bool apenasAtivos)
    {
        // comeca a consulta. asnotracking: so leitura (mais rapido, o ef nao vigia mudancas)
        var consulta = _context.Produtos.AsNoTracking().AsQueryable();
        // se veio categoria, filtra por ela
        if (!string.IsNullOrWhiteSpace(categoria))
            consulta = consulta.Where(p => p.Categoria == categoria);
        // se pediu so ativos, filtra
        if (apenasAtivos)
            consulta = consulta.Where(p => p.Ativo);
        // ordena por categoria e nome e executa no banco (tolist)
        return consulta.OrderBy(p => p.Categoria).ThenBy(p => p.Nome).ToList();
    }

    // busca um produto pelo id (ou null se nao existir)
    public Produto? GetById(int id)
        => _context.Produtos.AsNoTracking().FirstOrDefault(p => p.Id == id);

    // cadastra um produto novo
    public void Add(Produto p)
    {
        // prepara o insert
        _context.Produtos.Add(p);
        // grava no banco
        _context.SaveChanges();
    }

    // grava os dados do cadastro, menos o estoque. o estoque so muda por movimentacao
    // (venda, devolucao, entrada, saida, ajuste), sempre com historico. se o update gravasse
    // o estoque lido antes, uma venda feita enquanto o dono editava o preco seria desfeita.
    public void Update(Produto p)
    {
        // marca o produto inteiro como alterado
        _context.Produtos.Update(p);
        // mas diz que o campo estoque nao mudou (nao entra no update)
        _context.Entry(p).Property(x => x.Estoque).IsModified = false;
        // grava no banco
        _context.SaveChanges();
    }

    // le o estoque direto do banco (dentro da transacao ja enxerga a baixa recem-feita)
    public int EstoqueAtual(int produtoId)
        => _context.Produtos.AsNoTracking().Where(p => p.Id == produtoId).Select(p => p.Estoque ?? 0).First();

    // trava a linha do produto ate o commit (movimentacao manual: le, calcula e grava sem ninguem no meio)
    public Produto? TravarProduto(int produtoId)
    {
        // select ... for update: o mysql trava esta linha ate a transacao terminar
        _context.Database.ExecuteSqlInterpolated($"SELECT id FROM produtos WHERE id = {produtoId} FOR UPDATE");
        // depois de travado, le o produto
        return _context.Produtos.AsNoTracking().FirstOrDefault(p => p.Id == produtoId);
    }

    // grava um valor de estoque direto (usado no ajuste de estoque)
    public void DefinirEstoque(int produtoId, int? estoque)
    {
        // update produtos set estoque = @estoque where id = @id
        _context.Produtos
            .Where(p => p.Id == produtoId)
            .ExecuteUpdate(s => s.SetProperty(p => p.Estoque, estoque));
    }

    // grava o nome do arquivo da foto do produto
    public void AtualizarFoto(int id, string? nomeArquivo)
    {
        // update produtos set foto = @nome where id = @id
        _context.Produtos
            .Where(p => p.Id == id)
            .ExecuteUpdate(s => s.SetProperty(p => p.Foto, nomeArquivo));
    }

    // existe outro produto ativo na categoria proteina? (so pode haver a "proteina extra")
    public bool ExisteOutraProteinaAtiva(int idIgnorado)
        => _context.Produtos.Any(p => p.Categoria == Categorias.Proteina && p.Ativo && p.Id != idIgnorado);

    // busca a "proteina extra": o produto ativo da categoria proteina
    public Produto? BuscarProteinaExtra()
        => _context.Produtos.AsNoTracking().FirstOrDefault(p => p.Categoria == Categorias.Proteina && p.Ativo);

    // baixa o estoque num comando so:
    // update produtos set estoque = estoque - q where id = @id and estoque >= q
    // o banco confere e baixa ao mesmo tempo. se dois caixas venderem a ultima lata no mesmo instante,
    // so um update encontra estoque >= q; o outro afeta 0 linhas.
    // (ler o estoque, comparar no c# e depois gravar deixaria uma brecha entre a leitura e a gravacao.)
    public bool BaixarEstoque(int produtoId, int quantidade, bool permitirNegativo)
    {
        // o produto certo
        var consulta = _context.Produtos.Where(p => p.Id == produtoId);
        // se nao pode vender sem estoque, so baixa se tiver quantidade suficiente
        if (!permitirNegativo)
            consulta = consulta.Where(p => p.Estoque >= quantidade);

        // executa o update e recebe quantas linhas o banco alterou
        var linhasAfetadas = consulta.ExecuteUpdate(s => s.SetProperty(p => p.Estoque, p => p.Estoque - quantidade));
        // 1 linha = baixou; 0 linhas = nao tinha estoque
        return linhasAfetadas == 1;
    }

    // devolve unidades ao estoque (item removido, cancelamento, estorno)
    public void DevolverEstoque(int produtoId, int quantidade)
    {
        // update produtos set estoque = estoque + q where id = @id
        _context.Produtos
            .Where(p => p.Id == produtoId)
            .ExecuteUpdate(s => s.SetProperty(p => p.Estoque, p => p.Estoque + quantidade));
    }
}
