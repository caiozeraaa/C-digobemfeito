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

    // Rotas abertas: sem elas ninguém conseguiria obter o token
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancelamento)
    {
        try
        {
            // Caixa: já vem o token. Administrador: vem o desafio do 2FA (sem token).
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

    // 2º passo do Administrador: código de 6 dígitos que chegou por e-mail → token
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
            // 400 e não 401: o front faz logout automático em qualquer 401
            return BadRequest(new { message = ex.Message, voltarAoLogin = ex.VoltarAoLogin });
        }
    }
}
