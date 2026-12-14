using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Minhaapi.models;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
        => _authService = authService;

    // rotas abertas: sem elas ninguem conseguiria obter o token
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancelamento)
    {
        try
        {
            // caixa: ja vem o token. administrador: vem o desafio do 2fa (sem token).
            return Ok(await _authService.Login(request, cancelamento)); // 200
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message }); // 401
        }
        catch (EnvioDeEmailException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = ex.Message }); // 503
        }
    }

    // 2o passo do administrador: codigo de 6 digitos que chegou por e-mail → token
    [AllowAnonymous]
    [HttpPost("2fa/verificar")]
    public IActionResult VerificarCodigo([FromBody] VerificarCodigoRequest request)
    {
        try
        {
            return Ok(_authService.VerificarCodigo(request));
        }
        catch (CodigoInvalidoException ex)
        {
            // 400 e nao 401: o front faz logout automatico em qualquer 401
            return BadRequest(new { message = ex.Message, voltarAoLogin = ex.VoltarAoLogin });
        }
    }
}
