using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Repositories;
using Minhaapi.Services;

// Atendimento: Caixa e Administrador usam todas as rotas.
// As ações sensíveis pedem e-mail e senha do Administrador NO CORPO do pedido (conferidos no service).
[ApiController]
[Route("api/vendas")]
[Authorize]
public class VendaController : ControllerBase
{
    private readonly IVendaService _service;
    private readonly IExportacaoService _exportacao;
    private readonly IPdfService _pdf;

    public VendaController(IVendaService service, IExportacaoService exportacao, IPdfService pdf)
    {
        _service = service;
        _exportacao = exportacao;
        _pdf = pdf;
    }

    // Id do usuário logado, lido do token (claim NameIdentifier). Nunca vem do corpo do pedido.
    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Transforma cada tipo de erro do service no código HTTP certo (ver Models/Excecoes.cs)
    private IActionResult Executar(Func<object> acao)
    {
        try { return Ok(acao()); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (AutorizacaoNegadaException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message }); }
        catch (RegraDeNegocioException ex) { return Conflict(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    // GET /api/vendas?de=2026-12-01&ate=2026-12-05&status=Paga&forma=Pix&busca=12
    // GET /api/vendas?apenasAbertas=true   (atendimentos em andamento, de qualquer dia)
    [HttpGet]
    public IActionResult Listar([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, [FromQuery] string? status,
        [FromQuery] string? forma, [FromQuery] string? busca, [FromQuery] bool apenasAbertas = false)
        => Executar(() => _service.Listar(new FiltroVendas
        {
            De = de, Ate = ate, Status = status, FormaPagamento = forma, Busca = busca, ApenasAbertas = apenasAbertas,
        }));

    // GET /api/vendas/exportar?de=...&ate=...&status=...&forma=...&busca=...&formato=csv|xlsx  (mesmos filtros da tela)
    // Devolve um .csv (padrão) ou um .xlsx. Caixa e Administrador: são os mesmos dados que já veem na tela de Vendas.
    [HttpGet("exportar")]
    public IActionResult Exportar([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate, [FromQuery] string? status,
        [FromQuery] string? forma, [FromQuery] string? busca, [FromQuery] string? formato)
    {
        try
        {
            var arquivo = _exportacao.Vendas(new FiltroVendas { De = de, Ate = ate, Status = status, FormaPagamento = forma, Busca = busca }, formato);
            return File(arquivo.Conteudo, arquivo.TipoConteudo, arquivo.NomeArquivo);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("{id}")]
    public IActionResult Detalhe(int id) => Executar(() => _service.Detalhe(id));

    // GET /api/vendas/15/comprovante  → PDF da venda (Caixa e Administrador).
    // Estornada, cancelada ou ainda não paga: o PDF sai com um selo grande avisando.
    [HttpGet("{id}/comprovante")]
    public IActionResult Comprovante(int id)
    {
        try
        {
            var venda = _service.Detalhe(id);
            return File(_pdf.Comprovante(venda), "application/pdf",
                $"comprovante_{venda.DataOperacional:yyyy-MM-dd}_{venda.Numero:000}.pdf");
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [HttpPost]
    public IActionResult Abrir([FromBody] AbrirVendaRequest req)
        => Executar(() => _service.Abrir(req, UsuarioId));

    [HttpPost("{id}/refeicoes")]
    public IActionResult AdicionarRefeicao(int id, [FromBody] AdicionarRefeicaoRequest req)
        => Executar(() => _service.AdicionarRefeicao(id, req, UsuarioId));

    [HttpPost("{id}/bebidas")]
    public IActionResult AdicionarBebida(int id, [FromBody] AdicionarBebidaRequest req)
        => Executar(() => _service.AdicionarBebida(id, req, UsuarioId));

    // POST (e não DELETE): o item não é apagado, só marcado como removido, com motivo e autorização
    [HttpPost("{id}/itens/{itemId}/remover")]
    public IActionResult RemoverItem(int id, int itemId, [FromBody] AutorizacaoRequest req)
        => Executar(() => _service.RemoverItem(id, itemId, req, UsuarioId));

    [HttpPut("{id}/cliente")]
    public IActionResult VincularCliente(int id, [FromBody] VincularClienteRequest req)
        => Executar(() => _service.VincularCliente(id, req.ClienteId));

    [HttpPost("{id}/receber")]
    public IActionResult Receber(int id) => Executar(() => _service.Receber(id));

    [HttpPost("{id}/reabrir")]
    public IActionResult Reabrir(int id) => Executar(() => _service.Reabrir(id));

    [HttpPost("{id}/pagar")]
    public IActionResult Pagar(int id, [FromBody] PagarRequest req)
        => Executar(() => _service.Pagar(id, req, UsuarioId));

    [HttpPost("{id}/cancelar")]
    public IActionResult Cancelar(int id, [FromBody] AutorizacaoRequest req)
        => Executar(() => _service.Cancelar(id, req, UsuarioId));

    [HttpPost("{id}/estornar")]
    public IActionResult Estornar(int id, [FromBody] EstornarRequest req)
        => Executar(() => _service.Estornar(id, req, UsuarioId));
}
