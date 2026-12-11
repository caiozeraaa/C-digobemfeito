using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

[ApiController]
[Route("api/produtos")]
[Authorize] // listar: qualquer usuário logado (o Caixa precisa dos produtos no atendimento)
public class ProdutoController : ControllerBase
{
    private readonly IProdutoService _service;
    private readonly IExportacaoService _exportacao;

    public ProdutoController(IProdutoService service, IExportacaoService exportacao)
    {
        _service = service;
        _exportacao = exportacao;
    }

    // GET /api/produtos?categoria=Bebida&apenasAtivos=true
    // Id do usuário logado (do token): quem cadastrou fica no histórico de estoque
    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public IActionResult Listar([FromQuery] string? categoria, [FromQuery] bool apenasAtivos = false)
        => Ok(_service.Listar(categoria, apenasAtivos));

    // GET /api/produtos/exportar?categoria=&apenasAtivos=&formato=csv|xlsx  (com o estoque; só Administrador)
    [Authorize(Roles = Perfis.Administrador)]
    [HttpGet("exportar")]
    public IActionResult Exportar([FromQuery] string? categoria, [FromQuery] bool apenasAtivos, [FromQuery] string? formato)
    {
        try
        {
            var arquivo = _exportacao.Produtos(categoria, apenasAtivos, formato);
            return File(arquivo.Conteudo, arquivo.TipoConteudo, arquivo.NomeArquivo);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var produto = _service.GetById(id);
        return produto == null ? NotFound(new { message = "Produto não encontrado." }) : Ok(produto);
    }

    [Authorize(Roles = Perfis.Administrador)] // cadastro de produtos: só o Administrador
    [HttpPost]
    public IActionResult Criar([FromBody] ProdutoRequest req)
    {
        try
        {
            var criado = _service.Criar(req, UsuarioId);
            return CreatedAtAction(nameof(GetById), new { id = criado.Id }, criado);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize(Roles = Perfis.Administrador)]
    [HttpPut("{id}")]
    public IActionResult Atualizar(int id, [FromBody] ProdutoRequest req)
    {
        try { return Ok(_service.Atualizar(id, req, UsuarioId)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    // Não existe DELETE: produto vendido fica no histórico, então só desativa/reativa
    [Authorize(Roles = Perfis.Administrador)]
    [HttpPatch("{id}/ativo")]
    public IActionResult AlterarAtivo(int id, [FromBody] AlterarAtivoRequest req)
    {
        try { return Ok(_service.AlterarAtivo(id, req.Ativo)); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize(Roles = Perfis.Administrador)]
    [HttpPost("{id}/foto")]
    [RequestSizeLimit(6 * 1024 * 1024)] // um pouco acima dos 5 MB, para o FotoService dar a mensagem certa
    public async Task<IActionResult> EnviarFoto(int id, IFormFile? arquivo)
    {
        if (arquivo == null || arquivo.Length == 0)
            return BadRequest(new { message = "Nenhum arquivo enviado." });

        try
        {
            var fotoUrl = await _service.SalvarFoto(id, arquivo);
            return Ok(new { fotoUrl });
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    [Authorize(Roles = Perfis.Administrador)]
    [HttpDelete("{id}/foto")]
    public IActionResult RemoverFoto(int id)
    {
        try
        {
            _service.RemoverFoto(id);
            return NoContent();
        }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }
}
