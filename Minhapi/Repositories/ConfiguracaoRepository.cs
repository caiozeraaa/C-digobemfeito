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

    // a tabela tem uma linha so (id = 1). se ainda nao existir, devolve os valores padrao.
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
