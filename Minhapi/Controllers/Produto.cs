using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Minhaapi.models;

[ApiController]
[Route("api/controller")]
c
    //Get/api/produtos
    [HttpGet]
    public IActionResult GetALl()
    {
        var produtos = serviceGetAll();
        return Ok(produtos);
        
    }
    //Get/Api/produtos
    [HttpGet ("(id)")]
    public IActionResult GetById(int id)
{
        var produtos = _service.GetById(id);
        if (produto == null)
        return NotFound();
        return Ok(produto);
}
// Post /api /produtos
[HttpPost]
public IActionResult Create(
    [FromBody] Produto produto)
    {
        if (ModelState.IsValid)
        return BadRequest(ModelState);

        var criado = service.Create(produto);

        return CreatedAtAction(
            nameof(GetById),
            new {id = criado.id},
            criado);

    //Put/api/produto/1
    [HttpPut("(id)")]
    public IActionResult Update(
    int id,
    [FromBody] Produto produto)
        {
            var atualizado =
            _service.Update(id, produto);
            
            if (atualizado == null)
            return NotFound();

            return Ok(atualizado);

        }

        //Delete/api/produto
        [HttpDelete("(id)")]
        public IActionResult Delete(int id)
        {
            var deletado = _service.Delete(id);

            if (!deletado)
                return NotFound();

            return NoContent();    
        }

    }

}
       