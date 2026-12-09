# Guia de estudo: como explicar o Sabor e Brasa

Este guia é para a apresentação de 16/12/2026. O objetivo é você conseguir explicar **qualquer parte** do sistema com as suas palavras e abrir o arquivo certo na revisão de código ao vivo.

- **Este guia:** a visão geral e os conceitos que valem para o sistema inteiro.
- **`docs/como-funciona.md`:** cada funcionalidade em detalhe (caminho da requisição, regras e perguntas prováveis com respostas).
- **`docs/roteiro-demo.md`:** o passo a passo da demonstração.

---

## 1. O sistema em um minuto (para abrir a apresentação)

> "O Sabor e Brasa é o sistema de uma churrascaria self-service que cobra por refeição e por proteína. O caixa abre um atendimento, lança a refeição dizendo quantas proteínas o cliente pegou, e o sistema calcula as extras. Lança as bebidas, apresenta a conta e recebe. O dono acompanha tudo num painel que atualiza ao vivo, autoriza com a senha dele os cancelamentos e estornos, e confere o caixa no fim do dia num fechamento cego. O backend é .NET 8 com MySQL; o frontend é React com TypeScript."

**Requisitos obrigatórios e onde estão:**

| Requisito | Onde está no sistema |
|---|---|
| 1. Login com JWT e rotas protegidas | `AuthController` + `Auth.Service.cs`; `FallbackPolicy` no `Program.cs`; `ProtectedRoute.tsx` no front |
| 2. CRUD de clientes | Tela Clientes → `ClienteController` → `ClienteService` → `ClienteRepository` |
| 3. CRUD de produtos + upload de imagem | Tela Produtos → `ProdutoController` (inclui o upload da foto) → `ProdutoService` / `FotoService` |
| 4. Vendas com clientes e produtos | Tela Atendimento (registrar) e tela Vendas (listar) → `VendaController` → `VendaService` |
| 5. Dashboard com dados reais | Tela Painel → `PainelController` → `PainelService` (soma e agrupa) → `PainelRepository` (busca as vendas do período) |
| 6. Banco MySQL completo | 11 tabelas criadas pelas migrations (`Minhapi/Migrations`), com chaves estrangeiras e índices, mais a tabela de controle das migrations |

**Extras:** CSV (médio), e-mail na venda (médio), SignalR (difícil) e 2FA por e-mail (difícil). Além disso há a operação de caixa e estoque, que é regra do negócio e não extra do curso.

---

## 2. Arquitetura: o mapa do código

```
Navegador (React, porta 5173)
   │  HTTP + JSON, com "Authorization: Bearer <token>"
   ▼
API .NET 8 (porta 5085)
   Controller  → recebe o pedido, chama o service, traduz erro em código HTTP
   Service     → regras de negócio (cálculos, validações, transações)
   Repository  → consultas ao banco com Entity Framework Core
   ▼
MySQL 8 (porta 3306), banco "churrascaria"
```

### Backend (`Minhapi/`)

| Pasta | O que tem | Exemplo para abrir |
|---|---|---|
| `Controllers/` | Rotas HTTP. Cada método é um endpoint | `Venda.cs`: `POST api/vendas/{id}/pagar` |
| `Services/` | Regras de negócio | `VendaService.cs`: `AdicionarRefeicao`, `Pagar`, `Cancelar`, `Estornar` |
| `Repositories/` | Acesso ao banco | `ProdutoRepository.cs`: `BaixarEstoque` |
| `Models/` | Entidades (viram tabelas) e DTOs (o que entra e sai da API) | `Venda.cs`, `VendaDtos.cs` |
| `Data/` | `AppDbContext` (mapeamento das tabelas) e o seed | `SeedDados.cs`, `SeedHistorico.cs` |
| `Migrations/` | O histórico de mudanças do banco | `InitialCreate`, `OperacaoCaixaEstoque`, `CodigosVerificacao2FA`... |
| `Hubs/` | SignalR | `PainelHub.cs` |
| `Program.cs` | Configuração: injeção de dependência, banco, CORS, JWT, SignalR, arquivos de foto | |

