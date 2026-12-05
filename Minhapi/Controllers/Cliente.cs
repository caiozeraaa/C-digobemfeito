using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

[ApiController]
[Route("api/clientes")]
[Authorize] // Caixa e Administrador consultam e cadastram clientes
public class ClienteController : ControllerBase
{
    private readonly IClienteService _service;

    public ClienteController(IClienteService service) => _service = service;

    // GET /api/clientes?busca=ana&apenasAtivos=true
    [HttpGet]
    public IActionResult Listar([FromQuery] string? busca, [FromQuery] bool apenasAtivos = false)
        => Ok(_service.Listar(busca, apenasAtivos));

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var cliente = _service.GetById(id);
        return cliente == null ? NotFound(new { message = "Cliente não encontrado." }) : Ok(cliente);
    }

    [HttpPost]
    public IActionResult Criar([FromBody] ClienteRequest req)
    {
        try
        {
            var criado = _service.Criar(req);
            return CreatedAtAction(nameof(GetById), new { id = criado.Id }, criado);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id}")]
    public IActionResult Atualizar(int id, [FromBody] ClienteRequest req)
    {
        try { return Ok(_service.Atualizar(id, req)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    // Não existe DELETE: cliente pode ter vendas, então só desativa/reativa
    [HttpPatch("{id}/ativo")]
    public IActionResult AlterarAtivo(int id, [FromBody] AlterarAtivoRequest req)
    {
        try { return Ok(_service.AlterarAtivo(id, req.Ativo)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }
}
