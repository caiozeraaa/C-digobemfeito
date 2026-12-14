using Microsoft.EntityFrameworkCore;
using Minhaapi.Data;
using Minhaapi.models;

namespace Minhaapi.Repositories;

public interface ICodigoVerificacaoRepository
{
    void Criar(CodigoVerificacao codigo);
    CodigoVerificacao? BuscarPorId(int id);
    bool RegistrarTentativa(int id, int maximo);
    bool MarcarUsado(int id);
    Usuario? Usuario(int usuarioId);
}

public class CodigoVerificacaoRepository : ICodigoVerificacaoRepository
{
    private readonly AppDbContext _db;

    public CodigoVerificacaoRepository(AppDbContext db) => _db = db;

    // um login novo invalida os codigos anteriores ainda abertos do mesmo usuario:
    // so o ultimo codigo enviado vale.
    public void Criar(CodigoVerificacao codigo)
    {
        var agora = DateTime.Now;
        _db.CodigosVerificacao
            .Where(c => c.UsuarioId == codigo.UsuarioId && c.UsadoEm == null && c.ExpiraEm > agora)
            .ExecuteUpdate(s => s.SetProperty(c => c.ExpiraEm, agora));
        _db.CodigosVerificacao.Add(codigo);
        _db.SaveChanges();
    }

    public CodigoVerificacao? BuscarPorId(int id)
        => _db.CodigosVerificacao.AsNoTracking().FirstOrDefault(c => c.Id == id);

    // conta a tentativa antes de conferir o codigo, num update so:
    // update ... set tentativas = tentativas + 1 where id = @id and tentativas < 5 and usado_em is null
    // dois pedidos ao mesmo tempo nao conseguem passar das 5 tentativas.
    public bool RegistrarTentativa(int id, int maximo)
        => _db.CodigosVerificacao
            .Where(c => c.Id == id && c.Tentativas < maximo && c.UsadoEm == null)
            .ExecuteUpdate(s => s.SetProperty(c => c.Tentativas, c => c.Tentativas + 1)) == 1;

    // uso unico: so o primeiro pedido com o codigo certo consegue marcar (os outros recebem 0 linhas)
    public bool MarcarUsado(int id)
        => _db.CodigosVerificacao
            .Where(c => c.Id == id && c.UsadoEm == null)
            .ExecuteUpdate(s => s.SetProperty(c => c.UsadoEm, DateTime.Now)) == 1;

    public Usuario? Usuario(int usuarioId)
        => _db.Usuarios.AsNoTracking().FirstOrDefault(u => u.Id == usuarioId && u.Ativo);
}
