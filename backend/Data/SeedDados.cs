namespace Minhaapi.Data;

// Dados iniciais para o sistema funcionar numa máquina nova.
// Roda só em Development (ver Program.cs) e é idempotente:
// antes de inserir, confere se o dado já existe, então rodar de novo não duplica nada.
public static class SeedDados
{
    // Senha de TESTE, documentada no README. Não é segredo: só existe no banco local de desenvolvimento.
    public const string EmailAdmin = "admin@churrascaria.com";
    public const string SenhaTeste = "123456";

    public static void Executar(AppDbContext db, ILogger logger)
    {
        if (!db.Usuarios.Any(u => u.Email == EmailAdmin))
        {
            db.Usuarios.Add(new Usuario
            {
                Nome = "Administrador",
                Email = EmailAdmin,
                // Nunca gravamos a senha pura: só o hash BCrypt.
                SenhaHash = BCrypt.Net.BCrypt.HashPassword(SenhaTeste),
                Ativo = true
            });
            db.SaveChanges();
            logger.LogInformation("Seed: usuário {Email} criado.", EmailAdmin);
        }
    }
}
