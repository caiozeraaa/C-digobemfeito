using Microsoft.EntityFrameworkCore;
using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

public interface IVendaService
{
    List<VendaResponse> Listar(FiltroVendas filtro);
    VendaResponse Detalhe(int id);
    VendaResponse Abrir(AbrirVendaRequest req, int usuarioId);
    VendaResponse AdicionarRefeicao(int vendaId, AdicionarRefeicaoRequest req, int usuarioId);
    VendaResponse AdicionarBebida(int vendaId, AdicionarBebidaRequest req, int usuarioId);
    VendaResponse RemoverItem(int vendaId, int itemId, AutorizacaoRequest req, int usuarioId);
    VendaResponse VincularCliente(int vendaId, int? clienteId);
    VendaResponse Receber(int vendaId);
    VendaResponse Reabrir(int vendaId);
    VendaResponse Pagar(int vendaId, PagarRequest req, int usuarioId);
    VendaResponse Cancelar(int vendaId, AutorizacaoRequest req, int usuarioId);
    VendaResponse Estornar(int vendaId, EstornarRequest req, int usuarioId);
}

// Todas as regras do atendimento (seção 4) ficam aqui.
// Regra de ouro: TODO valor em dinheiro é calculado no servidor, a partir do preço do banco.
public class VendaService : IVendaService
{
    private const int MaxProteinas = 20;  // limite de sanidade (evita digitar 300 por engano)
    private const int MaxQuantidadeBebida = 50;

    private readonly IVendaRepository _vendas;
    private readonly IProdutoRepository _produtos;
    private readonly IClienteRepository _clientes;
    private readonly IUsuarioRepository _usuarios;
    private readonly IConfiguracaoRepository _configuracoes;
    private readonly IAutorizacaoService _autorizacao;
    private readonly INotificacaoService _notificacao;
    private readonly IEmailVendaService _emails;
    private readonly ICaixaRepository _caixas;
    private readonly IEstoqueService _estoque;

    public VendaService(IVendaRepository vendas, IProdutoRepository produtos, IClienteRepository clientes,
        IUsuarioRepository usuarios, IConfiguracaoRepository configuracoes, IAutorizacaoService autorizacao,
        INotificacaoService notificacao, IEmailVendaService emails, ICaixaRepository caixas, IEstoqueService estoque)
    {
        _caixas = caixas;
        _estoque = estoque;
        _notificacao = notificacao;
        _emails = emails;
        _vendas = vendas;
        _produtos = produtos;
        _clientes = clientes;
        _usuarios = usuarios;
        _configuracoes = configuracoes;
        _autorizacao = autorizacao;
    }

    // ---------- Consultas ----------

    public List<VendaResponse> Listar(FiltroVendas filtro)
    {
        if (!filtro.ApenasAbertas)
        {
            // Sem período informado: o dia de hoje
            var hoje = DiaOperacional();
            filtro.De ??= filtro.Ate ?? hoje;
            filtro.Ate ??= filtro.De;
        }
        var vendas = _vendas.Listar(filtro);
        var nomes = _usuarios.NomesPorIds(vendas.SelectMany(IdsDeUsuarios));
        // Na lista vão só os dados do atendimento; os itens vêm no detalhe (GET /api/vendas/{id})
        return vendas.Select(v => Montar(v, nomes, comItens: false, estorno: null)).ToList();
    }

    public VendaResponse Detalhe(int id)
    {
        var venda = _vendas.BuscarComItens(id) ?? throw new KeyNotFoundException("Atendimento não encontrado.");
        return MontarDetalhe(venda);
    }

    // ---------- Abrir ----------

