using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

// regras dos produtos:
// - cada categoria tem seus campos (refeicao: proteinas incluidas; bebida: estoque e minimo);
// - so pode existir um produto ativo na categoria proteina (a "proteina extra"),
//   porque e ele que a venda usa para cobrar as proteinas a mais;
// - produto nunca e apagado (pode ter vendas): e desativado.
public class ProdutoService : IProdutoService
{
    private readonly IProdutoRepository _repo;
    private readonly IFotoService _fotoService;
    private readonly IEstoqueService _estoque;

    public ProdutoService(IProdutoRepository repo, IFotoService fotoService, IEstoqueService estoque)
    {
        _repo = repo;
        _fotoService = fotoService;
        _estoque = estoque;
    }

    public List<Produto> Listar(string? categoria, bool apenasAtivos)
        => _repo.Listar(categoria, apenasAtivos);

    public Produto? GetById(int id) => _repo.GetById(id);

    public Produto Criar(ProdutoRequest req, int usuarioId)
    {
        var produto = new Produto();
        PreencherEValidar(produto, req);
        if (produto.Categoria == Categorias.Proteina && _repo.ExisteOutraProteinaAtiva(0))
            throw new ArgumentException("Já existe um produto ativo na categoria Proteína. Desative-o antes de criar outro.");
        _repo.Add(produto);
        _estoque.RegistrarEstoqueInicial(produto, usuarioId); // o estoque do cadastro vira a 1a entrada do historico
        return produto;
    }

    // editar nao muda o estoque de uma bebida: para isso existe a tela de estoque (entrada, saida, ajuste),
    // que deixa historico. o estoque enviado aqui so vale se o produto esta virando bebida agora.
    public Produto Atualizar(int id, ProdutoRequest req, int usuarioId)
    {
        var produto = _repo.GetById(id) ?? throw new KeyNotFoundException("Produto não encontrado.");
        var eraBebida = produto.Categoria == Categorias.Bebida;
        var estoqueAntes = produto.Estoque;
        PreencherEValidar(produto, req);
        if (produto.Ativo && produto.Categoria == Categorias.Proteina && _repo.ExisteOutraProteinaAtiva(id))
            throw new ArgumentException("Já existe outro produto ativo na categoria Proteína.");
        _repo.Update(produto); // foto, ativo e estoque nao mudam por aqui

        var ehBebida = produto.Categoria == Categorias.Bebida;
        if (ehBebida && !eraBebida)
        {
            _repo.DefinirEstoque(id, produto.Estoque);
            _estoque.RegistrarEstoqueInicial(produto, usuarioId);
        }
        else if (eraBebida && !ehBebida)
            _repo.DefinirEstoque(id, null);
        else if (ehBebida)
            produto.Estoque = estoqueAntes; // devolve o estoque real, nao o que veio no formulario
        return produto;
    }

    public Produto AlterarAtivo(int id, bool ativo)
    {
        var produto = _repo.GetById(id) ?? throw new KeyNotFoundException("Produto não encontrado.");
        if (ativo && produto.Categoria == Categorias.Proteina && _repo.ExisteOutraProteinaAtiva(id))
            throw new ArgumentException("Já existe outro produto ativo na categoria Proteína. Desative-o antes.");
        produto.Ativo = ativo;
        _repo.Update(produto);
        return produto;
    }

    // copia os dados do pedido para o produto, conferindo as regras de cada categoria.
    private static void PreencherEValidar(Produto produto, ProdutoRequest req)
    {
        var nome = (req.Nome ?? "").Trim();
        if (nome.Length == 0) throw new ArgumentException("Informe o nome do produto.");
        if (nome.Length > 100) throw new ArgumentException("O nome pode ter no máximo 100 caracteres.");
        if (!Categorias.Todas.Contains(req.Categoria))
            throw new ArgumentException("Categoria inválida. Use Refeicao, Proteina ou Bebida.");
        if (req.Preco < 0) throw new ArgumentException("O preço não pode ser negativo.");

        produto.Nome = nome;
        produto.Categoria = req.Categoria;
        produto.Preco = Math.Round(req.Preco, 2);

        // zera os campos que nao pertencem a categoria, para nao sobrar lixo no banco
        produto.ProteinasIncluidas = null;
        produto.Estoque = null;
        produto.EstoqueMinimo = null;

        if (req.Categoria == Categorias.Refeicao)
        {
            if (req.ProteinasIncluidas is null or < 0)
                throw new ArgumentException("Informe quantas proteínas a refeição inclui (0 ou mais).");
            produto.ProteinasIncluidas = req.ProteinasIncluidas;
        }
        else if (req.Categoria == Categorias.Bebida)
        {
            if (req.Estoque is null or < 0) throw new ArgumentException("Informe o estoque (0 ou mais).");
            if (req.EstoqueMinimo is null or < 0) throw new ArgumentException("Informe o estoque mínimo (0 ou mais).");
            produto.Estoque = req.Estoque;
            produto.EstoqueMinimo = req.EstoqueMinimo;
        }
    }

    // salva a nova foto; se o banco falhar, apaga o arquivo novo (para nao sobrar arquivo orfao).
    // so depois de tudo certo apaga a foto antiga.
    public async Task<string> SalvarFoto(int id, IFormFile arquivo)
    {
        var produto = _repo.GetById(id) ?? throw new KeyNotFoundException("Produto não encontrado.");
        var antiga = produto.Foto;
        var nome = await _fotoService.SalvarAsync(arquivo);

        try
        {
            _repo.AtualizarFoto(id, nome);
        }
        catch
        {
            _fotoService.Deletar(nome);
            throw;
        }

        _fotoService.Deletar(antiga);
        return $"/uploads/produtos/{nome}";
    }

    public void RemoverFoto(int id)
    {
        var produto = _repo.GetById(id) ?? throw new KeyNotFoundException("Produto não encontrado.");
        if (string.IsNullOrEmpty(produto.Foto)) return;
        _repo.AtualizarFoto(id, null);
        _fotoService.Deletar(produto.Foto);
    }
}