### Frontend (`Frontend/frontend/src/`)

| Pasta | O que tem |
|---|---|
| `pages/` | Uma tela por arquivo: `LoginPage`, `AtendimentoPage`, `VendasPage`, `PainelPage`, `CaixaPage`... |
| `components/` | Pedaços das telas: modais, listas, gráficos, menu lateral |
| `services/` | Chamadas à API (uma por recurso). `api.ts` é o axios configurado |
| `context/` | Estado global: `AuthContext` (usuário logado) e `ToastContext` (avisos) |
| `hooks/` | `usePainelTempoReal` (a conexão SignalR) |
| `types/` | Os formatos dos dados (espelham os DTOs da API) |
| `utils/` | Formatação de moeda e data, máscaras, mensagens de erro |
| `styles/` | CSS por tela, com o tema do protótipo em `tema.css` |

---

## 3. Conceitos que você precisa saber explicar

Cada conceito tem uma explicação curta e o arquivo onde ele aparece. Leia o arquivo junto.

### Backend

**Injeção de dependência.** O `Program.cs` registra "quando alguém pedir `IVendaService`, entregue um `VendaService`" (`AddScoped`). O controller recebe o service pelo construtor e não cria nada com `new`. *Por quê:* cada camada depende de uma interface, então dá para trocar a implementação sem mexer em quem usa. Exemplo real: `IEmailService` tem duas implementações, Log e Smtp, escolhidas pela configuração.
*Scoped* = uma instância por requisição. É o certo para o `DbContext`.

**Controller → Service → Repository.** O controller não tem regra; o service não escreve SQL; o repository não decide nada.
Exemplo: `VendaController.Pagar` chama `VendaService.Pagar`, que confere o status, calcula o troco e chama `_vendas.Salvar()`.

**Erros viram códigos HTTP.** O service lança exceções com significado, e o controller traduz:
- `ArgumentException` → 400 (dado inválido);
- `KeyNotFoundException` → 404;
- `RegraDeNegocioException` → 409 (o estado atual não permite);
- `AutorizacaoNegadaException` → 403.

As regras de negócio nunca respondem 401: o front entende 401 como "sessão caiu" e faz logout. O 401 fica só para o que a própria autenticação recusa (sem token, token vencido ou senha errada no login). Ver `Models/Excecoes.cs`.

**DTO.** A classe que define o que entra e o que sai da API (`PagarRequest`, `VendaResponse`), separada da entidade do banco. *Por quê:* o navegador não pode mandar o total nem o troco, então o `PagarRequest` nem tem esses campos.

**Entity Framework Core e migrations.** As tabelas são escritas como classes C# (`Models/`), e o mapeamento (nome de tabela e coluna, índices, chaves estrangeiras) fica em `Data/AppDbContext.cs`. `dotnet ef migrations add Nome` gera a migration, e `db.Database.Migrate()` (no `Program.cs`) aplica as que faltam ao iniciar. A tabela `__EFMigrationsHistory` guarda quais já rodaram.

**Seed.** `Data/SeedDados.cs` cadastra usuários, produtos com foto e clientes, **conferindo antes se já existem** (não duplica). `SeedHistorico.cs` cria 30 dias de vendas e caixas, só num banco sem vendas, para o painel ter dados reais.

**Senha com BCrypt.** O banco guarda só o hash (`senha_hash`). No login, `BCrypt.Verify(senhaDigitada, hash)`. O hash tem "sal": duas senhas iguais geram hashes diferentes. Ver `Services/Auth.Service.cs`.

**JWT.** Depois da senha certa, a API gera um token assinado com a chave secreta (HMAC-SHA256) contendo o id, o nome, o e-mail e o **perfil** (claim `Role`), com validade. O front manda o token em toda requisição, e a API confere a assinatura e a validade (`AddJwtBearer` no `Program.cs`). *Assinado ≠ criptografado:* qualquer um lê o conteúdo, mas ninguém consegue alterar sem a chave.

