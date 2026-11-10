public class FotoService : IFotoService
{
    private readonly string _pasta;
    private static readonly string[] _extensoes =
        { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private const long _tamanhoMax = 5 * 1024 * 1024; // 5 MB

    public FotoService(IWebHostEnvironment env)
    {
        // WebRootPath pode ser null se wwwroot não existir ainda
        var raiz = env.WebRootPath
            ?? Path.Combine(env.ContentRootPath, "wwwroot");
        _pasta = Path.Combine(raiz, "uploads", "produtos");
        Directory.CreateDirectory(_pasta); // cria se não existir
    }

    public async Task<string> SalvarAsync(IFormFile arquivo)
    {
        var ext = Path.GetExtension(arquivo.FileName).ToLower();

        if (!_extensoes.Contains(ext))
            throw new ArgumentException(
                "Formato inválido. Use JPG, PNG, GIF ou WEBP.");

        if (arquivo.Length > _tamanhoMax)
            throw new ArgumentException(
                "Arquivo muito grande. Máximo: 5 MB.");

        var nomeArquivo = $"{Guid.NewGuid()}{ext}"; // ex: a3f9b2c1.jpg
        var caminho = Path.Combine(_pasta, nomeArquivo);

        using var stream = new FileStream(caminho, FileMode.Create);
        await arquivo.CopyToAsync(stream);

        return nomeArquivo; // retorna só o nome, não o caminho completo
    }

      public void Deletar(string nomeArquivo)
    {
        if (string.IsNullOrWhiteSpace(nomeArquivo)) return;

        var caminho = Path.Combine(_pasta, nomeArquivo);

        if (File.Exists(caminho))
            File.Delete(caminho);
        // Se não existe, ignora silenciosamente (idempotente)
    }
} // fim da classe FotoService