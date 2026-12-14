// controller de vendas: as rotas http do atendimento (abrir, lancar itens, receber, pagar, cancelar...).
// o controller nao tem regra de negocio: ele so recebe o pedido, chama o service e devolve a resposta.

// claims: as informacoes que estao dentro do token (id, nome, perfil)
using System.Security.Claims;
// [authorize]: exige usuario logado
using Microsoft.AspNetCore.Authorization;
// controllerbase, [httpget], [httppost] e os retornos ok, notfound...
using Microsoft.AspNetCore.Mvc;
// as classes do projeto: modelos, repositorios e servicos
using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

// caixa e administrador usam todas as rotas deste controller.
// as acoes sensiveis (cancelar, estornar, remover item depois de receber) pedem e-mail e senha
// do administrador no corpo do pedido, e quem confere e o service.
// [apicontroller]: le o json do corpo e valida o formato automaticamente
[ApiController]
// todas as rotas daqui comecam com /api/vendas
[Route("api/vendas")]
// precisa estar logado (qualquer perfil)
[Authorize]
public class VendaController : ControllerBase
{
    // os servicos que este controller usa. readonly: so recebem valor no construtor.
    // regras da venda
    private readonly IVendaService _service;
    // arquivos csv e excel
    private readonly IExportacaoService _exportacao;
    // comprovante em pdf
    private readonly IPdfService _pdf;

    // construtor: a injecao de dependencia (program.cs) entrega os servicos prontos aqui
    public VendaController(IVendaService service, IExportacaoService exportacao, IPdfService pdf)
    {
        // guarda cada servico para usar nos metodos
        _service = service;
        _exportacao = exportacao;
        _pdf = pdf;
    }