**Autorização por perfil.**
- `[Authorize(Roles = Perfis.Administrador)]` nas rotas do dono.
- A `FallbackPolicy` exige login em **toda** rota que não tenha `[AllowAnonymous]`; só o login e a verificação do código são abertos.

O front esconde menus, mas isso é só conforto: a proteção é a API (403).

**Autorização do Administrador no balcão.** Remover item depois do "Receber", cancelar com itens, estornar e sangria acima do limite exigem o e-mail e a senha do dono **na mesma requisição** da ação. `AutorizacaoService.ValidarAdministrador` confere, e a ação registra quem pediu e quem autorizou.

**Transações e travas.** Toda mudança numa venda roda em `BeginTransaction`, começando com `SELECT ... FOR UPDATE` na linha da venda (`VendaRepository`). Assim, dois cliques ao mesmo tempo no mesmo atendimento acontecem um depois do outro. O caixa usa o mesmo truque (`CaixaRepository.TravarAberto`).

**UPDATE atômico do estoque.** `ProdutoRepository.BaixarEstoque` roda `UPDATE produtos SET estoque = estoque - q WHERE id = @id AND estoque >= q`. Se voltar 0 linhas, não havia estoque. Dois caixas não conseguem vender a última lata ao mesmo tempo, porque o banco decide numa operação só. O 2FA usa a mesma ideia para contar as tentativas.

**Nada é apagado.**
- Venda cancelada vira status `Cancelada`.
- Estorno é um registro novo na tabela `estornos`.
- Item removido fica marcado (`removido`, com quem e quando).
- Produto e cliente com histórico são desativados.

*Por quê:* auditoria. As "Perdas de hoje" só existem porque os registros continuam lá.

**Cópia do preço no item.** `itens_venda` guarda o nome e o preço **da época**. Se o preço do refrigerante mudar amanhã, as vendas antigas continuam com o valor que foi cobrado.

### Frontend

**Componentes e estado.** Cada tela é uma função React. `useState` guarda o que muda na tela (a lista, o modal aberto, o erro). `useEffect` busca os dados na API quando a tela abre ou quando algo muda (o padrão `recarregar` + `setRecarregar(n => n + 1)` aparece em várias telas).

**Context.** `AuthContext` guarda o usuário logado (também no `localStorage`, para sobreviver ao F5) e expõe `login`, `logout` e `isAdmin`. `ToastContext` mostra os avisos do canto da tela.

