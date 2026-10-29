using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

[ApiController]
[Route("api/venda")]
[Authorize] // ✅ Protege TODAS as rotas desta classe
public class VendaController : ControllerBase
{
    private readonly IVendaService _service;

    public VendaController(IVendaService service) => _service = service;

    [HttpGet]
    public IActionResult GetAll([FromQuery] string? cliente = null)
        => Ok(_service.GetAll(cliente));

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var venda = _service.GetById(id);
        if (venda == null) return NotFound("Venda não encontrada.");
        return Ok(venda);
    }

    [HttpPost]
    // ✅ REMOVIDO: [AllowAnonymous]. Agora a criação de vendas também exige autenticação.
    public IActionResult Create([FromBody] CriarVendaRequest request)
    {
        try
        {
            var venda = _service.Create(request.ClienteId, request.ProdutoId, request.Quantidade);
            return CreatedAtAction(nameof(GetById), new { id = venda.Id }, venda);
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpPut("{id}")]
    public IActionResult Update(int id, [FromBody] CriarVendaRequest request)
    {
        try
        {
            var venda = _service.Update(id, request.ClienteId, request.ProdutoId, request.Quantidade);
            return Ok(venda);
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        try
        {
            _service.Delete(id);
            return NoContent();
        }
        catch (KeyNotFoundException ex) 
        { 
            return NotFound(ex.Message); 
        }
    }
}