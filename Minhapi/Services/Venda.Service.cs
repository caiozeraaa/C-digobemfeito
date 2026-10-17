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

        _produtoRepo.DecrementarEstoque(produtoId, quantidade);
        _vendaRepo.Add(venda);
        return venda;
    }

    // ✅ NOVO: Atualizar Venda com reversão de estoque
    public Venda Update(int id, int clienteId, int produtoId, int quantidade)
    {
        if (quantidade <= 0) throw new ArgumentException("A quantidade deve ser maior que zero.");

        var vendaAntiga = _vendaRepo.GetById(id) ?? throw new KeyNotFoundException("Venda não encontrada.");

        var cliente = _clienteRepo.GetById(clienteId) ?? throw new KeyNotFoundException("Cliente não encontrado.");
        if (!cliente.Ativo) throw new ArgumentException("Cliente inativo não pode realizar compras.");

        var produtoNovo = _produtoRepo.GetById(produtoId) ?? throw new KeyNotFoundException("Produto não encontrado.");
        if (!produtoNovo.Ativo) throw new ArgumentException("Produto inativo não pode ser vendido.");

        // 1. Devolver a quantidade antiga ao produto antigo
        _produtoRepo.IncrementarEstoque(vendaAntiga.ProdutoId, vendaAntiga.Quantidade);

        // 2. Validar se o produto novo tem estoque para a NOVA quantidade
        if (produtoNovo.Estoque < quantidade)
        {
            // Se falhar, precisamos reverter a devolução do passo 1 para não corromper o banco
            _produtoRepo.DecrementarEstoque(vendaAntiga.ProdutoId, vendaAntiga.Quantidade);
            throw new ArgumentException("Estoque insuficiente para a nova quantidade informada.");
        }

        // 3. Descontar a nova quantidade do produto novo
        _produtoRepo.DecrementarEstoque(produtoId, quantidade);

        // 4. Recalcular valores (Backend é a fonte da verdade)
        var vendaAtualizada = new Venda
        {
            Id = id,
            ClienteId = clienteId,
            ProdutoId = produtoId,
            Quantidade = quantidade,
            PrecoUnitario = produtoNovo.Preco,
            ValorTotal = produtoNovo.Preco * quantidade,
            DataVenda = vendaAntiga.DataVenda // Mantém a data original da venda
        };

        _vendaRepo.Update(vendaAtualizada);
        return vendaAtualizada;
    }

    // ✅ NOVO: Excluir Venda com devolução de estoque
    public void Delete(int id)
    {
        var venda = _vendaRepo.GetById(id) ?? throw new KeyNotFoundException("Venda não encontrada.");
        
        // Devolve a quantidade ao estoque do produto
        _produtoRepo.IncrementarEstoque(venda.ProdutoId, venda.Quantidade);
        
        _vendaRepo.Delete(id);
    }
}