**axios e interceptors** (`services/api.ts):
- **Requisição:** antes de cada chamada, põe `Authorization: Bearer <token>`.
- **Resposta:** se a API responder 401 (token vencido), apaga o login e volta para a tela de login.

**Rotas.** `App.tsx` define as rotas com React Router. `ProtectedRoute` manda para o login quem não está logado e mostra "Acesso negado" para o perfil errado.

**TypeScript.** Os `types/` descrevem o formato que a API devolve. Se o backend mudar um campo, o `npm run build` acusa os lugares que quebraram.

**Formulários e validação.** As telas validam antes de enviar (campo obrigatório, número válido) só para dar retorno rápido. A API valida de novo, e é a validação dela que vale.

### Extras

| Extra | Ideia central | Arquivo principal |
|---|---|---|
| CSV | O arquivo é gerado na API (`;`, vírgula decimal, BOM UTF-8 para o Excel, proteção contra fórmula) e o front baixa como arquivo | `Services/ExportacaoService.cs`, `services/arquivoService.ts` |
| SignalR | Conexão aberta (WebSocket) entre a API e o painel. Depois do `Commit` de uma venda, a API avisa e o painel busca os números de novo | `Hubs/PainelHub.cs`, `Services/NotificacaoService.cs`, `hooks/usePainelTempoReal.ts` |
| E-mail na venda | O comprovante entra numa **fila** (`Channel`), e um `BackgroundService` envia depois. A venda nunca espera o Gmail nem falha por causa dele | `Services/FilaDeEmails.cs`, `EmailVendaService.cs`, `EmailService.cs` |
| 2FA | O login do dono devolve um desafio sem token. O código de 6 dígitos vai por e-mail e fica no banco só como hash, valendo 10 min, com 5 tentativas e uso único | `Services/Auth.Service.cs`, `Repositories/CodigoVerificacaoRepository.cs` |
| Caixa | Um caixa aberto por vez (índice único no banco). Fechamento cego: o operador nunca recebe o esperado antes de informar o contado | `Services/CaixaService.cs`, `pages/CaixaPage.tsx` |

---

## 4. Revisão de código ao vivo: 5 trechos para ensaiar

Abra cada um e explique em voz alta, em até 1 minuto. São os mais prováveis de serem pedidos.

1. **`VendaService.AdicionarRefeicao`** (`Minhapi/Services/VendaService.cs`)
   - `extras = Math.Max(0, req.Proteinas - refeicao.ProteinasIncluidas)`: a regra das proteínas.
   - A refeição e a "Proteína extra" entram na mesma transação, ligadas por `ItemPaiId`.
2. **`VendaService.Pagar`**
   - O total é somado dos itens no banco, não vem do navegador.
   - Em dinheiro, confere `recebido >= total` e calcula `Troco = recebido - total`.
   - Depois do `Commit`: avisa o painel (SignalR) e põe o comprovante na fila de e-mail.
3. **`ProdutoRepository.BaixarEstoque`** (`Minhapi/Repositories/ProdutoRepository.cs`)
   - O `ExecuteUpdate` com `Where(p => p.Estoque >= quantidade)` é o UPDATE atômico.
   - O retorno `linhasAfetadas == 1` diz se deu certo.
4. **`AuthService.Login` e `GerarToken`** (`Minhapi/Services/Auth.Service.cs`)
   - BCrypt, o perfil como claim `Role`, a validade.
   - O desvio do Administrador para o 2FA.
5. **`services/api.ts`** (front)
   - Os dois interceptors: o token entrando em toda requisição e o tratamento do 401.

Se pedirem **o banco**: abra `Data/AppDbContext.cs` e mostre um mapeamento (nome de coluna, índice único, chave estrangeira). Depois abra uma migration e mostre o `CreateTable` correspondente.

---

## 5. Perguntas gerais (as específicas estão no `como-funciona.md`)

1. **"Por que separar em Controller, Service e Repository?"** Cada camada tem um motivo para mudar. Se trocar o banco, mexo nos repositories; se mudar uma regra de preço, mexo no service; o controller só traduz HTTP. Também fica mais fácil achar as coisas: regra de venda está no `VendaService`.
2. **"Por que o cálculo é no servidor e não no React?"** Porque o navegador é do usuário: qualquer um pode abrir o DevTools e mandar "total = 1 real". O front manda só identificadores e quantidades. Preço, total e troco saem do banco e do service.
3. **"Qual a diferença entre 401 e 403?"** 401 é "não sei quem você é" (sem token ou token inválido). 403 é "sei quem você é, mas você não pode" (o Caixa tentando abrir o painel, ou a senha do Administrador errada numa autorização).
4. **"O que acontece se dois caixas venderem a última lata ao mesmo tempo?"** O estoque baixa com um UPDATE que só acontece se `estoque >= quantidade`. O banco executa um de cada vez: o primeiro baixa, o segundo recebe 0 linhas afetadas e a API responde "sem estoque".
5. **"Como você adicionaria um campo novo, por exemplo 'data de nascimento' no cliente?"**
   1. A propriedade na classe `Cliente`.
   2. O mapeamento da coluna no `AppDbContext`.
   3. `dotnet ef migrations add DataNascimentoCliente`.
   4. O campo nos DTOs de pedido e de resposta.
   5. A validação no `ClienteService`.
   6. O campo no `types/Cliente.ts` e no `ModalCliente.tsx`.

   Ao subir a API, a migration é aplicada sozinha.
6. **"Onde ficam as senhas e chaves?"** No `appsettings.Development.json`, que está no `.gitignore`. O repositório só tem o `appsettings.Example.json`, com os campos sem valor. As senhas dos usuários ficam no banco como hash BCrypt.
7. **"O que é async/await e onde você usou?"** É para não travar uma thread enquanto espera algo lento (rede, disco). Usamos no upload da foto (`SalvarAsync`), no envio de e-mail e no login com 2FA. No front, toda chamada à API é `await`.
8. **"Por que MySQL com Pomelo?"** O Pomelo é o provedor do Entity Framework para MySQL mais usado. Fixamos a versão do servidor (8.0.41) no `Program.cs` para não precisar abrir uma conexão só para detectá-la.
9. **"Como o painel sabe que houve uma venda sem recarregar?"** O painel abre uma conexão SignalR (WebSocket) com a API. Depois de gravar a venda, o `VendaService` chama o `NotificacaoService`, que manda o evento "PainelAtualizado" para os administradores conectados, e o painel busca os números de novo.
10. **"O painel agrupa no SQL?"** Não. O `PainelRepository` busca as vendas e os itens do período, e o `PainelService` soma e agrupa com LINQ em memória (`GroupBy`, `Sum`). Com cerca de 1.100 vendas por mês isso é instantâneo, e o código fica mais fácil de ler. Se o volume crescer, basta fazer o `GroupBy` antes do `ToList()`: o EF transforma em `GROUP BY` no MySQL.
11. **"Se o professor apagar o banco agora, quanto tempo para voltar?"** Um comando: subir a API (`dotnet run`). As migrations recriam as tabelas e o seed recria os dados. Ou restaurar o dump de `docs/banco` com o comando do README.

---

## 6. Glossário rápido

| Termo | Em uma frase |
|---|---|
| Endpoint | Um endereço da API com um método HTTP, como `POST /api/vendas/5/pagar` |
| DTO | Classe que define os dados que entram ou saem da API |
| Migration | Arquivo que descreve uma mudança no banco e é aplicado uma vez só |
| Seed | Dados iniciais cadastrados automaticamente |
| Hash | Resultado de uma função de mão única: dá para conferir, não para voltar ao original |
| JWT | Token assinado que prova quem é o usuário e qual o perfil |
| Claim | Uma informação dentro do token (id, nome, perfil) |
| CORS | Regra do navegador que só deixa o front da porta 5173 chamar a API |
| Transação | Conjunto de mudanças no banco que acontece inteiro ou não acontece |
| `FOR UPDATE` | Trava a linha lida até o fim da transação |
| WebSocket | Conexão que fica aberta para o servidor mandar mensagens sem o navegador pedir |
| Fechamento cego | O operador conta o caixa sem saber quanto deveria ter |
| Sangria / Suprimento | Retirada de dinheiro da gaveta / reforço de troco |

---

## 7. Plano de estudo até a apresentação

| Dia | O que fazer |
|---|---|
| 10/12 | Ler as seções 1 a 3 deste guia com o código aberto ao lado. Rodar o sistema e fazer uma venda inteira |
| 11/12 | `como-funciona.md`: Fase 0, Login e perfis, Produtos e clientes, Atendimento (backend e telas). Responder as perguntas em voz alta, sem olhar |
| 12/12 | `como-funciona.md`: Painel, CSV, SignalR, E-mail, Caixa e estoque, 2FA |
| 13/12 | Ensaiar os 5 trechos da seção 4 (cronometrar: 1 minuto cada). Montar os slides |
| 14/12 | Ensaiar o `roteiro-demo.md` inteiro duas vezes. Testar o e-mail na rede da faculdade, se possível |
| 15/12 | Véspera: checklist da seção 1 do roteiro, ensaio final, descanso |

**Dica:** se travar numa pergunta, diga onde a resposta está no código ("isso fica no `VendaService`, deixa eu abrir") e abra o arquivo. Mostrar que você sabe **onde** está vale tanto quanto lembrar de cabeça.
