using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

// caixa (gaveta): caixa e administrador operam (abrir, sangria, suprimento, fechar).
// ver valores (historico e detalhe com esperado) e so do administrador.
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

    // get /api/caixas/atual → situacao do caixa aberto, sem o esperado (fechamento cego)
    [HttpGet("atual")]
    public IActionResult Atual() => Executar(() => _service.Atual());

    [HttpPost("abrir")]
    public IActionResult Abrir([FromBody] AbrirCaixaRequest req) => Executar(() => _service.Abrir(req, UsuarioId));

    [HttpPost("atual/sangrias")]
    public IActionResult Sangria([FromBody] MovimentoCaixaRequest req) => Executar(() => _service.Sangria(req, UsuarioId));

    [HttpPost("atual/suprimentos")]
    public IActionResult Suprimento([FromBody] MovimentoCaixaRequest req) => Executar(() => _service.Suprimento(req, UsuarioId));

    // fechamento cego: recebe o valor contado e so entao devolve esperado e diferenca
    [HttpPost("atual/fechar")]
    public IActionResult Fechar([FromBody] FecharCaixaRequest req) => Executar(() => _service.Fechar(req, UsuarioId));

    // get /api/caixas?de=2026-11-06&ate=2026-12-05 → historico com valores
    [Authorize(Roles = Perfis.Administrador)]
    [HttpGet]
    public IActionResult Listar([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate) => Executar(() => _service.Listar(de, ate));

    [Authorize(Roles = Perfis.Administrador)]
    [HttpGet("{id:int}")]
    public IActionResult Detalhe(int id) => Executar(() => _service.Detalhe(id));
}