    public VendaResponse Abrir(AbrirVendaRequest req, int usuarioId)
    {
        var config = _configuracoes.Obter();
        if (req.Ficha is null && config.FichaObrigatoria)
            throw new ArgumentException("Informe o número da ficha.");
        if (req.Ficha is <= 0 or > 9999)
            throw new ArgumentException("A ficha deve ser um número de 1 a 9999.");
        if (req.Ficha is int ficha && _vendas.FichaEmUso(ficha, null))
            throw new RegraDeNegocioException($"A ficha {ficha} já está em um atendimento aberto.");
        if (req.ClienteId is int clienteId)
            ExigirClienteAtivo(clienteId);

        // O número do dia é "maior número do dia + 1". Se dois caixas abrirem no mesmo instante,
        // os dois calculam o mesmo número; o índice único do banco recusa o segundo e tentamos de novo.
        for (var tentativa = 1; ; tentativa++)
        {
            // Atendimento só com caixa aberto (regra 24). O caixa fica travado até o Commit:
            // assim ninguém fecha o caixa enquanto este atendimento está sendo criado.
            using var transacao = _vendas.IniciarTransacao();
            var caixa = _caixas.TravarAberto()
                ?? throw new RegraDeNegocioException("O caixa está fechado. Abra o caixa para iniciar atendimentos.");
            var dia = caixa.DataOperacional; // regra 25: o dia é o da abertura do caixa, mesmo depois da meia-noite
            var venda = new Venda
            {
                Numero = _vendas.ProximoNumero(dia),
                DataOperacional = dia,
                CaixaId = caixa.Id,
                Ficha = req.Ficha,
                ClienteId = req.ClienteId,
                UsuarioId = usuarioId,
                Status = StatusVenda.Aberta,
                Total = 0,
                AbertaEm = DateTime.Now,
            };
            try
            {
                _vendas.Adicionar(venda);
                transacao.Commit();
                return Detalhe(venda.Id);
            }
            catch (DbUpdateException) when (tentativa < 3)
            {
                _vendas.Descartar(venda);
            }
        }
    }

    // ---------- Lançar itens ----------

    public VendaResponse AdicionarRefeicao(int vendaId, AdicionarRefeicaoRequest req, int usuarioId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        ExigirAberta(venda);
        if (req.Proteinas < 0 || req.Proteinas > MaxProteinas)
            throw new ArgumentException($"Informe de 0 a {MaxProteinas} proteínas.");

        var refeicao = _produtos.GetById(req.ProdutoId);
        if (refeicao == null || !refeicao.Ativo || refeicao.Categoria != Categorias.Refeicao)
            throw new ArgumentException("Refeição indisponível.");

        // Regra das proteínas: extras = max(0, Y − proteínas incluídas)
        var extras = Math.Max(0, req.Proteinas - (refeicao.ProteinasIncluidas ?? 0));
        Produto? proteinaExtra = null;
        if (extras > 0)
            proteinaExtra = _produtos.BuscarProteinaExtra()
                ?? throw new RegraDeNegocioException("Não há produto 'Proteína extra' ativo. Peça ao Administrador para cadastrá-lo.");

        // A refeição e a proteína extra entram juntas (mesma transação), ou nenhuma entra
        var itemRefeicao = NovoItem(refeicao, 1, usuarioId);
        itemRefeicao.Proteinas = req.Proteinas;
        venda.Itens.Add(itemRefeicao);
        _vendas.Salvar(); // precisamos do Id da refeição para ligar a proteína extra a ela

        if (proteinaExtra != null)
        {
            var itemExtra = NovoItem(proteinaExtra, extras, usuarioId);
            itemExtra.ItemPaiId = itemRefeicao.Id;
            venda.Itens.Add(itemExtra);
        }

        RecalcularTotal(venda);
        _vendas.Salvar();
        transacao.Commit();
        return MontarDetalhe(venda);
    }

