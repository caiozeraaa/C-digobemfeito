using Minhaapi.models;

namespace Minhaapi.Data;

// Dados iniciais para o sistema funcionar numa máquina nova.
// Roda só em Development (ver Program.cs) e é idempotente:
// antes de inserir, confere se o dado já existe, então rodar de novo não duplica nada.
public static class SeedDados
{
    // Senha de TESTE, documentada no README. Não é segredo: só existe no banco local de desenvolvimento.
    public const string SenhaTeste = "123456";

    public static void Executar(AppDbContext db, ILogger logger)
    {
        GarantirUsuario(db, logger, "Ana Souza", "admin@churrascaria.com", Perfis.Administrador);
        GarantirUsuario(db, logger, "Bruno Lima", "caixa@churrascaria.com", Perfis.Caixa);
    }

    // Cria o usuário de teste se ele não existir.
    // Se já existir com outro perfil (bancos criados antes da coluna perfil), corrige o perfil.
    private static void GarantirUsuario(AppDbContext db, ILogger logger, string nome, string email, string perfil)
    {
        var usuario = db.Usuarios.FirstOrDefault(u => u.Email == email);
        if (usuario == null)
        {
            db.Usuarios.Add(new Usuario
            {
                Nome = nome,
                Email = email,
                // Nunca gravamos a senha pura: só o hash BCrypt.
                SenhaHash = BCrypt.Net.BCrypt.HashPassword(SenhaTeste),
                Perfil = perfil,
                Ativo = true
            });
            logger.LogInformation("Seed: usuário {Email} criado.", email);
        }
        else if (usuario.Perfil != perfil)
        {
            usuario.Perfil = perfil;
            logger.LogInformation("Seed: perfil de {Email} ajustado para {Perfil}.", email, perfil);
        }
        db.SaveChanges();
    }
}
