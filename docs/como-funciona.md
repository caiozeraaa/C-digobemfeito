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

---

## Login e perfis

### Os dois perfis

| Perfil | O que faz | Telas |
|---|---|---|
| **Administrador** (o dono) | configura, autoriza e acompanha | Painel, Atendimento, Vendas, Clientes, Produtos |
| **Caixa** | opera o atendimento | Atendimento, Vendas, Clientes |

A antiga tabela `funcionario` foi **absorvida** por `usuarios`: quem usa o sistema é um usuário com um `perfil` (`Administrador` ou `Caixa`). O e-mail é único (índice `ux_usuarios_email`).

### Caminho do login

```
LoginPage → authService.login → POST /api/auth/login        (anônimo: [AllowAnonymous])
  → AuthController → AuthService.Login
      1. UsuarioRepository.BuscarPorEmail (EF Core: _db.Usuarios.FirstOrDefault(...))
      2. BCrypt.Verify(senha, senha_hash)
      3. GerarToken: claims id, nome, e-mail e ROLE = perfil
  ← { token, id, nome, email, perfil }
Front: AuthContext guarda o usuário → vai para /painel (Administrador) ou /atendimento (Caixa)
```

### Como a autorização funciona (3 camadas)

1. **Toda rota exige login.** No `Program.cs`, a `FallbackPolicy` exige usuário autenticado em todas as rotas, mesmo se alguém esquecer o `[Authorize]`. Só o login tem `[AllowAnonymous]`.
2. **Rotas do dono exigem o perfil.** `[Authorize(Roles = Perfis.Administrador)]` no Dashboard e no cadastro/edição de produtos. O ASP.NET lê a claim `role` do token: sem token → **401**; Caixa numa rota de Administrador → **403**.
3. **O front esconde o que o perfil não usa.** O menu mostra só os itens do perfil, e o `ProtectedRoute` com `perfis={['Administrador']}` mostra "Acesso negado". Isso é só conforto: a segurança de verdade é a do backend.

### Perguntas prováveis do professor

1. **"Qual a diferença entre 401 e 403?"** 401 = não sei quem você é (sem token ou token inválido/expirado). 403 = sei quem você é, mas seu perfil não pode fazer isso.
2. **"Se o Caixa mexer no front e mostrar o menu de Produtos, ele consegue cadastrar?"** Não. O front só esconde; o backend confere a role dentro do token assinado e devolve 403. O Caixa não consegue trocar o perfil do token sem invalidar a assinatura.
3. **"Onde o perfil entra no token?"** No `AuthService.GerarToken`, como a claim `ClaimTypes.Role`. É essa claim que o `[Authorize(Roles = ...)]` confere.
4. **"Por que os perfis estão numa classe `Perfis` e não escritos direto?"** Para não espalhar texto solto: um erro de digitação em `"Administrador"` viraria uma falha de segurança silenciosa. Com a constante, o compilador acusa o erro.
5. **"Para que serve a FallbackPolicy?"** É uma rede de segurança: qualquer rota nova nasce protegida. Para abrir uma rota é preciso escrever `[AllowAnonymous]` de propósito.

---

## Produtos e clientes

### Produtos: uma tabela, três categorias

| Categoria | Campos próprios | Exemplo |
|---|---|---|
| `Refeicao` | `proteinas_incluidas` | Refeição no local (R$ 20, 3 proteínas), Marmita (R$ 21, 3 proteínas) |
| `Proteina` | nenhum | **Proteína extra** (R$ 5), a única ativa da categoria |
| `Bebida` | `estoque` e `estoque_minimo` | Refrigerante lata (48 em estoque, mínimo 12) |

O `ProdutoService.PreencherEValidar` confere os campos de cada categoria e **zera os que não pertencem a ela**. Uma bebida nunca fica com "proteínas incluídas", nem uma refeição com estoque.

Regra importante: **só pode haver um produto ativo na categoria Proteína.** É assim que a venda vai achar a "Proteína extra" sem depender do nome escrito. Criar ou reativar uma segunda proteína dá 400.

### Caminho de "salvar produto com foto"

```
ModalProduto (front) → Salvar
  1. POST /api/produtos  ou  PUT /api/produtos/{id}     (JSON: nome, categoria, preço...)
       → [Authorize(Roles = Administrador)] → ProdutoService.Criar/Atualizar → ProdutoRepository (EF)
  2. se escolheu foto: POST /api/produtos/{id}/foto       (multipart, campo "arquivo")
       → FotoService.SalvarAsync: confere extensão (jpg, jpeg, png, webp) e tamanho (5 MB),
         grava em backend/uploads/produtos/<GUID>.png
       → grava o nome do arquivo na coluna produtos.foto e apaga a foto antiga
  ← o JSON do produto traz "fotoUrl": "/uploads/produtos/<GUID>.png"
O <img> busca a foto direto: http://localhost:5085/uploads/produtos/<GUID>.png (UseStaticFiles)
```

### Clientes

- Obrigatórios: **nome e telefone** (10 ou 11 dígitos). E-mail, CPF e endereço são opcionais.
- Telefone, CPF e CEP são guardados **só com os dígitos**. A máscara `(11) 98888-1234` é aplicada na tela (`utils/mascaras.ts`).
- A busca é feita **no servidor**: `GET /api/clientes?busca=...` procura em nome, e-mail, telefone e CPF. O front espera 350 ms sem digitação antes de pedir (debounce).
- Caixa e Administrador usam a tela de clientes. A de produtos é só do Administrador.

### Nada é excluído

Não existe `DELETE` de produto nem de cliente. Existe `PATCH /api/produtos/{id}/ativo` e `PATCH /api/clientes/{id}/ativo`, com `{ "ativo": false }`. Um produto desativado some do atendimento, mas continua nas vendas antigas.

### Configurações

A tabela `configuracoes` tem uma linha só: `ficha_obrigatoria` e `vender_sem_estoque`, as duas falsas por padrão. `GET /api/configuracoes` está aberto a qualquer usuário logado. `PUT` é só do Administrador.

### Perguntas prováveis do professor

1. **"Por que não dá para excluir um produto?"** Porque ele pode estar em vendas antigas. Apagar quebraria o histórico, ou o banco recusaria pela chave estrangeira. Por isso ele é desativado: sai do atendimento e continua no histórico.
2. **"Onde fica a foto? No banco?"** Não. O arquivo fica na pasta `backend/uploads/produtos`, fora do Git, e o banco guarda só o nome do arquivo. O navegador busca a foto por URL. Guardar a imagem em base64 no banco deixaria cada listagem pesada.
3. **"E se mandarem um arquivo .exe como foto?"** O `FotoService` só aceita jpg, jpeg, png e webp até 5 MB e salva com um nome aleatório (GUID). O nome enviado pelo usuário nunca vira caminho no disco. O front também confere, mas isso é só para avisar antes; a regra que vale é a do servidor.
4. **"Por que o telefone é guardado sem máscara?"** Para a busca e a comparação funcionarem: "11988881234" acha o cliente digitado de qualquer jeito. A máscara é coisa da tela.
5. **"Como a venda vai saber qual é a proteína extra?"** Ela é o único produto ativo da categoria `Proteina`, e o `ProdutoService` garante isso. Não dependemos do nome "Proteína extra", que o dono poderia mudar.
