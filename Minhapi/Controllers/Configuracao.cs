using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;
using Minhaapi.Repositories;

// configuracoes: poucas chaves e uma conferencia simples de valores.
// por isso o controller fala direto com o repositorio, sem um service no meio.
[ApiController]
[Route("api/configuracoes")]
[Authorize] // ler: qualquer usuario logado (o atendimento precisa saber se a ficha e obrigatoria)
public class ConfiguracaoController : ControllerBase
{
    private readonly IConfiguracaoRepository _repo;

    public ConfiguracaoController(IConfiguracaoRepository repo) => _repo = repo;

    [HttpGet]
    public IActionResult Obter() => Ok(_repo.Obter());

    [Authorize(Roles = Perfis.Administrador)] // mudar: so o dono
    [HttpPut]
    public IActionResult Salvar([FromBody] Configuracao config)
    {
        if (config.LimiteSangria < 0 || config.LimiteSangria > 100000)
            return BadRequest(new { message = "O limite de sangria deve ser de R$ 0,00 a R$ 100.000,00." });
        config.LimiteSangria = Math.Round(config.LimiteSangria, 2);
        _repo.Salvar(config);
        return Ok(_repo.Obter());
    }
}
