using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

// movimentacoes manuais de estoque e historico: so o administrador (regra 23).
// as automaticas (venda, devolucao) acontecem dentro do atendimento.
[ApiController]
[Route("api/estoque")]
[Authorize(Roles = Perfis.Administrador)]
public class EstoqueController : ControllerBase
{
    private readonly IEstoqueService _service;

    public EstoqueController(IEstoqueService service) => _service = service;

    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // get /api/estoque/movimentacoes?produtoid=4&de=2026-11-06&ate=2026-12-05
    [HttpGet("movimentacoes")]
    public IActionResult Historico([FromQuery] int? produtoId, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)
    {
        try { return Ok(_service.Historico(produtoId, de, ate)); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    // post /api/estoque/movimentacoes  { produtoid, tipo: entrada|saida|ajuste, quantidade, motivo }
    [HttpPost("movimentacoes")]
    public IActionResult Movimentar([FromBody] MovimentarEstoqueRequest req)
    {
        try { return Ok(_service.Movimentar(req, UsuarioId)); }
        catch (RegraDeNegocioException ex) { return Conflict(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
