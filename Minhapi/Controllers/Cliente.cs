using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

[ApiController]
[Route("api/clientes")]
[Authorize] // caixa e administrador consultam e cadastram clientes
public class ClienteController : ControllerBase
{
    private readonly IClienteService _service;
    private readonly IExportacaoService _exportacao;

    public ClienteController(IClienteService service, IExportacaoService exportacao)
    {
        _service = service;
        _exportacao = exportacao;
    }

    // get /api/clientes?busca=ana&apenasativos=true
    [HttpGet]
    public IActionResult Listar([FromQuery] string? busca, [FromQuery] bool apenasAtivos = false)
        => Ok(_service.Listar(busca, apenasAtivos));

    // get /api/clientes/exportar?busca=&apenasativos=&formato=csv|xlsx  (os mesmos filtros da tela)
    [HttpGet("exportar")]
    public IActionResult Exportar([FromQuery] string? busca, [FromQuery] bool apenasAtivos, [FromQuery] string? formato)
    {
        try
        {
            var arquivo = _exportacao.Clientes(busca, apenasAtivos, formato);
            return File(arquivo.Conteudo, arquivo.TipoConteudo, arquivo.NomeArquivo);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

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

    // nao existe delete: cliente pode ter vendas, entao so desativa/reativa
    [HttpPatch("{id}/ativo")]
    public IActionResult AlterarAtivo(int id, [FromBody] AlterarAtivoRequest req)
    {
        try { return Ok(_service.AlterarAtivo(id, req.Ativo)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }
}
