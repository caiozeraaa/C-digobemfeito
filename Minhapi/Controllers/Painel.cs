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

    public PainelController(IPainelService service) => _service = service;

    // GET /api/painel?periodo=hoje | 7 | 30
    [HttpGet]
    public IActionResult Obter([FromQuery] string? periodo) => Ok(_service.Montar(periodo));
}
