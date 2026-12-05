public interface IAuthService
{
    Task<LoginResponse> Login(LoginRequest request, CancellationToken cancelamento = default);
    LoginResponse VerificarCodigo(VerificarCodigoRequest request);
}
