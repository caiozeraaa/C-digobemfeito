public interface IFotoService
{
    Task<string> SalvarAsync(IFormFile arquivo); // devolve o nome do arquivo salvo
    void Deletar(string? nomeArquivo);
}
