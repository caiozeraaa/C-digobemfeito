// vendaservice: todas as regras do atendimento ficam aqui.
// regra de ouro: todo valor em dinheiro e calculado no servidor, a partir do preco do banco.
// o navegador so manda o que foi lancado (quantas proteinas, qual bebida, quanto o cliente entregou).

// dbupdateexception: erro do banco ao salvar (usado na tentativa de numero repetido)
using Microsoft.EntityFrameworkCore;
// as classes do projeto: modelos (venda, produto...) e repositorios (acesso ao banco)
using Minhaapi.models;
using Minhaapi.Repositories;

// a "pasta" logica desta classe
namespace Minhaapi.Services;

// a interface: a lista do que o service sabe fazer. o controller depende dela, nao da classe.
public interface IVendaService
{
    // lista de vendas com filtros (data, status, forma, busca)
    List<VendaResponse> Listar(FiltroVendas filtro);
    // uma venda com todos os itens
    VendaResponse Detalhe(int id);
    // abre um atendimento
    VendaResponse Abrir(AbrirVendaRequest req, int usuarioId);
    // lanca uma refeicao (e a proteina extra, se tiver)
    VendaResponse AdicionarRefeicao(int vendaId, AdicionarRefeicaoRequest req, int usuarioId);
    // lanca uma bebida (e baixa o estoque)
    VendaResponse AdicionarBebida(int vendaId, AdicionarBebidaRequest req, int usuarioId);
    // remove um item (marca como removido, nao apaga)
    VendaResponse RemoverItem(int vendaId, int itemId, AutorizacaoRequest req, int usuarioId);
    // liga ou troca o cliente do atendimento
    VendaResponse VincularCliente(int vendaId, int? clienteId);
    // apresenta a conta
    VendaResponse Receber(int vendaId);
    // volta a conta para aberta
    VendaResponse Reabrir(int vendaId);
    // registra o pagamento
    VendaResponse Pagar(int vendaId, PagarRequest req, int usuarioId);
    // cancela um atendimento nao pago
    VendaResponse Cancelar(int vendaId, AutorizacaoRequest req, int usuarioId);
    // estorna uma venda paga
    VendaResponse Estornar(int vendaId, EstornarRequest req, int usuarioId);
}

// a classe que faz o trabalho de verdade (implementa a interface acima)
public class VendaService : IVendaService
{
    // limite de proteinas por refeicao: evita digitar 300 por engano
    private const int MaxProteinas = 20;
    // limite de bebidas por lancamento
    private const int MaxQuantidadeBebida = 50;

    // os repositorios e servicos que esta classe usa (recebidos no construtor)
    // vendas no banco
    private readonly IVendaRepository _vendas;
    // produtos (preco, categoria)
    private readonly IProdutoRepository _produtos;
    // clientes
    private readonly IClienteRepository _clientes;
    // usuarios (para mostrar os nomes)
    private readonly IUsuarioRepository _usuarios;
    // configuracoes (ficha obrigatoria, vender sem estoque)
    private readonly IConfiguracaoRepository _configuracoes;
    // confere o e-mail e a senha do administrador
    private readonly IAutorizacaoService _autorizacao;
    // avisos em tempo real para o painel (signalr)
    private readonly INotificacaoService _notificacao;
    // e-mails (comprovante e alertas)
    private readonly IEmailVendaService _emails;
    // caixa aberto
    private readonly ICaixaRepository _caixas;
    // baixa e devolucao de estoque
    private readonly IEstoqueService _estoque;

