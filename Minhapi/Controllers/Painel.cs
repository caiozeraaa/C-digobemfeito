using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Services;

// Painel do Dono: só o Administrador
[ApiController]
[Route("api/painel")]
[Authorize(Roles = Perfis.Administrador)]
public class PainelController : ControllerBase
{
    private readonly IPainelService _service;
    private readonly IExportacaoService _exportacao;

    public PainelController(IPainelService service, IExportacaoService exportacao)
    {
        _service = service;
        _exportacao = exportacao;
    }

    // GET /api/painel?periodo=hoje | 7 | 30
    [HttpGet]
    public IActionResult Obter([FromQuery] string? periodo) => Ok(_service.Montar(periodo));

    // GET /api/painel/perdas/exportar?periodo=hoje | 7 | 30  → arquivo .csv com cada perda do período
    [HttpGet("perdas/exportar")]
    public IActionResult ExportarPerdas([FromQuery] string? periodo)
    {
        var arquivo = _exportacao.Perdas(periodo);
        return File(arquivo.Conteudo, "text/csv; charset=utf-8", arquivo.NomeArquivo);
    }
}
