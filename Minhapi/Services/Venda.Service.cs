using System.Transactions; // ✅ ADICIONADO: Para transações distribuídas (EF Core + Dapper)
using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

public class VendaService : IVendaService
{
    private readonly IVendaRepository _vendaRepo;
    private readonly IProdutoRepository _produtoRepo;
    private readonly IClienteRepository _clienteRepo;

    public VendaService(IVendaRepository vendaRepo, IProdutoRepository produtoRepo, IClienteRepository clienteRepo)
    {
        _vendaRepo = vendaRepo;
        _produtoRepo = produtoRepo;
        _clienteRepo = clienteRepo;
    }

    public IEnumerable<VendaDetalhada> GetAll(string? clienteNome = null)
        => _vendaRepo.GetAll(clienteNome);

    public Venda? GetById(int id)
        => _vendaRepo.GetById(id);

    public Venda Create(int clienteId, int produtoId, int quantidade)
    {
        if (quantidade <= 0) throw new ArgumentException("A quantidade deve ser maior que zero.");

        var cliente = _clienteRepo.GetById(clienteId) ?? throw new KeyNotFoundException("Cliente não encontrado.");
        if (!cliente.Ativo) throw new ArgumentException("Cliente inativo não pode realizar compras.");

        var produto = _produtoRepo.GetById(produtoId) ?? throw new KeyNotFoundException("Produto não encontrado.");
        if (!produto.Ativo) throw new ArgumentException("Produto inativo não pode ser vendido.");
        if (produto.Estoque < quantidade) throw new ArgumentException("Estoque insuficiente para o produto informado.");

        var venda = new Venda
        {
            ClienteId = clienteId,
            ProdutoId = produtoId,
            Quantidade = quantidade,
            PrecoUnitario = produto.Preco,
            ValorTotal = produto.Preco * quantidade,
            DataVenda = DateTime.Now
        };

        // Transação garante que, se falhar ao salvar a venda, o estoque não é descontado
        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        _produtoRepo.DecrementarEstoque(produtoId, quantidade);
        _vendaRepo.Add(venda);
        scope.Complete(); // ✅ Confirma a transação

        return venda;
    }

    public Venda Update(int id, int clienteId, int produtoId, int quantidade)
    {
        if (quantidade <= 0) throw new ArgumentException("A quantidade deve ser maior que zero.");

        var vendaAntiga = _vendaRepo.GetById(id) ?? throw new KeyNotFoundException("Venda não encontrada.");

        var cliente = _clienteRepo.GetById(clienteId) ?? throw new KeyNotFoundException("Cliente não encontrado.");
        if (!cliente.Ativo) throw new ArgumentException("Cliente inativo não pode realizar compras.");

        var produtoNovo = _produtoRepo.GetById(produtoId) ?? throw new KeyNotFoundException("Produto não encontrado.");
        if (!produtoNovo.Ativo) throw new ArgumentException("Produto inativo não pode ser vendido.");

        // ✅ CORREÇÃO DO BUG: Cálculo líquido do estoque necessário
        int estoqueNecessario = quantidade;
        if (vendaAntiga.ProdutoId == produtoId)
        {
            // Se for o mesmo produto, só precisamos da diferença líquida
            estoqueNecessario = quantidade - vendaAntiga.Quantidade;
        }

        if (produtoNovo.Estoque < estoqueNecessario)
        {
            throw new ArgumentException("Estoque insuficiente para a nova quantidade informada.");
        }

        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);

        // 1. Se mudou de produto, devolve ao antigo
        if (vendaAntiga.ProdutoId != produtoId)
        {
            _produtoRepo.IncrementarEstoque(vendaAntiga.ProdutoId, vendaAntiga.Quantidade);
        }

        // 2. Desconta a quantidade líquida do produto novo (ou do mesmo produto)
        _produtoRepo.DecrementarEstoque(produtoId, estoqueNecessario);

        // 3. Atualiza a venda
        var vendaAtualizada = new Venda
        {
            Id = id,
            ClienteId = clienteId,
            ProdutoId = produtoId,
            Quantidade = quantidade,
            PrecoUnitario = produtoNovo.Preco,
            ValorTotal = produtoNovo.Preco * quantidade,
            DataVenda = vendaAntiga.DataVenda
        };

        _vendaRepo.Update(vendaAtualizada);
        scope.Complete(); // ✅ Confirma a transação

        return vendaAtualizada;
    }

    public void Delete(int id)
    {
        var venda = _vendaRepo.GetById(id) ?? throw new KeyNotFoundException("Venda não encontrada.");
        
        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        
        // Devolve a quantidade ao estoque
        _produtoRepo.IncrementarEstoque(venda.ProdutoId, venda.Quantidade);
        
        // Exclui a venda
        _vendaRepo.Delete(id);
        
        scope.Complete(); // ✅ Confirma a transação
    }
}