    // id do usuario logado, lido de dentro do token (claim nameidentifier).
    // nunca vem do corpo do pedido: assim ninguem consegue se passar por outro usuario.
    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // executa a acao e transforma cada tipo de erro no codigo http certo (ver models/excecoes.cs)
    private IActionResult Executar(Func<object> acao)
    {
        // deu certo: 200 com o resultado em json
        try { return Ok(acao()); }
        // nao achou (venda ou item que nao existe): 404
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        // senha do administrador errada ou sem permissao: 403
        catch (AutorizacaoNegadaException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message }); }
        // a regra nao deixa agora (ex.: pagar uma venda ja paga): 409
        catch (RegraDeNegocioException ex) { return Conflict(new { message = ex.Message }); }
        // dado invalido (ex.: quantidade negativa): 400
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    // get /api/vendas?de=2026-12-01&ate=2026-12-05&status=paga&forma=pix&busca=12
    // get /api/vendas?apenasabertas=true   (atendimentos em andamento, de qualquer dia)
    // [fromquery]: o valor vem da url, depois do "?"
    [HttpGet]
    public IActionResult Listar([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, [FromQuery] string? status,
        [FromQuery] string? forma, [FromQuery] string? busca, [FromQuery] bool apenasAbertas = false)
        // junta os filtros num objeto e pede a lista para o service
        => Executar(() => _service.Listar(new FiltroVendas
        {
            De = de, Ate = ate, Status = status, FormaPagamento = forma, Busca = busca, ApenasAbertas = apenasAbertas,
        }));

    // get /api/vendas/exportar?de=...&ate=...&formato=csv|xlsx  (os mesmos filtros da tela)
    // devolve um arquivo .csv (padrao) ou .xlsx (excel). caixa e administrador podem.
    [HttpGet("exportar")]
    public IActionResult Exportar([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, [FromQuery] string? status,
        [FromQuery] string? forma, [FromQuery] string? busca, [FromQuery] string? formato)
    {
        try
        {
            // o service de exportacao monta o arquivo com as vendas filtradas
            var arquivo = _exportacao.Vendas(new FiltroVendas { De = de, Ate = ate, Status = status, FormaPagamento = forma, Busca = busca }, formato);
            // file(...): devolve os bytes como download, com o tipo e o nome do arquivo
            return File(arquivo.Conteudo, arquivo.TipoConteudo, arquivo.NomeArquivo);
        }
        // formato desconhecido (ex.: "pdf"): 400
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    // get /api/vendas/15: uma venda com todos os itens
    [HttpGet("{id}")]
    public IActionResult Detalhe(int id) => Executar(() => _service.Detalhe(id));

    // get /api/vendas/15/comprovante: o pdf da venda (caixa e administrador).
    // venda estornada, cancelada ou ainda nao paga sai com um selo grande avisando.
    [HttpGet("{id}/comprovante")]
    public IActionResult Comprovante(int id)
    {
        try
        {
            // busca a venda com os itens (a mesma que a tela mostra)
            var venda = _service.Detalhe(id);
            // gera o pdf e devolve como download, com a data e o numero no nome do arquivo
            return File(_pdf.Comprovante(venda), "application/pdf",
                $"comprovante_{venda.DataOperacional:yyyy-MM-dd}_{venda.Numero:000}.pdf");
        }
        // venda que nao existe: 404
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    // post /api/vendas: abre um atendimento novo (com ficha e cliente opcionais)
    // [frombody]: os dados vem no corpo do pedido, em json
    [HttpPost]
    public IActionResult Abrir([FromBody] AbrirVendaRequest req)
        => Executar(() => _service.Abrir(req, UsuarioId));

    // post /api/vendas/15/refeicoes: lanca uma refeicao dizendo quantas proteinas o cliente pegou
    [HttpPost("{id}/refeicoes")]
    public IActionResult AdicionarRefeicao(int id, [FromBody] AdicionarRefeicaoRequest req)
        => Executar(() => _service.AdicionarRefeicao(id, req, UsuarioId));

    // post /api/vendas/15/bebidas: lanca uma bebida (e baixa o estoque)
    [HttpPost("{id}/bebidas")]
    public IActionResult AdicionarBebida(int id, [FromBody] AdicionarBebidaRequest req)
        => Executar(() => _service.AdicionarBebida(id, req, UsuarioId));

    // post (e nao delete): o item nao e apagado, so marcado como removido, com motivo e autorizacao
    [HttpPost("{id}/itens/{itemId}/remover")]
    public IActionResult RemoverItem(int id, int itemId, [FromBody] AutorizacaoRequest req)
        => Executar(() => _service.RemoverItem(id, itemId, req, UsuarioId));

    // put /api/vendas/15/cliente: liga (ou troca) o cliente cadastrado do atendimento
    [HttpPut("{id}/cliente")]
    public IActionResult VincularCliente(int id, [FromBody] VincularClienteRequest req)
        => Executar(() => _service.VincularCliente(id, req.ClienteId));

    // post /api/vendas/15/receber: apresenta a conta (status aberta vira apresentada)
    [HttpPost("{id}/receber")]
    public IActionResult Receber(int id) => Executar(() => _service.Receber(id));

    // post /api/vendas/15/reabrir: volta a conta para aberta (para lancar mais itens)
    [HttpPost("{id}/reabrir")]
    public IActionResult Reabrir(int id) => Executar(() => _service.Reabrir(id));

    // post /api/vendas/15/pagar: registra o pagamento. o front manda so a forma e o valor recebido;
    // o total e o troco sao calculados no service.
    [HttpPost("{id}/pagar")]
    public IActionResult Pagar(int id, [FromBody] PagarRequest req)
        => Executar(() => _service.Pagar(id, req, UsuarioId));

    // post /api/vendas/15/cancelar: cancela um atendimento nao pago (com itens, precisa da senha do dono)
    [HttpPost("{id}/cancelar")]
    public IActionResult Cancelar(int id, [FromBody] AutorizacaoRequest req)
        => Executar(() => _service.Cancelar(id, req, UsuarioId));

    // post /api/vendas/15/estornar: devolve o dinheiro de uma venda ja paga (sempre com a senha do dono)
    [HttpPost("{id}/estornar")]
    public IActionResult Estornar(int id, [FromBody] EstornarRequest req)
        => Executar(() => _service.Estornar(id, req, UsuarioId));
}
