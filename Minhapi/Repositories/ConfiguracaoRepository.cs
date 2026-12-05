using Minhaapi.Data;
using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface IConfiguracaoRepository
{
    Configuracao Obter();
    void Salvar(Configuracao config);
}

public class ConfiguracaoRepository : IConfiguracaoRepository
{
    private readonly AppDbContext _context;

    public ConfiguracaoRepository(AppDbContext context) => _context = context;

    // A tabela tem uma linha só (id = 1). Se ainda não existir, devolve os valores padrão.
    public Configuracao Obter()
        => _context.Configuracoes.FirstOrDefault(c => c.Id == 1) ?? new Configuracao();

    public void Salvar(Configuracao config)
    {
        config.Id = 1;
        if (_context.Configuracoes.Any(c => c.Id == 1))
            _context.Configuracoes.Update(config);
        else
            _context.Configuracoes.Add(config);
        _context.SaveChanges();
    }
}