    // construtor: a injecao de dependencia entrega tudo pronto
    public VendaService(IVendaRepository vendas, IProdutoRepository produtos, IClienteRepository clientes,
        IUsuarioRepository usuarios, IConfiguracaoRepository configuracoes, IAutorizacaoService autorizacao,
        INotificacaoService notificacao, IEmailVendaService emails, ICaixaRepository caixas, IEstoqueService estoque)
    {
        // guarda cada dependencia num campo da classe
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

    // ---------- consultas ----------

    // lista as vendas usando os filtros da tela
    public List<VendaResponse> Listar(FiltroVendas filtro)
    {
        // "apenas abertas" mostra os atendimentos em andamento de qualquer dia; nos outros casos usa datas
        if (!filtro.ApenasAbertas)
        {
            // sem periodo informado: o dia de hoje (o dia do caixa aberto)
            var hoje = DiaOperacional();
            // ??= so preenche se estiver vazio. sem "de": usa o "ate" ou hoje
            filtro.De ??= filtro.Ate ?? hoje;
            // sem "ate": usa o mesmo dia do "de"
            filtro.Ate ??= filtro.De;
        }
        // busca as vendas no banco
        var vendas = _vendas.Listar(filtro);
        // busca os nomes dos usuarios de todas as vendas numa consulta so
        var nomes = _usuarios.NomesPorIds(vendas.SelectMany(IdsDeUsuarios));
        // na lista vao so os dados do atendimento; os itens vem no detalhe (get /api/vendas/{id})
        return vendas.Select(v => Montar(v, nomes, comItens: false, estorno: null)).ToList();
    }

    // uma venda com os itens
    public VendaResponse Detalhe(int id)
    {
        // busca a venda; se nao achar (??), lanca erro que vira 404 no controller
        var venda = _vendas.BuscarComItens(id) ?? throw new KeyNotFoundException("Atendimento não encontrado.");
        // transforma a venda do banco no formato de resposta da api
        return MontarDetalhe(venda);
    }

    // ---------- abrir ----------

    // abre um atendimento novo
    public VendaResponse Abrir(AbrirVendaRequest req, int usuarioId)
    {
        // le as configuracoes do sistema
        var config = _configuracoes.Obter();
        // se a ficha e obrigatoria e nao veio: erro 400
        if (req.Ficha is null && config.FichaObrigatoria)
            throw new ArgumentException("Informe o número da ficha.");
        // a ficha precisa estar entre 1 e 9999
        if (req.Ficha is <= 0 or > 9999)
            throw new ArgumentException("A ficha deve ser um número de 1 a 9999.");
        // a mesma ficha nao pode estar em dois atendimentos abertos: erro 409
        if (req.Ficha is int ficha && _vendas.FichaEmUso(ficha, null))
            throw new RegraDeNegocioException($"A ficha {ficha} já está em um atendimento aberto.");
        // se veio cliente, ele precisa existir e estar ativo
        if (req.ClienteId is int clienteId)
            ExigirClienteAtivo(clienteId);

        // o numero do dia e "maior numero do dia + 1". se dois caixas abrirem no mesmo instante,
        // os dois calculam o mesmo numero; o indice unico do banco recusa o segundo e tentamos de novo.
        for (var tentativa = 1; ; tentativa++)
        {
            // abre a transacao. so pode abrir atendimento com caixa aberto (regra 24).
            // o caixa fica travado ate o commit: ninguem fecha o caixa enquanto este atendimento e criado.
            using var transacao = _vendas.IniciarTransacao();
            // trava e busca o caixa aberto; se nao tiver, erro 409
            var caixa = _caixas.TravarAberto()
                ?? throw new RegraDeNegocioException("O caixa está fechado. Abra o caixa para iniciar atendimentos.");
            // regra 25: o dia da venda e o dia da abertura do caixa, mesmo depois da meia-noite
            var dia = caixa.DataOperacional;
            // cria o objeto da venda nova
            var venda = new Venda
            {
                // proximo numero do dia (#001, #002...)
                Numero = _vendas.ProximoNumero(dia),
                // o dia operacional
                DataOperacional = dia,
                // em qual caixa a venda entra
                CaixaId = caixa.Id,
                // a ficha (pode ser vazia)
                Ficha = req.Ficha,
                // o cliente (pode ser vazio = balcao)
                ClienteId = req.ClienteId,
                // quem abriu (vem do token)
                UsuarioId = usuarioId,
                // comeca aberta
                Status = StatusVenda.Aberta,
                // comeca sem valor
                Total = 0,
                // hora da abertura
                AbertaEm = DateTime.Now,
            };
            try
            {
                // grava no banco
                _vendas.Adicionar(venda);
                // confirma a transacao
                transacao.Commit();
                // devolve a venda criada
                return Detalhe(venda.Id);
            }
            // se o numero ja foi usado por outro caixa (erro do indice unico), tenta de novo, ate 3 vezes
            catch (DbUpdateException) when (tentativa < 3)
            {
                // descarta a venda que falhou para tentar de novo com outro numero
                _vendas.Descartar(venda);
            }
        }
    }

    // ---------- lancar itens ----------

    // lanca uma refeicao. o caixa informa quantas proteinas o cliente pegou.
    public VendaResponse AdicionarRefeicao(int vendaId, AdicionarRefeicaoRequest req, int usuarioId)
    {
        // abre a transacao: ou tudo entra, ou nada entra
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda (select ... for update): dois cliques ao mesmo tempo esperam na fila
        var venda = TravarEBuscar(vendaId);
        // so lanca item em atendimento aberto
        ExigirAberta(venda);
        // a quantidade de proteinas precisa estar entre 0 e 20
        if (req.Proteinas < 0 || req.Proteinas > MaxProteinas)
            throw new ArgumentException($"Informe de 0 a {MaxProteinas} proteínas.");

        // busca o produto da refeicao no banco (com o preco do banco)
        var refeicao = _produtos.GetById(req.ProdutoId);
        // precisa existir, estar ativo e ser da categoria refeicao
        if (refeicao == null || !refeicao.Ativo || refeicao.Categoria != Categorias.Refeicao)
            throw new ArgumentException("Refeição indisponível.");

        // a regra das proteinas: extras = proteinas que o cliente pegou menos as que ja vem incluidas.
        // math.max(0, ...) impede numero negativo (pegou menos que o incluido = 0 extras)
        var extras = Math.Max(0, req.Proteinas - (refeicao.ProteinasIncluidas ?? 0));
        // o produto "proteina extra" (so e buscado se precisar)
        Produto? proteinaExtra = null;
        // se tem extra, busca o produto "proteina extra"; se nao existir, erro 409
        if (extras > 0)
            proteinaExtra = _produtos.BuscarProteinaExtra()
                ?? throw new RegraDeNegocioException("Não há produto 'Proteína extra' ativo. Peça ao Administrador para cadastrá-lo.");

        // a refeicao e a proteina extra entram juntas (mesma transacao), ou nenhuma entra
        // cria o item da refeicao (quantidade 1)
        var itemRefeicao = NovoItem(refeicao, 1, usuarioId);
        // guarda quantas proteinas o cliente pegou
        itemRefeicao.Proteinas = req.Proteinas;
        // coloca o item na venda
        venda.Itens.Add(itemRefeicao);
        // salva agora porque precisamos do id da refeicao para ligar a proteina extra a ela
        _vendas.Salvar();

        // se tem proteina extra, cria o item dela
        if (proteinaExtra != null)
        {
            // item da proteina extra, com a quantidade de extras
            var itemExtra = NovoItem(proteinaExtra, extras, usuarioId);
            // liga a proteina extra a refeicao (o "item pai")
            itemExtra.ItemPaiId = itemRefeicao.Id;
            // coloca na venda
            venda.Itens.Add(itemExtra);
        }

        // soma de novo o total da venda
        RecalcularTotal(venda);
        // salva no banco
        _vendas.Salvar();
        // confirma a transacao
        transacao.Commit();
        // devolve a venda atualizada
        return MontarDetalhe(venda);
    }

    // lanca uma bebida. cada lancamento e uma linha propria, com quantidade.
    public VendaResponse AdicionarBebida(int vendaId, AdicionarBebidaRequest req, int usuarioId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda
        var venda = TravarEBuscar(vendaId);
        // so lanca em atendimento aberto
        ExigirAberta(venda);
        // a quantidade precisa estar entre 1 e 50
        if (req.Quantidade < 1 || req.Quantidade > MaxQuantidadeBebida)
            throw new ArgumentException($"A quantidade deve ser de 1 a {MaxQuantidadeBebida}.");

        // busca a bebida no banco
        var bebida = _produtos.GetById(req.ProdutoId);
        // precisa existir, estar ativa e ser da categoria bebida
        if (bebida == null || !bebida.Ativo || bebida.Categoria != Categorias.Bebida)
            throw new ArgumentException("Bebida indisponível.");

        // le as configuracoes (para saber se pode vender sem estoque)
        var config = _configuracoes.Obter();

        // baixa o estoque e grava a linha no historico de estoque, na mesma transacao da venda.
        // se algo falhar depois, o estoque volta junto. se nao tiver estoque, erro 409.
        if (!_estoque.BaixarPorVenda(bebida.Id, req.Quantidade, config.VenderSemEstoque, usuarioId, venda.Id))
            throw new RegraDeNegocioException($"Estoque insuficiente de {bebida.Nome} (disponível: {Math.Max(0, bebida.Estoque ?? 0)}).");

        // coloca o item da bebida na venda
        venda.Itens.Add(NovoItem(bebida, req.Quantidade, usuarioId));
        // soma de novo o total
        RecalcularTotal(venda);
        // salva
        _vendas.Salvar();
        // confirma
        transacao.Commit();

        // avisa o painel so quando esta venda fez o estoque cruzar o minimo (nao a cada lata vendida depois)
        // busca a bebida de novo, ja com o estoque baixado
        var depois = _produtos.GetById(bebida.Id);
        // estoque agora esta no minimo ou abaixo, e antes desta venda estava acima: avisa
        if (depois is { Estoque: int estoque, EstoqueMinimo: int minimo } && estoque <= minimo && estoque + req.Quantidade > minimo)
            _notificacao.EstoqueMinimo(depois);
        // devolve a venda atualizada
        return MontarDetalhe(venda);
    }

    // ---------- remover item ----------

    // remove um item. ele nao e apagado: fica marcado como removido, com quem, quando e por que.
    public VendaResponse RemoverItem(int vendaId, int itemId, AutorizacaoRequest req, int usuarioId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda
        var venda = TravarEBuscar(vendaId);
        // so remove de atendimento em andamento (aberto ou com a conta apresentada)
        if (venda.Status != StatusVenda.Aberta && venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível remover itens de um atendimento em andamento.");

        // acha o item dentro da venda; se nao achar, erro 404
        var item = venda.Itens.FirstOrDefault(i => i.Id == itemId) ?? throw new KeyNotFoundException("Item não encontrado neste atendimento.");
        // nao remove duas vezes
        if (item.Removido)
            throw new RegraDeNegocioException("Este item já foi removido.");
        // a proteina extra e consequencia da quantidade de proteinas da refeicao.
        // remover so ela deixaria a conta errada; por isso remove-se a refeicao e lanca de novo.
        if (item.ItemPaiId != null)
            throw new RegraDeNegocioException("A proteína extra faz parte da refeição. Remova a refeição e lance de novo com a quantidade certa.");

        // antes do primeiro "receber": remover e livre (mas registra quem removeu).
        // depois dele (mesmo reaberto): precisa do administrador e do motivo.
        // apresentadaem preenchido = a conta ja foi apresentada alguma vez
        var aposReceber = venda.ApresentadaEm != null;
        // o motivo (opcional antes do receber)
        var motivo = Texto(req.Motivo);
        // quem autorizou (vazio se nao precisou)
        int? autorizadoPor = null;
        // depois do receber: motivo obrigatorio e senha do administrador
        if (aposReceber)
        {
            // sem motivo: erro 400
            motivo = ExigirMotivo(req.Motivo);
            // confere o e-mail e a senha do administrador; errado: erro 403
            autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);
        }

        // remover a refeicao leva junto a proteina extra ligada a ela (mesma acao, mesma autorizacao)
        var removidos = venda.Itens.Where(i => !i.Removido && (i.Id == item.Id || i.ItemPaiId == item.Id)).ToList();
        // a mesma hora para todos os itens removidos
        var agora = DateTime.Now;
        // marca cada item como removido
        foreach (var r in removidos)
        {
            // marcado como removido (continua no banco)
            r.Removido = true;
            // quando
            r.RemovidoEm = agora;
            // quem removeu
            r.RemovidoPorId = usuarioId;
            // quem autorizou
            r.RemocaoAutorizadaPorId = autorizadoPor;
            // por que
            r.MotivoRemocao = motivo;
            // se foi depois de apresentar a conta (aparece nas perdas do painel)
            r.RemovidoAposReceber = aposReceber;
            // se era bebida, devolve para o estoque (volta para a geladeira)
            if (r.Categoria == Categorias.Bebida)
                _estoque.DevolverPorVenda(r.ProdutoId, r.Quantidade, usuarioId, venda.Id, "Item removido");
        }
        // soma de novo o total (sem os removidos)
        RecalcularTotal(venda);
        // salva
        _vendas.Salvar();
        // confirma
        transacao.Commit();
        // devolve a venda atualizada
        return MontarDetalhe(venda);
    }

    // ---------- cliente ----------

    // liga, troca ou tira (clienteid vazio = balcao) o cliente do atendimento
    public VendaResponse VincularCliente(int vendaId, int? clienteId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda
        var venda = TravarEBuscar(vendaId);
        // so troca o cliente de atendimento em andamento
        if (venda.Status != StatusVenda.Aberta && venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível trocar o cliente de um atendimento em andamento.");
        // se veio um cliente, ele precisa existir e estar ativo
        if (clienteId is int id)
            ExigirClienteAtivo(id);

        // grava o cliente na venda
        venda.ClienteId = clienteId;
        // salva
        _vendas.Salvar();
        // confirma
        transacao.Commit();
        // busca de novo para trazer o nome do cliente
        return Detalhe(venda.Id);
    }

    // ---------- receber / reabrir ----------

    // "receber" = apresentar a conta ao cliente. a partir daqui, reduzir a conta exige autorizacao.
    public VendaResponse Receber(int vendaId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda
        var venda = TravarEBuscar(vendaId);
        // so recebe atendimento aberto
        ExigirAberta(venda);
        // precisa ter pelo menos um item nao removido
        if (!venda.Itens.Any(i => !i.Removido))
            throw new RegraDeNegocioException("Lance pelo menos um item antes de receber.");

        // muda o status para apresentada
        venda.Status = StatusVenda.Apresentada;
        // guarda so a hora do primeiro receber (??= nao sobrescreve se ja tiver valor)
        venda.ApresentadaEm ??= DateTime.Now;
        // salva
        _vendas.Salvar();
        // confirma
        transacao.Commit();
        // devolve a venda atualizada
        return MontarDetalhe(venda);
    }

    // volta para aberta para lancar mais itens. apresentadaem nao e apagado.
    public VendaResponse Reabrir(int vendaId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda
        var venda = TravarEBuscar(vendaId);
        // so reabre se a conta estava apresentada
        if (venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível reabrir um atendimento com a conta apresentada.");

        // volta o status para aberta
        venda.Status = StatusVenda.Aberta;
        // salva
        _vendas.Salvar();
        // confirma
        transacao.Commit();
        // devolve a venda atualizada
        return MontarDetalhe(venda);
    }

    // ---------- pagar ----------

    // registra o pagamento. o front manda so a forma e, no dinheiro, quanto o cliente entregou.
    public VendaResponse Pagar(int vendaId, PagarRequest req, int usuarioId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda: dois cliques em "pagar" ao mesmo tempo nao pagam duas vezes
        var venda = TravarEBuscar(vendaId);
        // so paga depois do receber (conta apresentada)
        if (venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("O pagamento só é aceito depois do Receber (conta apresentada).");
        // a forma precisa ser uma das quatro: dinheiro, pix, debito ou credito
        if (!FormasPagamento.Todas.Contains(req.FormaPagamento))
            throw new ArgumentException("Forma de pagamento inválida. Use Dinheiro, Pix, Debito ou Credito.");

        // o total vem do banco, nunca do navegador: soma dos itens nao removidos
        var total = venda.Itens.Where(i => !i.Removido).Sum(i => i.Subtotal);
        // grava o total na venda
        venda.Total = total;

        // no dinheiro tem valor recebido e troco
        if (req.FormaPagamento == FormasPagamento.Dinheiro)
        {
            // sem o valor recebido: erro 400
            if (req.ValorRecebido is null)
                throw new ArgumentException("Informe o valor recebido em dinheiro.");
            // arredonda para 2 casas (centavos)
            var recebido = Math.Round(req.ValorRecebido.Value, 2);
            // recebeu menos que o total: erro 400
            if (recebido < total)
                throw new ArgumentException($"Valor recebido menor que o total ({Moeda(total)}).");
            // valor absurdo (erro de digitacao): erro 400
            if (recebido > 100000)
                throw new ArgumentException("Valor recebido fora do limite.");
            // guarda o valor recebido
            venda.ValorRecebido = recebido;
            // o troco e calculado aqui: recebido menos total (ex.: 50 - 37 = 13)
            venda.Troco = recebido - total;
        }
        // pix e cartao nao tem valor recebido nem troco
        else
        {
            venda.ValorRecebido = null;
            venda.Troco = null;
        }

        // grava a forma de pagamento
        venda.FormaPagamento = req.FormaPagamento;
        // muda o status para paga
        venda.Status = StatusVenda.Paga;
        // hora do pagamento
        venda.PagaEm = DateTime.Now;
        // quem recebeu o pagamento
        venda.PagaPorId = usuarioId;
        // salva
        _vendas.Salvar();
        // confirma
        transacao.Commit();

        // monta a resposta com a venda ja paga
        var resposta = MontarDetalhe(venda);
        // so depois do commit: avisa o painel (signalr), que recarrega com a venda ja gravada
        _notificacao.VendaPaga(resposta);
        // se o cliente tem e-mail, manda o comprovante
        if (!string.IsNullOrWhiteSpace(venda.Cliente?.Email))
            // so entra na fila; o envio acontece em segundo plano (a venda nao espera o gmail)
            _emails.Comprovante(resposta, venda.Cliente.Email);
        // devolve a venda paga
        return resposta;
    }

    // ---------- cancelar ----------

    // cancela um atendimento que ainda nao foi pago
    public VendaResponse Cancelar(int vendaId, AutorizacaoRequest req, int usuarioId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda
        var venda = TravarEBuscar(vendaId);
        // so cancela atendimento em andamento; venda paga usa estorno
        if (venda.Status != StatusVenda.Aberta && venda.Status != StatusVenda.Apresentada)
            throw new RegraDeNegocioException("Só é possível cancelar um atendimento em andamento. Venda paga usa estorno.");

        // os itens que ainda valem (nao removidos)
        var ativos = venda.Itens.Where(i => !i.Removido).ToList();
        // quem autorizou (vazio se nao precisou)
        int? autorizadoPor = null;
        // o motivo (opcional se nao tiver itens)
        var motivo = Texto(req.Motivo);
        // sem itens: cancelamento livre (atendimento aberto por engano).
        // com itens: sempre administrador e motivo.
        if (ativos.Count > 0)
        {
            // sem motivo: erro 400
            motivo = ExigirMotivo(req.Motivo);
            // confere a senha do administrador; errada: erro 403
            autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);
        }
        // as bebidas voltam para o estoque
        foreach (var bebida in ativos.Where(i => i.Categoria == Categorias.Bebida))
            _estoque.DevolverPorVenda(bebida.ProdutoId, bebida.Quantidade, usuarioId, venda.Id, "Atendimento cancelado");

        // os itens nao sao marcados como removidos: o total fica guardado como "valor cancelado" (perdas do dia)
        // muda o status para cancelada
        venda.Status = StatusVenda.Cancelada;
        // quando
        venda.CanceladaEm = DateTime.Now;
        // quem cancelou
        venda.CanceladaPorId = usuarioId;
        // quem autorizou
        venda.CancelamentoAutorizadoPorId = autorizadoPor;
        // por que
        venda.MotivoCancelamento = motivo;
        // salva
        _vendas.Salvar();
        // confirma
        transacao.Commit();

        // monta a resposta
        var resposta = MontarDetalhe(venda);
        // avisa o painel em tempo real
        _notificacao.VendaCancelada(resposta);
        // manda o alerta por e-mail para o dono (pela fila)
        _emails.AlertaCancelamento(resposta);
        // devolve a venda cancelada
        return resposta;
    }

    // ---------- estornar ----------

    // estorno: devolve o dinheiro de uma venda paga. sempre a venda inteira e uma vez so.
    // fica num registro separado (tabela estornos), a venda original nao e apagada.
    public VendaResponse Estornar(int vendaId, EstornarRequest req, int usuarioId)
    {
        // abre a transacao
        using var transacao = _vendas.IniciarTransacao();
        // trava a venda
        var venda = TravarEBuscar(vendaId);
        // so estorna venda paga
        if (venda.Status != StatusVenda.Paga)
            throw new RegraDeNegocioException("Só é possível estornar uma venda paga.");
        // nao estorna duas vezes
        if (_vendas.ExisteEstorno(venda.Id))
            throw new RegraDeNegocioException("Esta venda já foi estornada.");

        // motivo obrigatorio
        var motivo = ExigirMotivo(req.Motivo);
        // senha do administrador obrigatoria
        var autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);
        // o dinheiro do estorno sai da gaveta do caixa aberto (entra na conta do fechamento, regra 29)
        var caixa = _caixas.TravarAberto()
            ?? throw new RegraDeNegocioException("O caixa está fechado. Abra o caixa para fazer o estorno.");
        // se pediram, as bebidas voltam para o estoque
        if (req.DevolverEstoque)
            foreach (var bebida in venda.Itens.Where(i => !i.Removido && i.Categoria == Categorias.Bebida))
                _estoque.DevolverPorVenda(bebida.ProdutoId, bebida.Quantidade, usuarioId, venda.Id, "Estorno da venda");

        // cria o registro do estorno
        _vendas.AdicionarEstorno(new Estorno
        {
            // de qual venda
            VendaId = venda.Id,
            // o valor devolvido (o total da venda)
            Valor = venda.Total,
            // por que
            Motivo = motivo,
            // se devolveu as bebidas para o estoque
            DevolveuEstoque = req.DevolverEstoque,
            // quem pediu
            SolicitadoPorId = usuarioId,
            // quem autorizou
            AutorizadoPorId = autorizadoPor,
            // de qual caixa saiu o dinheiro
            CaixaId = caixa.Id,
            // quando
            CriadoEm = DateTime.Now,
        });
        // muda o status da venda para estornada
        venda.Status = StatusVenda.Estornada;
        // se outro pedido de estorno chegar junto, o indice unico (ux_estornos_venda) recusa o segundo
        _vendas.Salvar();
        // confirma
        transacao.Commit();

        // monta a resposta
        var resposta = MontarDetalhe(venda);
        // avisa o painel
        _notificacao.VendaEstornada(resposta);
        // alerta por e-mail para o dono
        _emails.AlertaEstorno(resposta);
        // devolve a venda estornada
        return resposta;
    }

    // ---------- apoio (metodos privados usados acima) ----------

    // dia operacional = data do caixa aberto (regra 25); sem caixa aberto, a data de hoje
    private DateOnly DiaOperacional() => _caixas.Aberto()?.DataOperacional ?? DateOnly.FromDateTime(DateTime.Now);

    // formata um valor em reais (ex.: "r$ 37,00") para as mensagens de erro
    private static string Moeda(decimal valor) => valor.ToString("C", new System.Globalization.CultureInfo("pt-BR"));

    // toda alteracao segue o mesmo roteiro:
    //   1. abre a transacao;  2. trava o atendimento (select ... for update);
    //   3. confere as regras;  4. altera e salva;  5. commit.
    // se qualquer passo lancar erro, o "using" descarta a transacao sem commit (rollback):
    // nada fica pela metade (ex.: estoque baixado sem o item na venda).
    // trava e busca a venda; se nao existir, erro 404
    private Venda TravarEBuscar(int id)
        => _vendas.TravarEBuscar(id) ?? throw new KeyNotFoundException("Atendimento não encontrado.");

    // confere se o atendimento aceita itens novos
    private static void ExigirAberta(Venda venda)
    {
        // conta apresentada: precisa reabrir antes
        if (venda.Status == StatusVenda.Apresentada)
            throw new RegraDeNegocioException("A conta já foi apresentada. Use Reabrir para lançar mais itens.");
        // paga, cancelada ou estornada: nao aceita mais nada
        if (venda.Status != StatusVenda.Aberta)
            throw new RegraDeNegocioException("Este atendimento não aceita mais itens.");
    }

    // confere se o cliente existe e esta ativo
    private void ExigirClienteAtivo(int clienteId)
    {
        // busca o cliente
        var cliente = _clientes.GetById(clienteId);
        // nao existe ou esta desativado: erro 400
        if (cliente == null || !cliente.Ativo)
            throw new ArgumentException("Cliente não encontrado ou desativado.");
    }

    // texto vazio ou so com espacos vira null; senao, tira os espacos das pontas
    private static string? Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    // o motivo e obrigatorio e tem no maximo 200 caracteres
    private static string ExigirMotivo(string? motivo)
    {
        // sem motivo: erro 400
        var texto = Texto(motivo) ?? throw new ArgumentException("Informe o motivo.");
        // motivo grande demais: erro 400
        if (texto.Length > 200) throw new ArgumentException("O motivo pode ter no máximo 200 caracteres.");
        // devolve o motivo limpo
        return texto;
    }

    // cria um item da venda. o item copia o nome e o preco do produto:
    // se o preco mudar amanha, esta venda continua com o valor que foi cobrado.
    private static ItemVenda NovoItem(Produto produto, int quantidade, int usuarioId) => new()
    {
        // qual produto
        ProdutoId = produto.Id,
        // a categoria (refeicao, proteina, bebida)
        Categoria = produto.Categoria,
        // copia do nome
        NomeProduto = produto.Nome,
        // copia do preco
        PrecoUnitario = produto.Preco,
        // quantidade
        Quantidade = quantidade,
        // subtotal = preco x quantidade, arredondado em centavos
        Subtotal = Math.Round(produto.Preco * quantidade, 2),
        // quando foi lancado
        LancadoEm = DateTime.Now,
        // quem lancou
        LancadoPorId = usuarioId,
    };

    // o total da venda = soma dos subtotais dos itens nao removidos
    private static void RecalcularTotal(Venda venda)
        => venda.Total = venda.Itens.Where(i => !i.Removido).Sum(i => i.Subtotal);

    // monta a resposta completa de uma venda (com itens e, se tiver, o estorno)
    private VendaResponse MontarDetalhe(Venda venda)
    {
        // se a venda foi estornada, busca o registro do estorno
        var estorno = venda.Status == StatusVenda.Estornada ? _vendas.BuscarEstorno(venda.Id) : null;
        // os ids de todos os usuarios que aparecem na venda
        var ids = IdsDeUsuarios(venda).ToList();
        // inclui quem pediu e quem autorizou o estorno
        if (estorno != null) ids.AddRange(new[] { estorno.SolicitadoPorId, estorno.AutorizadoPorId });
        // busca os nomes numa consulta so e monta a resposta
        return Montar(venda, _usuarios.NomesPorIds(ids), comItens: true, estorno);
    }

    // lista os ids de usuario que aparecem numa venda (para buscar os nomes de uma vez)
    // yield return: vai devolvendo um id de cada vez
    private static IEnumerable<int> IdsDeUsuarios(Venda v)
    {
        // quem abriu
        yield return v.UsuarioId;
        // quem cancelou, se tiver
        if (v.CanceladaPorId is int c) yield return c;
        // quem autorizou o cancelamento, se tiver
        if (v.CancelamentoAutorizadoPorId is int a) yield return a;
        // para cada item
        foreach (var i in v.Itens)
        {
            // quem lancou
            yield return i.LancadoPorId;
            // quem removeu, se tiver
            if (i.RemovidoPorId is int r) yield return r;
            // quem autorizou a remocao, se tiver
            if (i.RemocaoAutorizadaPorId is int ra) yield return ra;
        }
    }

    // transforma a venda do banco (entidade) no formato que a api devolve (dto vendaresponse).
    // assim nunca vaza dado interno (como o hash da senha) e os nomes ja vao prontos para a tela.
    private static VendaResponse Montar(Venda v, Dictionary<int, string> nomes, bool comItens, Estorno? estorno)
    {
        // funcao pequena: troca um id de usuario pelo nome (ou null se nao tiver)
        string? Nome(int? id) => id is int x && nomes.TryGetValue(x, out var n) ? n : null;

        // as linhas abaixo copiam os campos da venda para a resposta, um por um
        return new VendaResponse
        {
            Id = v.Id,
            Numero = v.Numero,
            DataOperacional = v.DataOperacional,
            Ficha = v.Ficha,
            ClienteId = v.ClienteId,
            // nome do cliente (null = balcao)
            ClienteNome = v.Cliente?.Nome,
            Status = v.Status,
            Total = v.Total,
            FormaPagamento = v.FormaPagamento,
            ValorRecebido = v.ValorRecebido,
            Troco = v.Troco,
            AbertaEm = v.AbertaEm,
            ApresentadaEm = v.ApresentadaEm,
            PagaEm = v.PagaEm,
            // nome de quem abriu
            Operador = Nome(v.UsuarioId),
            CanceladaEm = v.CanceladaEm,
            MotivoCancelamento = v.MotivoCancelamento,
            CanceladaPor = Nome(v.CanceladaPorId),
            CancelamentoAutorizadoPor = Nome(v.CancelamentoAutorizadoPorId),
            // quantidade total de itens nao removidos
            QuantidadeItens = v.Itens.Where(i => !i.Removido).Sum(i => i.Quantidade),
            // os itens so vao no detalhe (na lista vai vazio), em ordem de lancamento
            Itens = !comItens ? new() : v.Itens.OrderBy(i => i.LancadoEm).ThenBy(i => i.Id).Select(i => new ItemVendaResponse
            {
                Id = i.Id,
                ProdutoId = i.ProdutoId,
                // a refeicao "dona" da proteina extra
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
            // o estorno, se a venda foi estornada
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
