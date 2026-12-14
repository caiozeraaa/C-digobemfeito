using Microsoft.EntityFrameworkCore;
using Minhaapi.models;
using Minhaapi.Repositories;

namespace Minhaapi.Services;

public interface ICaixaService
{
    CaixaAtualResponse Atual();
    CaixaAtualResponse Abrir(AbrirCaixaRequest req, int usuarioId);
    CaixaAtualResponse Sangria(MovimentoCaixaRequest req, int usuarioId);
    CaixaAtualResponse Suprimento(MovimentoCaixaRequest req, int usuarioId);
    CaixaResponse Fechar(FecharCaixaRequest req, int usuarioId);
    List<CaixaResponse> Listar(DateOnly? de, DateOnly? ate);
    CaixaResponse Detalhe(int id);
    CaixaResponse? SituacaoParaPainel();
    DateOnly DiaOperacional();
}

// regras do caixa (secao 4.5):
// 24 um caixa aberto por vez, aberto com saldo inicial; atendimento so com caixa aberto
// 25 dia operacional = data da abertura
// 26 sangria livre ate o limite somado; passou, precisa do administrador
// 27 suprimento com administrador (configuravel)
// 28 fechamento cego: o operador so ve o esperado depois de informar o valor contado
// 29 esperado = saldo inicial + vendas em dinheiro + suprimentos − sangrias − estornos em dinheiro
// 30 so fecha sem atendimento em aberto; os valores do fechamento ficam gravados
public class CaixaService : ICaixaService
{
    private const decimal ValorMaximo = 100000m;

    private readonly ICaixaRepository _caixas;
    private readonly IConfiguracaoRepository _configuracoes;
    private readonly IUsuarioRepository _usuarios;
    private readonly IAutorizacaoService _autorizacao;

    public CaixaService(ICaixaRepository caixas, IConfiguracaoRepository configuracoes,
        IUsuarioRepository usuarios, IAutorizacaoService autorizacao)
    {
        _caixas = caixas;
        _configuracoes = configuracoes;
        _usuarios = usuarios;
        _autorizacao = autorizacao;
    }

    // data do caixa aberto; sem caixa aberto, a data de hoje
    public DateOnly DiaOperacional() => _caixas.Aberto()?.DataOperacional ?? DateOnly.FromDateTime(DateTime.Now);

    // ---------- situacao (visao cega, para quem opera) ----------

    public CaixaAtualResponse Atual()
    {
        var config = _configuracoes.Obter();
        var caixa = _caixas.Aberto();
        var resposta = new CaixaAtualResponse
        {
            Aberto = caixa != null,
            LimiteSangria = config.LimiteSangria,
            SuprimentoExigeSenha = config.SuprimentoExigeSenha,
            AtendimentosAbertos = _caixas.AtendimentosAbertos(),
        };
        if (caixa == null) return resposta;

        var movimentos = _caixas.Movimentos(caixa.Id);
        var nomes = _usuarios.NomesPorIds(movimentos.SelectMany(m => new[] { m.UsuarioId, m.AutorizadoPorId ?? 0 }).Append(caixa.AbertoPorId));

        // vendas e estornos sem valores: o operador sabe o que aconteceu, mas nao o total da gaveta
        var lancamentos = _caixas.VendasDoCaixa(caixa.Id)
            .Select(v => new LancamentoCegoResponse
            {
                Tipo = "Venda", Numero = $"#{v.Numero:000}", Hora = v.PagaEm ?? v.CanceladaEm ?? v.AbertaEm,
                Status = v.Status, FormaPagamento = FormasPagamento.Rotulo(v.FormaPagamento),
            })
            .Concat(_caixas.EstornosDoCaixa(caixa.Id).Select(x => new LancamentoCegoResponse
            {
                Tipo = "Estorno", Numero = $"#{x.Venda.Numero:000}", Hora = x.Estorno.CriadoEm,
                Status = "Estorno", FormaPagamento = FormasPagamento.Rotulo(x.Venda.FormaPagamento),
            }))
            .OrderByDescending(l => l.Hora)
            .ToList();

        resposta.Id = caixa.Id;
        resposta.DataOperacional = caixa.DataOperacional;
        resposta.AbertoPor = Nome(nomes, caixa.AbertoPorId);
        resposta.AbertoEm = caixa.AbertoEm;
        resposta.SaldoInicial = caixa.SaldoInicial;
        resposta.TotalSangrias = movimentos.Where(m => m.Tipo == TiposMovimentoCaixa.Sangria).Sum(m => m.Valor);
        resposta.Movimentos = movimentos.Select(m => MontarMovimento(m, nomes)).ToList();
        resposta.Lancamentos = lancamentos;
        return resposta;
    }

    // ---------- abrir ----------

