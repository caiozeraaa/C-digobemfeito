using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

public interface IEstoqueService
{
    bool BaixarPorVenda(int produtoId, int quantidade, bool permitirNegativo, int usuarioId, int vendaId);
    void DevolverPorVenda(int produtoId, int quantidade, int usuarioId, int vendaId, string motivo);
    void RegistrarEstoqueInicial(Produto bebida, int usuarioId);
    MovimentacaoEstoqueResponse Movimentar(MovimentarEstoqueRequest req, int usuarioId);
    List<MovimentacaoEstoqueResponse> Historico(int? produtoId, DateOnly? de, DateOnly? ate);
}

// Toda mudança de estoque passa por aqui e deixa uma linha no histórico (regra 23).
// As automáticas (venda e devolução) rodam DENTRO da transação do atendimento: se a venda
// falhar, a baixa e o histórico voltam juntos.
public class EstoqueService : IEstoqueService
{
    private const int QuantidadeMaxima = 10000;

    private readonly IProdutoRepository _produtos;
    private readonly IEstoqueRepository _estoque;

    public EstoqueService(IProdutoRepository produtos, IEstoqueRepository estoque)
    {
        _produtos = produtos;
        _estoque = estoque;
    }

    // ---------- Automáticas (chamadas pelo VendaService) ----------

    public bool BaixarPorVenda(int produtoId, int quantidade, bool permitirNegativo, int usuarioId, int vendaId)
    {
        // A baixa continua atômica (UPDATE ... WHERE estoque >= q); só depois lemos como ficou
        if (!_produtos.BaixarEstoque(produtoId, quantidade, permitirNegativo)) return false;
        Registrar(produtoId, TiposMovimentacaoEstoque.Venda, -quantidade, null, usuarioId, vendaId);
        return true;
    }

    public void DevolverPorVenda(int produtoId, int quantidade, int usuarioId, int vendaId, string motivo)
    {
        _produtos.DevolverEstoque(produtoId, quantidade);
        Registrar(produtoId, TiposMovimentacaoEstoque.Devolucao, quantidade, motivo, usuarioId, vendaId);
    }

    // Bebida recém-cadastrada: o estoque informado no cadastro vira a primeira "Entrada"
    public void RegistrarEstoqueInicial(Produto bebida, int usuarioId)
    {
        if (bebida.Categoria != Categorias.Bebida || (bebida.Estoque ?? 0) <= 0) return;
        _estoque.Registrar(new MovimentacaoEstoque
        {
            ProdutoId = bebida.Id, Tipo = TiposMovimentacaoEstoque.Entrada, Quantidade = bebida.Estoque!.Value,
            EstoqueDepois = bebida.Estoque.Value, Motivo = "Estoque inicial (cadastro)", UsuarioId = usuarioId, CriadoEm = DateTime.Now,
        });
        _estoque.Salvar();
    }

    // ---------- Manuais (só Administrador) ----------

    public MovimentacaoEstoqueResponse Movimentar(MovimentarEstoqueRequest req, int usuarioId)
    {
        if (!TiposMovimentacaoEstoque.Manuais.Contains(req.Tipo))
            throw new ArgumentException("Tipo inválido. Use Entrada, Saida ou Ajuste.");
        var motivo = (req.Motivo ?? "").Trim();
        if (motivo.Length < 3) throw new ArgumentException("Informe o motivo.");
        if (motivo.Length > 200) motivo = motivo[..200];
        var minimo = req.Tipo == TiposMovimentacaoEstoque.Ajuste ? 0 : 1; // ajuste pode zerar o estoque
        if (req.Quantidade < minimo || req.Quantidade > QuantidadeMaxima)
            throw new ArgumentException($"A quantidade deve ser de {minimo} a {QuantidadeMaxima}.");

        using var transacao = _estoque.IniciarTransacao();
        // Trava a bebida: ninguém vende nem movimenta no meio da conta "atual → novo"
        var produto = _produtos.TravarProduto(req.ProdutoId);
        if (produto == null || produto.Categoria != Categorias.Bebida)
            throw new ArgumentException("Só bebidas têm controle de estoque.");

        var atual = produto.Estoque ?? 0;
        var novo = req.Tipo switch
        {
            TiposMovimentacaoEstoque.Entrada => atual + req.Quantidade,
            TiposMovimentacaoEstoque.Saida => atual - req.Quantidade,
            _ => req.Quantidade, // Ajuste: o estoque passa a ser o contado
        };
        if (novo < 0)
            throw new RegraDeNegocioException($"Saída maior que o estoque de {produto.Nome} ({atual}).");
        if (novo == atual)
            throw new RegraDeNegocioException($"O estoque de {produto.Nome} já é {atual}. Nada a ajustar.");

        _produtos.DefinirEstoque(produto.Id, novo);
        var movimentacao = Registrar(produto.Id, req.Tipo, novo - atual, motivo, usuarioId, null, novo);
        _estoque.Salvar();
        transacao.Commit();

        return Historico(produto.Id, null, null).First(m => m.Id == movimentacao.Id);
    }

    public List<MovimentacaoEstoqueResponse> Historico(int? produtoId, DateOnly? de, DateOnly? ate)
    {
        var fim = (ate ?? DateOnly.FromDateTime(DateTime.Now)).AddDays(1).ToDateTime(TimeOnly.MinValue);
        var inicio = (de ?? DateOnly.FromDateTime(DateTime.Now).AddDays(-29)).ToDateTime(TimeOnly.MinValue);
        if (inicio >= fim) throw new ArgumentException("A data inicial é depois da final.");
        return _estoque.Listar(produtoId, inicio, fim, 500);
    }

    // estoqueDepois: nas manuais já sabemos; nas automáticas lemos do banco depois do UPDATE
    private MovimentacaoEstoque Registrar(int produtoId, string tipo, int quantidade, string? motivo, int usuarioId, int? vendaId, int? estoqueDepois = null)
    {
        var movimentacao = new MovimentacaoEstoque
        {
            ProdutoId = produtoId, Tipo = tipo, Quantidade = quantidade,
            EstoqueDepois = estoqueDepois ?? _produtos.EstoqueAtual(produtoId),
            Motivo = motivo, UsuarioId = usuarioId, VendaId = vendaId, CriadoEm = DateTime.Now,
        };
        _estoque.Registrar(movimentacao);
        return movimentacao;
    }
}
