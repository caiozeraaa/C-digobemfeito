using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

namespace Minhaapi.Controllers; // ✅ Adicione o namespace se ainda não tiver

[ApiController]
[Route("api/venda")]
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
        if (venda == null) return NotFound(new { message = "Venda não encontrada." });
        return Ok(venda);
    }

    [HttpPost]
    public IActionResult Create([FromBody] CriarVendaRequest request)
    {
        try
        {
            var venda = _service.Create(request.ClienteId, request.ProdutoId, request.Quantidade);
            return CreatedAtAction(nameof(GetById), new { id = venda.Id }, venda);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id}")]
    public IActionResult Update(int id, [FromBody] CriarVendaRequest request)
    {
        try
        {
            var venda = _service.Update(id, request.ClienteId, request.ProdutoId, request.Quantidade);
            return Ok(venda);
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        try
        {
            _service.Delete(id);
            return NoContent(); // 204 No Content é o padrão REST para exclusão bem-sucedida
        }
        catch (KeyNotFoundException ex) 
        { 
            return NotFound(new { message = ex.Message }); 
        }
        // ✅ CORREÇÃO APLICADA: Removido o catch (Exception ex). 
        // Se o banco cair ou der erro de transação, o ASP.NET retornará automaticamente um 500 Internal Server Error, 
        // que é o comportamento seguro e correto, sem expor detalhes do servidor.
    }
}