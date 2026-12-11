using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

// Relatórios em arquivo: só o Administrador (o Caixa recebe 403)
[ApiController]
[Route("api/relatorios")]
[Authorize(Roles = Perfis.Administrador)]
public class RelatorioController : ControllerBase
{
    private readonly IRelatorioService _relatorios;
    private readonly IPdfService _pdf;

    public RelatorioController(IRelatorioService relatorios, IPdfService pdf)
    {
        _relatorios = relatorios;
        _pdf = pdf;
    }

    // GET /api/relatorios/vendas/pdf?de=2026-12-01&ate=2026-12-11  → resumo do período em PDF
    [HttpGet("vendas/pdf")]
    public IActionResult VendasPdf([FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)
    {
        try
        {
            var resumo = _relatorios.ResumoVendas(de, ate);
            return File(_pdf.ResumoVendas(resumo), "application/pdf",
                $"resumo_vendas_{resumo.De:yyyy-MM-dd}_a_{resumo.Ate:yyyy-MM-dd}.pdf");
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
