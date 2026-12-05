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

    // Um login novo invalida os códigos anteriores ainda abertos do mesmo usuário:
    // só o último código enviado vale.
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

    // Conta a tentativa ANTES de conferir o código, num UPDATE só:
    // UPDATE ... SET tentativas = tentativas + 1 WHERE id = @id AND tentativas < 5 AND usado_em IS NULL
    // Dois pedidos ao mesmo tempo não conseguem passar das 5 tentativas.
    public bool RegistrarTentativa(int id, int maximo)
        => _db.CodigosVerificacao
            .Where(c => c.Id == id && c.Tentativas < maximo && c.UsadoEm == null)
            .ExecuteUpdate(s => s.SetProperty(c => c.Tentativas, c => c.Tentativas + 1)) == 1;

    // Uso único: só o primeiro pedido com o código certo consegue marcar (os outros recebem 0 linhas)
    public bool MarcarUsado(int id)
        => _db.CodigosVerificacao
            .Where(c => c.Id == id && c.UsadoEm == null)
            .ExecuteUpdate(s => s.SetProperty(c => c.UsadoEm, DateTime.Now)) == 1;

    public Usuario? Usuario(int usuarioId)
        => _db.Usuarios.AsNoTracking().FirstOrDefault(u => u.Id == usuarioId && u.Ativo);
}