    // Cada lançamento de bebida é uma linha própria (com quantidade)
    public VendaResponse AdicionarBebida(int vendaId, AdicionarBebidaRequest req, int usuarioId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        ExigirAberta(venda);
        if (req.Quantidade < 1 || req.Quantidade > MaxQuantidadeBebida)
            throw new ArgumentException($"A quantidade deve ser de 1 a {MaxQuantidadeBebida}.");

        var bebida = _produtos.GetById(req.ProdutoId);
        if (bebida == null || !bebida.Ativo || bebida.Categoria != Categorias.Bebida)
            throw new ArgumentException("Bebida indisponível.");

        var config = _configuracoes.Obter();

        // Baixa de estoque + item na venda na mesma transação: se algo falhar, o estoque volta
        // Baixa atômica + linha no histórico de estoque, na mesma transação do atendimento
        if (!_estoque.BaixarPorVenda(bebida.Id, req.Quantidade, config.VenderSemEstoque, usuarioId, venda.Id))
            throw new RegraDeNegocioException($"Estoque insuficiente de {bebida.Nome} (disponível: {Math.Max(0, bebida.Estoque ?? 0)}).");

        venda.Itens.Add(NovoItem(bebida, req.Quantidade, usuarioId));
        RecalcularTotal(venda);
        _vendas.Salvar();
        transacao.Commit();

        // Avisa o painel só quando ESTA venda fez o estoque cruzar o mínimo (não a cada lata vendida depois)
        var depois = _produtos.GetById(bebida.Id);
        if (depois is { Estoque: int estoque, EstoqueMinimo: int minimo } && estoque <= minimo && estoque + req.Quantidade > minimo)
            _notificacao.EstoqueMinimo(depois);
        return MontarDetalhe(venda);
    }

    // ---------- Remover item ----------

    public VendaResponse RemoverItem(int vendaId, int itemId, AutorizacaoRequest req, int usuarioId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        if (venda.Status != StatusVenda.Aberta && venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível remover itens de um atendimento em andamento.");

        var item = venda.Itens.FirstOrDefault(i => i.Id == itemId) ?? throw new KeyNotFoundException("Item não encontrado neste atendimento.");
        if (item.Removido)
            throw new RegraDeNegocioException("Este item já foi removido.");
        // A proteína extra é consequência da quantidade de proteínas da refeição.
        // Remover só ela deixaria a conta errada; por isso remove-se a refeição e lança de novo.
        if (item.ItemPaiId != null)
            throw new RegraDeNegocioException("A proteína extra faz parte da refeição. Remova a refeição e lance de novo com a quantidade certa.");

        // Antes do primeiro "Receber": livre (mas registra quem removeu).
        // Depois dele (mesmo reaberto): Administrador + motivo, uma autorização por remoção.
        var aposReceber = venda.ApresentadaEm != null;
        var motivo = Texto(req.Motivo);
        int? autorizadoPor = null;
        if (aposReceber)
        {
            motivo = ExigirMotivo(req.Motivo);
            autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);
        }

        // Remover a refeição leva junto a proteína extra ligada a ela (mesma ação, mesma autorização)
        var removidos = venda.Itens.Where(i => !i.Removido && (i.Id == item.Id || i.ItemPaiId == item.Id)).ToList();
        var agora = DateTime.Now;
        foreach (var r in removidos)
        {
            r.Removido = true;
            r.RemovidoEm = agora;
            r.RemovidoPorId = usuarioId;
            r.RemocaoAutorizadaPorId = autorizadoPor;
            r.MotivoRemocao = motivo;
            r.RemovidoAposReceber = aposReceber;
            if (r.Categoria == Categorias.Bebida)
                _estoque.DevolverPorVenda(r.ProdutoId, r.Quantidade, usuarioId, venda.Id, "Item removido"); // volta para a geladeira
        }
        RecalcularTotal(venda);
        _vendas.Salvar();
        transacao.Commit();
        return MontarDetalhe(venda);
    }

    // ---------- Cliente ----------

