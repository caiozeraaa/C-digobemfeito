using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Repositories;

// Configurações são só duas chaves liga/desliga, sem regra de negócio:
// por isso o controller fala direto com o repositório, sem um service no meio.
[ApiController]
[Route("api/configuracoes")]
[Authorize] // ler: qualquer usuário logado (o atendimento precisa saber se a ficha é obrigatória)
public class ConfiguracaoController : ControllerBase
{
    private readonly IConfiguracaoRepository _repo;

    public ConfiguracaoController(IConfiguracaoRepository repo) => _repo = repo;

    [HttpGet]
    public IActionResult Obter() => Ok(_repo.Obter());

    [Authorize(Roles = Perfis.Administrador)] // mudar: só o dono
    [HttpPut]
    public IActionResult Salvar([FromBody] Configuracao config)
    {
        _repo.Salvar(config);
        return Ok(_repo.Obter());
    }
}
