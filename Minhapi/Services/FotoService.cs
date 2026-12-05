// Guarda as fotos dos produtos em Minhapi/uploads/produtos (pasta fora do Git).
// O navegador busca a foto pelo endereço /uploads/produtos/<arquivo> (ver Program.cs).
public class FotoService : IFotoService
{
    private readonly string _pasta;
    private static readonly string[] _extensoes = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long _tamanhoMax = 5 * 1024 * 1024; // 5 MB

    public FotoService(IWebHostEnvironment env)
    {
        _pasta = Path.Combine(env.ContentRootPath, "uploads", "produtos");
        Directory.CreateDirectory(_pasta);
    }

    public async Task<string> SalvarAsync(IFormFile arquivo)
    {
        var ext = Path.GetExtension(arquivo.FileName).ToLowerInvariant();

        if (!_extensoes.Contains(ext))
            throw new ArgumentException("Formato inválido. Use JPG, PNG ou WEBP.");
        if (arquivo.Length > _tamanhoMax)
            throw new ArgumentException("Arquivo muito grande. O limite é 5 MB.");

        // Nome aleatório (GUID): evita colisão e não usa o nome enviado pelo usuário no disco
        var nome = $"{Guid.NewGuid()}{ext}";

        using var stream = new FileStream(Path.Combine(_pasta, nome), FileMode.Create);
        await arquivo.CopyToAsync(stream);
        return nome;
    }

    public void Deletar(string? nomeArquivo)
    {
        if (string.IsNullOrWhiteSpace(nomeArquivo)) return;
        // Path.GetFileName impede caminhos como "../../arquivo"
        var caminho = Path.Combine(_pasta, Path.GetFileName(nomeArquivo));
        if (File.Exists(caminho)) File.Delete(caminho);
    }
}