    public VendaResponse VincularCliente(int vendaId, int? clienteId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        if (venda.Status != StatusVenda.Aberta && venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível trocar o cliente de um atendimento em andamento.");
        if (clienteId is int id)
            ExigirClienteAtivo(id);

        venda.ClienteId = clienteId;
        _vendas.Salvar();
        transacao.Commit();
        return Detalhe(venda.Id); // busca de novo para trazer o nome do cliente
    }

    // ---------- Receber / Reabrir ----------

    // "Receber" = apresentar a conta ao cliente. A partir daqui, reduzir a conta exige autorização.
    public VendaResponse Receber(int vendaId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        ExigirAberta(venda);
        if (!venda.Itens.Any(i => !i.Removido))
            throw new RegraDeNegocioException("Lance pelo menos um item antes de receber.");

        venda.Status = StatusVenda.Apresentada;
        venda.ApresentadaEm ??= DateTime.Now; // guarda só o PRIMEIRO Receber
        _vendas.Salvar();
        transacao.Commit();
        return MontarDetalhe(venda);
    }

    // Volta para Aberta para lançar mais itens. ApresentadaEm NÃO é apagado.
    public VendaResponse Reabrir(int vendaId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        if (venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível reabrir um atendimento com a conta apresentada.");

        venda.Status = StatusVenda.Aberta;
        _vendas.Salvar();
        transacao.Commit();
        return MontarDetalhe(venda);
    }

    // ---------- Pagar ----------

    public VendaResponse Pagar(int vendaId, PagarRequest req, int usuarioId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        if (venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("O pagamento só é aceito depois do Receber (conta apresentada).");
        if (!FormasPagamento.Todas.Contains(req.FormaPagamento))
            throw new ArgumentException("Forma de pagamento inválida. Use Dinheiro, Pix, Debito ou Credito.");

        // O total vem do banco, nunca do navegador
        var total = venda.Itens.Where(i => !i.Removido).Sum(i => i.Subtotal);
        venda.Total = total;

        if (req.FormaPagamento == FormasPagamento.Dinheiro)
        {
            if (req.ValorRecebido is null)
                throw new ArgumentException("Informe o valor recebido em dinheiro.");
            var recebido = Math.Round(req.ValorRecebido.Value, 2);
            if (recebido < total)
                throw new ArgumentException($"Valor recebido menor que o total ({Moeda(total)}).");
            if (recebido > 100000)
                throw new ArgumentException("Valor recebido fora do limite.");
            venda.ValorRecebido = recebido;
            venda.Troco = recebido - total; // troco calculado aqui
        }
        else
        {
            venda.ValorRecebido = null;
            venda.Troco = null;
        }

        venda.FormaPagamento = req.FormaPagamento;
        venda.Status = StatusVenda.Paga;
        venda.PagaEm = DateTime.Now;
        venda.PagaPorId = usuarioId;
        _vendas.Salvar();
        transacao.Commit();

        var resposta = MontarDetalhe(venda);
        _notificacao.VendaPaga(resposta); // depois do Commit: o painel recarrega com a venda já gravada
        if (!string.IsNullOrWhiteSpace(venda.Cliente?.Email))
            _emails.Comprovante(resposta, venda.Cliente.Email); // só entra na fila; o envio é em segundo plano
        return resposta;
    }

    // ---------- Cancelar ----------

    public VendaResponse Cancelar(int vendaId, AutorizacaoRequest req, int usuarioId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        if (venda.Status != StatusVenda.Aberta && venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível cancelar um atendimento em andamento. Venda paga usa estorno.");

        var ativos = venda.Itens.Where(i => !i.Removido).ToList();
        int? autorizadoPor = null;
        var motivo = Texto(req.Motivo);
        // Sem itens: cancelamento livre (atendimento aberto por engano).
        // Com itens: sempre Administrador + motivo.
        if (ativos.Count > 0)
        {
            motivo = ExigirMotivo(req.Motivo);
            autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);
        }
        foreach (var bebida in ativos.Where(i => i.Categoria == Categorias.Bebida))
            _estoque.DevolverPorVenda(bebida.ProdutoId, bebida.Quantidade, usuarioId, venda.Id, "Atendimento cancelado");

        // Os itens não são marcados como removidos: o total fica guardado como "valor cancelado" (perdas do dia)
        venda.Status = StatusVenda.Cancelada;
        venda.CanceladaEm = DateTime.Now;
        venda.CanceladaPorId = usuarioId;
        venda.CancelamentoAutorizadoPorId = autorizadoPor;
        venda.MotivoCancelamento = motivo;
        _vendas.Salvar();
        transacao.Commit();

        var resposta = MontarDetalhe(venda);
        _notificacao.VendaCancelada(resposta);
        _emails.AlertaCancelamento(resposta);
        return resposta;
    }

    // ---------- Estornar ----------

    // Sempre a venda inteira e uma vez só. Fica num registro separado (tabela estornos).
    public VendaResponse Estornar(int vendaId, EstornarRequest req, int usuarioId)
    {
        using var transacao = _vendas.IniciarTransacao();
        var venda = TravarEBuscar(vendaId);
        if (venda.Status != StatusVenda.Paga)
            throw new RegraDeNegocioException("Só é possível estornar uma venda paga.");
        if (_vendas.ExisteEstorno(venda.Id))
            throw new RegraDeNegocioException("Esta venda já foi estornada.");

        var motivo = ExigirMotivo(req.Motivo);
        var autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);
        // O dinheiro do estorno sai da gaveta do caixa aberto (entra no esperado do fechamento, regra 29)
        var caixa = _caixas.TravarAberto()
            ?? throw new RegraDeNegocioException("O caixa está fechado. Abra o caixa para fazer o estorno.");
        if (req.DevolverEstoque)
            foreach (var bebida in venda.Itens.Where(i => !i.Removido && i.Categoria == Categorias.Bebida))
                _estoque.DevolverPorVenda(bebida.ProdutoId, bebida.Quantidade, usuarioId, venda.Id, "Estorno da venda");

        _vendas.AdicionarEstorno(new Estorno
        {
            VendaId = venda.Id,
            Valor = venda.Total,
            Motivo = motivo,
            DevolveuEstoque = req.DevolverEstoque,
            SolicitadoPorId = usuarioId,
            AutorizadoPorId = autorizadoPor,
            CaixaId = caixa.Id,
            CriadoEm = DateTime.Now,
        });
        venda.Status = StatusVenda.Estornada;
        // Se outro pedido de estorno chegar junto, o índice único (ux_estornos_venda) recusa o segundo
        _vendas.Salvar();
        transacao.Commit();

        var resposta = MontarDetalhe(venda);
        _notificacao.VendaEstornada(resposta);
        _emails.AlertaEstorno(resposta);
        return resposta;
    }

    // ---------- Apoio ----------

    // Dia operacional = data do caixa aberto (regra 25); sem caixa aberto, a data de hoje
    private DateOnly DiaOperacional() => _caixas.Aberto()?.DataOperacional ?? DateOnly.FromDateTime(DateTime.Now);

    private static string Moeda(decimal valor) => valor.ToString("C", new System.Globalization.CultureInfo("pt-BR"));

    // Toda alteração segue o mesmo roteiro:
    //   1. abre a transação;  2. trava o atendimento (SELECT ... FOR UPDATE);
    //   3. confere as regras;  4. altera e salva;  5. Commit.
    // Se qualquer passo lançar erro, o "using" descarta a transação sem Commit (rollback):
    // nada fica pela metade (ex.: estoque baixado sem o item na venda).
    private Venda TravarEBuscar(int id)
        => _vendas.TravarEBuscar(id) ?? throw new KeyNotFoundException("Atendimento não encontrado.");

    private static void ExigirAberta(Venda venda)
    {
        if (venda.Status == StatusVenda.Apresentada)
            throw new RegraDeNegocioException("A conta já foi apresentada. Use Reabrir para lançar mais itens.");
        if (venda.Status != StatusVenda.Aberta)
            throw new RegraDeNegocioException("Este atendimento não aceita mais itens.");
    }

    private void ExigirClienteAtivo(int clienteId)
    {
        var cliente = _clientes.GetById(clienteId);
        if (cliente == null || !cliente.Ativo)
            throw new ArgumentException("Cliente não encontrado ou desativado.");
    }

    private static string? Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static string ExigirMotivo(string? motivo)
    {
        var texto = Texto(motivo) ?? throw new ArgumentException("Informe o motivo.");
        if (texto.Length > 200) throw new ArgumentException("O motivo pode ter no máximo 200 caracteres.");
        return texto;
    }

    // O item copia nome e preço do produto: mudar o preço amanhã não altera esta venda
    private static ItemVenda NovoItem(Produto produto, int quantidade, int usuarioId) => new()
    {
        ProdutoId = produto.Id,
        Categoria = produto.Categoria,
        NomeProduto = produto.Nome,
        PrecoUnitario = produto.Preco,
        Quantidade = quantidade,
        Subtotal = Math.Round(produto.Preco * quantidade, 2),
        LancadoEm = DateTime.Now,
        LancadoPorId = usuarioId,
    };

    private static void RecalcularTotal(Venda venda)
        => venda.Total = venda.Itens.Where(i => !i.Removido).Sum(i => i.Subtotal);

    private VendaResponse MontarDetalhe(Venda venda)
    {
        var estorno = venda.Status == StatusVenda.Estornada ? _vendas.BuscarEstorno(venda.Id) : null;
        var ids = IdsDeUsuarios(venda).ToList();
        if (estorno != null) ids.AddRange(new[] { estorno.SolicitadoPorId, estorno.AutorizadoPorId });
        return Montar(venda, _usuarios.NomesPorIds(ids), comItens: true, estorno);
    }

    private static IEnumerable<int> IdsDeUsuarios(Venda v)
    {
        yield return v.UsuarioId;
        if (v.CanceladaPorId is int c) yield return c;
        if (v.CancelamentoAutorizadoPorId is int a) yield return a;
        foreach (var i in v.Itens)
        {
            yield return i.LancadoPorId;
            if (i.RemovidoPorId is int r) yield return r;
            if (i.RemocaoAutorizadaPorId is int ra) yield return ra;
        }
    }

    private static VendaResponse Montar(Venda v, Dictionary<int, string> nomes, bool comItens, Estorno? estorno)
    {
        string? Nome(int? id) => id is int x && nomes.TryGetValue(x, out var n) ? n : null;

        return new VendaResponse
        {
            Id = v.Id,
            Numero = v.Numero,
            DataOperacional = v.DataOperacional,
            Ficha = v.Ficha,
            ClienteId = v.ClienteId,
            ClienteNome = v.Cliente?.Nome,
            Status = v.Status,
            Total = v.Total,
            FormaPagamento = v.FormaPagamento,
            ValorRecebido = v.ValorRecebido,
            Troco = v.Troco,
            AbertaEm = v.AbertaEm,
            ApresentadaEm = v.ApresentadaEm,
            PagaEm = v.PagaEm,
            Operador = Nome(v.UsuarioId),
            CanceladaEm = v.CanceladaEm,
            MotivoCancelamento = v.MotivoCancelamento,
            CanceladaPor = Nome(v.CanceladaPorId),
            CancelamentoAutorizadoPor = Nome(v.CancelamentoAutorizadoPorId),
            QuantidadeItens = v.Itens.Where(i => !i.Removido).Sum(i => i.Quantidade),
            Itens = !comItens ? new() : v.Itens.OrderBy(i => i.LancadoEm).ThenBy(i => i.Id).Select(i => new ItemVendaResponse
            {
                Id = i.Id,
                ProdutoId = i.ProdutoId,
                ItemPaiId = i.ItemPaiId,
                Categoria = i.Categoria,
                Nome = i.NomeProduto,
                PrecoUnitario = i.PrecoUnitario,
                Quantidade = i.Quantidade,
                Proteinas = i.Proteinas,
                Subtotal = i.Subtotal,
                LancadoEm = i.LancadoEm,
                LancadoPor = Nome(i.LancadoPorId),
                Removido = i.Removido,
                RemovidoEm = i.RemovidoEm,
                RemovidoPor = Nome(i.RemovidoPorId),
                AutorizadoPor = Nome(i.RemocaoAutorizadaPorId),
                MotivoRemocao = i.MotivoRemocao,
                RemovidoAposReceber = i.RemovidoAposReceber,
            }).ToList(),
            Estorno = estorno == null ? null : new EstornoResponse
            {
                Valor = estorno.Valor,
                Motivo = estorno.Motivo,
                DevolveuEstoque = estorno.DevolveuEstoque,
                SolicitadoPor = Nome(estorno.SolicitadoPorId),
                AutorizadoPor = Nome(estorno.AutorizadoPorId),
                CriadoEm = estorno.CriadoEm,
            },
        };
    }
}