    public CaixaAtualResponse Abrir(AbrirCaixaRequest req, int usuarioId)
    {
        var saldo = Valor(req.SaldoInicial, permiteZero: true, "saldo inicial");
        using (var transacao = _caixas.IniciarTransacao())
        {
            var aberto = _caixas.TravarAberto();
            if (aberto != null)
                throw new RegraDeNegocioException($"Já existe um caixa aberto desde {aberto.AbertoEm:dd/MM HH:mm}. Feche-o antes de abrir outro.");
            try
            {
                var agora = DateTime.Now;
                _caixas.Adicionar(new Caixa
                {
                    DataOperacional = DateOnly.FromDateTime(agora),
                    Status = StatusCaixa.Aberto,
                    SaldoInicial = saldo,
                    AbertoPorId = usuarioId,
                    AbertoEm = agora,
                });
            }
            catch (DbUpdateException)
            {
                // dois pedidos de abertura ao mesmo tempo: o indice unico ux_caixas_um_aberto recusa o segundo
                throw new RegraDeNegocioException("Já existe um caixa aberto.");
            }
            transacao.Commit();
        }
        return Atual();
    }

    // ---------- sangria e suprimento ----------

    public CaixaAtualResponse Sangria(MovimentoCaixaRequest req, int usuarioId)
    {
        var valor = Valor(req.Valor, permiteZero: false, "valor da sangria");
        var motivo = Motivo(req.Motivo);
        using (var transacao = _caixas.IniciarTransacao())
        {
            var caixa = ExigirAberto();
            var config = _configuracoes.Obter();
            var jaRetirado = _caixas.Movimentos(caixa.Id).Where(m => m.Tipo == TiposMovimentoCaixa.Sangria).Sum(m => m.Valor);

            // livre enquanto a soma das sangrias do caixa nao passar do limite (regra 26)
            int? autorizadoPor = null;
            if (jaRetirado + valor > config.LimiteSangria)
            {
                if (string.IsNullOrWhiteSpace(req.EmailAdministrador))
                    throw new AutorizacaoNegadaException(
                        $"Esta sangria passa do limite de {Moeda(config.LimiteSangria)} por caixa (já retirado: {Moeda(jaRetirado)}). Peça a autorização do Administrador.");
                autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);
            }

            Registrar(caixa, TiposMovimentoCaixa.Sangria, valor, motivo, usuarioId, autorizadoPor);
            transacao.Commit();
        }
        return Atual();
    }

    public CaixaAtualResponse Suprimento(MovimentoCaixaRequest req, int usuarioId)
    {
        var valor = Valor(req.Valor, permiteZero: false, "valor do suprimento");
        var motivo = Motivo(req.Motivo);
        using (var transacao = _caixas.IniciarTransacao())
        {
            var caixa = ExigirAberto();
            int? autorizadoPor = null;
            if (_configuracoes.Obter().SuprimentoExigeSenha) // regra 27 (padrao: exige)
                autorizadoPor = _autorizacao.ValidarAdministrador(req.EmailAdministrador, req.SenhaAdministrador);

            Registrar(caixa, TiposMovimentoCaixa.Suprimento, valor, motivo, usuarioId, autorizadoPor);
            transacao.Commit();
        }
        return Atual();
    }

    // ---------- fechamento cego ----------

    public CaixaResponse Fechar(FecharCaixaRequest req, int usuarioId)
    {
        var contado = Valor(req.ValorContado, permiteZero: true, "valor contado");
        int caixaId;
        using (var transacao = _caixas.IniciarTransacao())
        {
            var caixa = ExigirAberto();
            var abertos = _caixas.AtendimentosAbertos();
            if (abertos > 0)
                throw new RegraDeNegocioException(
                    $"Ainda há {abertos} atendimento(s) em andamento. Receba e pague, ou cancele, antes de fechar o caixa.");

            // o esperado e calculado agora e gravado: relatorios futuros leem o valor gravado (congelado)
            var esperado = Composicao(caixa).Esperado;
            caixa.Status = StatusCaixa.Fechado;
            caixa.FechadoPorId = usuarioId;
            caixa.FechadoEm = DateTime.Now;
            caixa.ValorContado = contado;
            caixa.ValorEsperado = esperado;
            caixa.Diferenca = contado - esperado;
            _caixas.Salvar();
            transacao.Commit();
            caixaId = caixa.Id;
        }
        return Detalhe(caixaId);
    }

    // ---------- consultas com valores (administrador) ----------

    public List<CaixaResponse> Listar(DateOnly? de, DateOnly? ate)
    {
        var fim = ate ?? DateOnly.FromDateTime(DateTime.Now);
        var inicio = de ?? fim.AddDays(-29);
        if (inicio > fim) throw new ArgumentException("A data inicial é depois da final.");
        return _caixas.Listar(inicio, fim).Select(Montar).ToList();
    }

    public CaixaResponse Detalhe(int id)
        => Montar(_caixas.BuscarPorId(id) ?? throw new KeyNotFoundException("Caixa não encontrado."));

    public CaixaResponse? SituacaoParaPainel()
        => _caixas.Aberto() is Caixa aberto ? Montar(aberto) : null;

    // ---------- apoio ----------

    private CaixaResponse Montar(Caixa c)
    {
        var movimentos = _caixas.Movimentos(c.Id);
        var vendasPagas = _caixas.VendasDoCaixa(c.Id).Where(v => v.PagaEm != null).ToList();
        var nomes = _usuarios.NomesPorIds(movimentos.SelectMany(m => new[] { m.UsuarioId, m.AutorizadoPorId ?? 0 })
            .Append(c.AbertoPorId).Append(c.FechadoPorId ?? 0));
        return new CaixaResponse
        {
            Id = c.Id,
            DataOperacional = c.DataOperacional,
            Status = c.Status,
            SaldoInicial = c.SaldoInicial,
            AbertoPor = Nome(nomes, c.AbertoPorId),
            AbertoEm = c.AbertoEm,
            FechadoPor = c.FechadoPorId is int f ? Nome(nomes, f) : null,
            FechadoEm = c.FechadoEm,
            ValorContado = c.ValorContado,
            ValorEsperado = c.ValorEsperado,
            Diferenca = c.Diferenca,
            Composicao = Composicao(c),
            VendasPagas = vendasPagas.Count,
            FaturamentoTotal = vendasPagas.Sum(v => v.Total),
            Movimentos = movimentos.Select(m => MontarMovimento(m, nomes)).ToList(),
        };
    }

    // regra 29. "vendas em dinheiro" conta tambem as que depois foram estornadas: o dinheiro entrou
    // na gaveta; a saida aparece em "estornos em dinheiro" (no caixa em que o estorno foi feito).
    private ComposicaoEsperado Composicao(Caixa c)
    {
        var movimentos = _caixas.Movimentos(c.Id);
        return new ComposicaoEsperado
        {
            SaldoInicial = c.SaldoInicial,
            VendasDinheiro = _caixas.VendasDoCaixa(c.Id)
                .Where(v => v.PagaEm != null && v.FormaPagamento == FormasPagamento.Dinheiro).Sum(v => v.Total),
            Suprimentos = movimentos.Where(m => m.Tipo == TiposMovimentoCaixa.Suprimento).Sum(m => m.Valor),
            Sangrias = movimentos.Where(m => m.Tipo == TiposMovimentoCaixa.Sangria).Sum(m => m.Valor),
            EstornosDinheiro = _caixas.EstornosDoCaixa(c.Id)
                .Where(x => x.Venda.FormaPagamento == FormasPagamento.Dinheiro).Sum(x => x.Estorno.Valor),
        };
    }

    private Caixa ExigirAberto()
        => _caixas.TravarAberto() ?? throw new RegraDeNegocioException("Não há caixa aberto. Abra o caixa primeiro.");

    private void Registrar(Caixa caixa, string tipo, decimal valor, string motivo, int usuarioId, int? autorizadoPor)
    {
        _caixas.AdicionarMovimento(new MovimentoCaixa
        {
            CaixaId = caixa.Id, Tipo = tipo, Valor = valor, Motivo = motivo,
            UsuarioId = usuarioId, AutorizadoPorId = autorizadoPor, CriadoEm = DateTime.Now,
        });
        _caixas.Salvar();
    }

    private static MovimentoCaixaResponse MontarMovimento(MovimentoCaixa m, Dictionary<int, string> nomes) => new()
    {
        Id = m.Id, Tipo = m.Tipo, Valor = m.Valor, Motivo = m.Motivo, CriadoEm = m.CriadoEm,
        Usuario = Nome(nomes, m.UsuarioId),
        AutorizadoPor = m.AutorizadoPorId is int a ? Nome(nomes, a) : null,
    };

    private static decimal Valor(decimal valor, bool permiteZero, string campo)
    {
        valor = Math.Round(valor, 2);
        if (valor < 0 || (!permiteZero && valor == 0))
            throw new ArgumentException($"Informe o {campo}{(permiteZero ? " (0 ou mais)" : " (maior que zero)")}.");
        if (valor > ValorMaximo) throw new ArgumentException($"O {campo} passa do limite permitido.");
        return valor;
    }

    private static string Motivo(string? motivo)
    {
        var texto = (motivo ?? "").Trim();
        if (texto.Length < 3) throw new ArgumentException("Informe o motivo.");
        return texto.Length > 200 ? texto[..200] : texto;
    }

    private static string Nome(Dictionary<int, string> nomes, int id) => nomes.TryGetValue(id, out var n) ? n : "—";

    private static string Moeda(decimal valor) => valor.ToString("C", new System.Globalization.CultureInfo("pt-BR"));
}
