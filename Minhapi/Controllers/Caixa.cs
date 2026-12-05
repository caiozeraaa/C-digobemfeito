using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

// Caixa (gaveta): Caixa e Administrador operam (abrir, sangria, suprimento, fechar).
// Ver valores (histórico e detalhe com esperado) é só do Administrador.
[ApiController]
[Route("api/caixas")]
[Authorize]
public class CaixaController : ControllerBase
{
    private readonly ICaixaService _service;

    public CaixaController(ICaixaService service) => _service = service;

    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private IActionResult Executar(Func<object?> acao)
    {
        try { return Ok(acao()); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (AutorizacaoNegadaException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message }); }
        catch (RegraDeNegocioException ex) { return Conflict(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    // GET /api/caixas/atual → situação do caixa aberto, SEM o esperado (fechamento cego)
    [HttpGet("atual")]
    public IActionResult Atual() => Executar(() => _service.Atual());

    [HttpPost("abrir")]
    public IActionResult Abrir([FromBody] AbrirCaixaRequest req) => Executar(() => _service.Abrir(req, UsuarioId));

    [HttpPost("atual/sangrias")]
    public IActionResult Sangria([FromBody] MovimentoCaixaRequest req) => Executar(() => _service.Sangria(req, UsuarioId));

    [HttpPost("atual/suprimentos")]
    public IActionResult Suprimento([FromBody] MovimentoCaixaRequest req) => Executar(() => _service.Suprimento(req, UsuarioId));

    // Fechamento cego: recebe o valor contado e SÓ ENTÃO devolve esperado e diferença
    [HttpPost("atual/fechar")]
    public IActionResult Fechar([FromBody] FecharCaixaRequest req) => Executar(() => _service.Fechar(req, UsuarioId));

    // GET /api/caixas?de=2026-11-06&ate=2026-12-05 → histórico com valores
    [Authorize(Roles = Perfis.Administrador)]
    [HttpGet]
    public IActionResult Listar([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate) => Executar(() => _service.Listar(de, ate));

    [Authorize(Roles = Perfis.Administrador)]
    [HttpGet("{id:int}")]
    public IActionResult Detalhe(int id) => Executar(() => _service.Detalhe(id));
}
