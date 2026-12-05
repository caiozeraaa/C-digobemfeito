using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Minhaapi.models;
using Minhaapi.Services;

[ApiController]
[Route("api/produtos")]
[Authorize] // listar produtos: qualquer usuário logado (o Caixa precisa deles no atendimento)
public class ProdutoController : ControllerBase
{
    private readonly IProdutoService _service;

    public ProdutoController(IProdutoService service)
        => _service = service;

    //Get/api/produtos
    [HttpGet]
    public IActionResult GetAll()
    {
        var produtos = _service.GetAll();
        return Ok(produtos);
    }

    //Get/api/produtos/{id}
    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var produto = _service.GetById(id);
        if (produto == null)
            return NotFound();
        return Ok(produto);
    }

    //Post /api/produtos
    [Authorize(Roles = Perfis.Administrador)] // cadastro de produtos: só o Administrador
    [HttpPost]
    public IActionResult Create([FromBody] Produto produto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var criado = _service.Create(produto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = criado.Id },
            criado);
    }

    //Put/api/produtos/{id}
    [Authorize(Roles = Perfis.Administrador)]
    [HttpPut("{id}")]
    public IActionResult Update(int id, [FromBody] Produto produto)
    {
        var atualizado = _service.Update(id, produto);

        if (atualizado == null)
            return NotFound();

        return Ok(atualizado);
    }

    //Delete/api/produtos/{id}
    [Authorize(Roles = Perfis.Administrador)]
    [HttpDelete("{id}")]
    public IActionResult Delete(int id)
    {
        var deletado = _service.Delete(id);

        if (!deletado)
            return NotFound();

        return NoContent();
    }

    [Authorize(Roles = Perfis.Administrador)]
    [HttpPost("{id}/foto")]
    public async Task<IActionResult> UploadFoto(
        int id, IFormFile arquivo)
    {
        if (arquivo == null || arquivo.Length == 0)
            return BadRequest(new { message = "Nenhum arquivo enviado." });

        try
        {
            var fotoBase64 = await _service.SalvarFoto(id, arquivo);
            return Ok(new { fotoBase64 });
        }
        catch (KeyNotFoundException ex)
            { return NotFound(new { message = ex.Message }); }
        catch (ArgumentException ex)
            { return BadRequest(new { message = ex.Message }); }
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
        catch (KeyNotFoundException ex)
            { return NotFound(new { message = ex.Message }); }
    }
}