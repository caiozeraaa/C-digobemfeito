# Como o sistema funciona

Este documento explica cada parte do sistema e cresce a cada fase.
Em cada seção há o caminho da requisição, as regras e as perguntas que o professor provavelmente fará.

---

## Fase 0: estrutura, banco e login

### Como o projeto está organizado

```
frontend (React)  ──HTTP + JSON──►  backend (.NET)  ──EF Core──►  MySQL 8
  porta 5173                          porta 5085                  porta 3306
```

O backend segue **Controller → Service → Repository**:
- o **Controller** recebe o pedido HTTP e devolve a resposta (200, 401…);
- o **Service** aplica as regras de negócio;
- o **Repository** conversa com o banco.

### Como o banco nasce

1. As tabelas são descritas em C# (as classes em `Models/` e o mapeamento em `Data/AppDbContext.cs`).
2. A **migration** `InitialCreate` (em `backend/Migrations`) é o "roteiro" que transforma esse modelo em `CREATE TABLE`. Ela foi gerada com `dotnet ef migrations add InitialCreate`.
3. Ao iniciar em Development, o `Program.cs` chama `db.Database.Migrate()`. O comando:
   - cria o banco `churrascaria`, se ele não existir;
   - aplica só as migrations que ainda não rodaram, que ficam anotadas na tabela `__EFMigrationsHistory`.
4. Em seguida roda o **seed** (`Data/SeedDados.cs`), que cadastra o Administrador **só se ele ainda não existir**. Por isso reiniciar a API não duplica nada.

### Caminho do login

```
LoginPage (front)
  → POST /api/auth/login { email, senha }        (services/authService.ts → api.ts)
  → AuthController.Login                          (Controllers/AuthController.cs)
  → AuthService.Login                             (Services/Auth.Service.cs)
      1. UsuarioRepository.BuscarPorEmail → SELECT na tabela usuarios
      2. BCrypt.Verify(senha digitada, senha_hash do banco)
      3. GerarToken → JWT assinado com a chave do appsettings.Development.json
  ← 200 { token, nome, email }   ou   401 "Credenciais inválidas."
```

Depois do login, o front guarda o token e o interceptor do `api.ts` o envia em toda requisição, no cabeçalho `Authorization: Bearer ...`.

### Decisões desta fase

| Decisão | Por quê |
|---|---|
| Segredos no `appsettings.Development.json`, fora do Git; o `appsettings.Example.json` mostra os campos | O repositório é público. Uma senha publicada no GitHub fica no histórico mesmo depois de apagada. |
| Versão do MySQL **fixa** no `Program.cs` (`new MySqlServerVersion(new Version(8, 0, 41))`) | O `AutoDetect` abria uma conexão só para descobrir a versão, então nem as migrations eram geradas com o banco desligado. |
| A API só sobe com uma chave JWT de 32 caracteres ou mais | O algoritmo HMAC-SHA256 exige no mínimo 256 bits. Falhar na inicialização dá uma mensagem clara, em vez de um erro só na hora do login. |
| Token vale 8 horas em Development (`Jwt:ExpiresInMinutes = 480`) | Assim o token não expira no meio da apresentação. |
| Origem do CORS vem da configuração (`Cors:OrigemFrontend`) e o Vite usa `strictPort` na 5173 | O CORS libera exatamente uma origem. Se o Vite pulasse para a 5174, o navegador bloquearia tudo. |
| Usuário próprio do MySQL (`churrascaria`) em vez do `root` | Menor privilégio: o sistema só enxerga o próprio banco. |

### Perguntas prováveis do professor

1. **"Onde fica a senha do banco?"** No `appsettings.Development.json`, que está no `.gitignore`. No Git só vai o `appsettings.Example.json`, com os campos vazios.
2. **"O que é uma migration?"** É um arquivo C# que descreve uma mudança no banco (criar tabela, coluna, índice). O EF guarda na tabela `__EFMigrationsHistory` quais já rodaram, então cada uma roda uma vez só.
3. **"Por que a senha não aparece no banco?"** Gravamos só o **hash BCrypt**. No login, o `BCrypt.Verify` compara a senha digitada com o hash. Nem quem tem acesso ao banco descobre a senha.
4. **"O que vai dentro do token?"** O id, o nome e o e-mail do usuário, mais emissor, público e validade. O token é **assinado**: se alguém alterar o conteúdo, a assinatura não bate e a API recusa.
5. **"E se rodar a API duas vezes, o seed duplica o Administrador?"** Não. Antes de inserir, o seed confere se o e-mail já existe.
