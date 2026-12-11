# Como o sistema funciona

Este documento explica cada parte do sistema e cresce a cada fase.
Em cada seção há o caminho da requisição, as regras e as perguntas que o professor provavelmente fará.

As seções seguem a ordem em que o sistema foi construído. Uma seção antiga pode descrever um passo que mudou depois: o login, por exemplo, ganhou o 2FA do Administrador na última seção. Para a visão geral, comece pelo `docs/guia-de-estudo.md`.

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
2. A **migration** `InitialCreate` (em `Minhapi/Migrations`) é o "roteiro" que transforma esse modelo em `CREATE TABLE`. Ela foi gerada com `dotnet ef migrations add InitialCreate`.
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
| **Administrador** (o dono) | configura, autoriza e acompanha | Painel, Atendimento, Caixa, Vendas, Clientes, Produtos, Estoque, Configurações |
| **Caixa** | opera o atendimento | Atendimento, Caixa, Vendas, Clientes |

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
         grava em Minhapi/uploads/produtos/<GUID>.png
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
2. **"Onde fica a foto? No banco?"** Não. O arquivo fica na pasta `Minhapi/uploads/produtos`, fora do Git, e o banco guarda só o nome do arquivo. O navegador busca a foto por URL. Guardar a imagem em base64 no banco deixaria cada listagem pesada.
3. **"E se mandarem um arquivo .exe como foto?"** O `FotoService` só aceita jpg, jpeg, png e webp até 5 MB e salva com um nome aleatório (GUID). O nome enviado pelo usuário nunca vira caminho no disco. O front também confere, mas isso é só para avisar antes; a regra que vale é a do servidor.
4. **"Por que o telefone é guardado sem máscara?"** Para a busca e a comparação funcionarem: "11988881234" acha o cliente digitado de qualquer jeito. A máscara é coisa da tela.
5. **"Como a venda vai saber qual é a proteína extra?"** Ela é o único produto ativo da categoria `Proteina`, e o `ProdutoService` garante isso. Não dependemos do nome "Proteína extra", que o dono poderia mudar.

---

## Atendimento (backend)

### As tabelas

| Tabela | Para quê |
|---|---|
| `vendas` | O atendimento: número do dia (`numero` + `data_operacional`, únicos juntos), ficha, cliente (vazio = Balcão), status, total, pagamento e os registros de "quem fez" (abriu, pagou, cancelou, autorizou). |
| `itens_venda` | Cada item lançado, com **cópia** do nome e do preço do produto. A proteína extra aponta para a refeição em `item_pai_id`. Item removido não é apagado: recebe `removido = 1`, quem removeu, quem autorizou, o motivo e se foi depois do "Receber". |
| `estornos` | Registro separado do estorno: valor, motivo, quem pediu, quem autorizou e se as bebidas voltaram ao estoque. O índice único em `venda_id` garante um estorno só por venda. |

### O ciclo do atendimento

```
Abrir ──► Aberta ──(Receber)──► Apresentada ──(Pagar)──► Paga ──(Estornar)──► Estornada
            ▲                        │
            └──────(Reabrir)─────────┘
Aberta ou Apresentada ──(Cancelar)──► Cancelada
```

| Rota (`/api/vendas`) | Regra principal |
|---|---|
| `POST /` | Abre com o próximo número do dia. A ficha é opcional, a não ser que `ficha_obrigatoria` esteja ligada, e não pode estar em outro atendimento aberto. |
| `POST /{id}/refeicoes` `{produtoId, proteinas}` | Só com status Aberta. `extras = max(0, proteínas − incluídas)`, que viram um item "Proteína extra" ligado à refeição. |
| `POST /{id}/bebidas` `{produtoId, quantidade}` | Só com status Aberta. Cada lançamento é uma linha. A baixa de estoque é atômica. |
| `POST /{id}/itens/{itemId}/remover` | Antes do 1º Receber é livre. Depois, exige Administrador e motivo. A refeição leva junto a proteína extra. A bebida volta ao estoque. |
| `PUT /{id}/cliente` | Vincula um cliente ativo, ou `null` para Balcão. |
| `POST /{id}/receber` | Aberta → Apresentada. Grava `apresentada_em` só na primeira vez. |
| `POST /{id}/reabrir` | Apresentada → Aberta, para lançar mais itens. `apresentada_em` continua lá. |
| `POST /{id}/pagar` `{formaPagamento, valorRecebido}` | Só com status Apresentada. Em dinheiro, `valorRecebido ≥ total`, e o troco é calculado no servidor. |
| `POST /{id}/cancelar` | Sem itens, é livre. Com itens, exige Administrador e motivo, e as bebidas voltam ao estoque. |
| `POST /{id}/estornar` | Só com status Paga, uma vez, com Administrador e motivo. `devolverEstoque` decide se as bebidas voltam. |
| `GET /?de=&ate=&status=&forma=&busca=` e `GET /?apenasAbertas=true` | Listas. A busca aceita número (`12` ou `#012`), ficha ou nome do cliente. |

### O exemplo da seção 4, passo a passo

Uma refeição no local com 4 proteínas e 2 refrigerantes lata, paga com R$ 50:

| Item | Conta feita no servidor | Subtotal |
|---|---|---|
| Refeição no local | 1 × R$ 20,00 (inclui 3 proteínas) | R$ 20,00 |
| Proteína extra (`item_pai_id` = refeição) | max(0, 4 − 3) = 1 × R$ 5,00 | R$ 5,00 |
| Refrigerante lata | 2 × R$ 6,00 | R$ 12,00 |
| **Total** | | **R$ 37,00** |
| Troco | 50,00 − 37,00 | **R$ 13,00** |

O navegador mandou só `produtoId`, `proteinas: 4`, `quantidade: 2` e `valorRecebido: 50`. Nenhum preço sai do navegador.

### Caminho de "lançar bebida"

```
POST /api/vendas/15/bebidas { produtoId: 4, quantidade: 2 }   (token do Caixa)
  → VendaController.AdicionarBebida: pega o id do usuário no TOKEN (nunca no corpo)
  → VendaService.AdicionarBebida
      1. BEGIN TRANSACTION
      2. SELECT id FROM vendas WHERE id = 15 FOR UPDATE   ← trava este atendimento
      3. confere: status Aberta? quantidade 1–50? produto é bebida ativa?
      4. UPDATE produtos SET estoque = estoque - 2 WHERE id = 4 AND estoque >= 2
         → 0 linhas afetadas = sem estoque → erro 409 e ROLLBACK
      5. INSERT itens_venda (cópia do nome e do preço) + recalcula vendas.total
      6. COMMIT
  ← 200 com o atendimento completo (itens, total, nomes de quem lançou)
```

### Erros e códigos HTTP

| Código | Quando | Exemplo |
|---|---|---|
| 400 | Dado inválido | "Informe o valor recebido em dinheiro." |
| 403 | E-mail ou senha do Administrador não conferem | "Autorização negada: e-mail ou senha do Administrador incorretos." |
| 404 | Não existe | "Atendimento não encontrado." |
| 409 | O pedido é válido, mas o estado atual não deixa | "Estoque insuficiente de Suco natural", "A conta já foi apresentada. Use Reabrir." |

O 403 de autorização **não desloga** o Caixa: o front só desloga no 401, que significa token inválido.

### Testado pela API (47 verificações)

O exemplo de R$ 37 com troco de R$ 13, cada código de erro acima, estorno duplicado, remoção antes e depois do Receber, a proteína extra saindo junto, cancelamento com e sem itens, o preço congelado no item, a ficha obrigatória e em uso, as buscas e **9 pedidos simultâneos disputando 6 sucos**: passaram exatamente 6, e o total do atendimento bateu.

### Perguntas prováveis do professor

1. **"Por que o front não manda o preço ou o total?"** Porque qualquer pessoa pode editar o que o navegador envia (pelo DevTools ou pelo Postman). Se o total viesse do front, dava para pagar R$ 1 por um rodízio. O servidor busca o preço no banco e faz todas as contas.
2. **"Para que serve a transação?"** Para a baixa de estoque e o item da venda acontecerem juntos ou não acontecerem. Se o INSERT do item falhar depois do UPDATE do estoque, o rollback devolve o estoque. Sem transação, sumiriam bebidas do estoque sem venda.
3. **"Dois caixas vendem a última lata ao mesmo tempo. O que acontece?"** O `UPDATE ... WHERE estoque >= 1` é um comando só, e o MySQL executa um de cada vez na mesma linha. O primeiro baixa para 0; o segundo não encontra `estoque >= 1`, afeta 0 linhas e recebe "estoque insuficiente". Ler o estoque no C#, comparar e depois gravar deixaria uma brecha entre a leitura e a gravação.
4. **"E o `SELECT ... FOR UPDATE`?"** Ele trava a linha do atendimento até o fim da transação. Nos testes, vários lançamentos simultâneos no mesmo atendimento faziam um total sobrescrever o outro. Com a trava, o segundo pedido espera o primeiro e já enxerga o item novo. A trava também impede pagar duas vezes com dois cliques.
5. **"Como você garante que só o Administrador autoriza?"** O e-mail e a senha vão no corpo da mesma requisição da ação. O `AutorizacaoService` busca o usuário, confere o perfil e verifica a senha com BCrypt antes de remover, cancelar ou estornar. Não existe uma rota "autorizar" separada que devolva um "ok" reaproveitável. Fica gravado quem pediu (o id do token) e quem autorizou.

---

## Atendimento e Vendas (telas)

### Como a tela de Atendimento conversa com a API

```
AtendimentoPage
  ├─ ao abrir: GET /vendas?apenasAbertas=true + GET /produtos?apenasAtivos=true + GET /configuracoes
  ├─ ListaAtendimentos (esquerda): os abertos; busca por nº (#012) ou ficha
  ├─ PainelConta (direita): o atendimento escolhido (GET /vendas/{id})
  │     refeição + contador de proteínas → POST /vendas/{id}/refeicoes
  │     cartão de bebida                 → POST /vendas/{id}/bebidas
  │     ✕ no item                        → ModalMotivo → POST /vendas/{id}/itens/{itemId}/remover
  │     Receber / Reabrir / Pagar / Cancelar
  └─ cada resposta traz o atendimento inteiro, já com o total recalculado → a tela só mostra
```

A tela **não calcula dinheiro**. Mostra duas prévias para o caixa conferir antes de confirmar: as proteínas extras no contador e o troco no modal de pagamento. O valor que vale é o que a API devolve.

### Atalhos de teclado

| Tecla | Faz |
|---|---|
| **F2** ou **F3** | Novo atendimento, com o campo da ficha já focado (Enter confirma) |
| **Enter** | Receber. Com a conta já apresentada, abre o pagamento. |
| **1** a **4** | Pagamento: Dinheiro, Pix, Débito, Crédito |
| **Esc** | Fecha a janela aberta |

Os atalhos ficam **desligados enquanto o usuário digita num campo** (`utils/teclado.ts`). Assim, digitar "1" no valor recebido não troca a forma de pagamento. Também ficam desligados com um modal aberto, porque cada modal cuida das próprias teclas.

Fluxo completo só pelo teclado: `F2` → ficha → `Enter` → (lança os itens) → `Enter` → `1` → `50` → `Enter`.

### Quando a tela pede a senha do Administrador

O `ModalMotivo` é o mesmo para remover, cancelar e estornar. A tela decide se pede a senha olhando o atendimento:
- **remover item:** só se `apresentadaEm` estiver preenchido, ou seja, depois do 1º Receber, mesmo que tenha sido reaberto;
- **cancelar:** só se houver item ativo;
- **estornar:** sempre.

A decisão da tela é só conforto. Se alguém burlar o front, a API recusa do mesmo jeito. Uma senha errada volta como **403** e aparece dentro do modal, sem deslogar o Caixa: o front só desloga no 401.

### Tela de Vendas

- Filtros: período (hoje, 7 dias, 30 dias ou personalizado), status, forma de pagamento e busca por número, ficha ou nome do cliente. Tudo é filtrado **no servidor**.
- Clicar numa linha (ou Enter/Espaço com ela focada) abre o painel lateral: itens (removidos aparecem riscados, com motivo e autorização), linha do tempo, pagamento e estorno.
- **Estornar venda** aparece nas vendas pagas para Caixa e Administrador (decisão P3). A opção "devolver as bebidas ao estoque" vem desmarcada: só se marca se as bebidas voltaram fechadas.

### Testado no navegador (Edge, automatizado)

Login do Caixa → F2 + ficha + Enter → Refeição no local com 4 proteínas → 2 refrigerantes lata → **total R$ 37,00** → Enter (Apresentada) → 1 (Dinheiro) → 50 → prévia do **troco R$ 13,00** → Enter → aviso "#019 pago: R$ 37,00 · Troco R$ 13,00" → Vendas → busca pela ficha → estorno com senha errada (erro no modal, continua logado) → estorno com a senha certa → linha do tempo mostra quem pediu e quem autorizou. Nenhum erro inesperado no console.

### Perguntas prováveis do professor

1. **"O total aparece na tela. Quem calculou?"** A API. Cada ação (`POST .../bebidas`, `.../refeicoes`, `.../remover`) devolve o atendimento inteiro com o `total` recalculado no servidor, e a tela só exibe. A conta de extras no contador e o troco no pagamento são só prévias para o caixa conferir.
2. **"E se o caixa clicar duas vezes rápido no refrigerante?"** Enquanto a API responde, a tela trava os botões (estado `ocupado`). Se mesmo assim chegarem dois pedidos, o servidor lança duas linhas (cada clique é um lançamento, decisão P1), e o `SELECT ... FOR UPDATE` garante que o total fique certo.
3. **"Como funcionam os atalhos sem atrapalhar a digitação?"** Um `useEffect` registra um `keydown` na janela. A função `digitandoEmCampo` olha se o foco está num `input`, `select` ou `textarea`; se estiver, o atalho é ignorado.
4. **"Por que a senha errada não desloga o usuário?"** O interceptor do axios só desloga no **401** (token inválido). Autorização recusada é **403**: o Caixa continua logado e vê a mensagem no modal.
5. **"Por que a proteína extra não tem botão de remover?"** Ela é consequência da quantidade de proteínas da refeição. Para corrigir, remove-se a refeição (que leva a extra junto) e lança-se de novo, e a API recusa remover só a extra. Assim a conta nunca fica com uma extra "órfã".

## Painel do Dono

Tela `/painel`, **só para o Administrador** (menu escondido para o Caixa e a rota responde 403 se ele tentar pela API).

### Caminho da requisição

```
PainelPage (React)                 escolhe o período: hoje, 7 ou 30 dias
  → painelService.buscar(periodo)  GET /api/painel?periodo=7
  → PainelController               [Authorize(Roles = "Administrador")]
  → PainelService.Montar           soma, agrupa e monta os indicadores
  → PainelRepository               consultas EF Core (só leitura)
  ← PainelResponse (JSON)          a tela só desenha cards, gráficos e tabelas
```

### O que cada indicador conta

| Indicador | Regra |
|---|---|
| Faturamento, vendas pagas, ticket médio | Só vendas com status **Paga** no período (pela data operacional). Venda estornada sai da conta. Ticket médio = faturamento ÷ quantidade de vendas pagas. |
| Refeições por tipo, proteínas extras, bebidas por tipo | Itens **não removidos** dessas vendas pagas. |
| Formas de pagamento | Total e quantidade por Dinheiro, Pix, Débito e Crédito (gráfico de rosca). |
| Faturamento por dia | Gráfico de barras com pelo menos 7 dias, mesmo quando o filtro é "hoje", para dar contexto. |
| Em andamento agora | Atendimentos com status Aberta ou Apresentada, em qualquer data. |
| Estoque baixo | Bebidas ativas com `estoque <= estoque_minimo`. |
| Perdas de hoje | Sempre do dia de hoje: itens removidos (marcando se foi **antes ou depois do Receber**), cancelamentos com itens e estornos, agrupados **por operador** e listados um a um com motivo e quem autorizou. |

Todo o cálculo é feito no servidor. A tela não soma nada.

### Histórico de 30 dias (seed)

Para o painel ter o que mostrar na demonstração, o `Data/SeedHistorico.cs` cria 30 dias de vendas **só se o banco não tiver nenhuma venda**. Ele usa `Random(2026)` (semente fixa), então o histórico sai igual toda vez. O fim de semana tem mais movimento. Hoje recebe 22 vendas nas últimas 3 horas, com algumas remoções, um cancelamento e um estorno, e dois atendimentos ainda abertos (fichas 7 e 15). O seed não mexe no estoque.

Para recomeçar a demonstração do zero (o "hoje" fica cheio de novo):

```bash
cd Minhapi
dotnet ef database drop -f
dotnet run --launch-profile http
```

### Testado

- Pela API: o faturamento de hoje bate com a soma das vendas pagas de `GET /api/vendas`; as perdas de hoje batem com os itens removidos, cancelamentos e estornos; o Caixa recebe 403 em `/api/painel`.
- No navegador (Edge, automatizado): o Admin vê cards, gráficos e tabelas nos três períodos; o Caixa não vê o menu e, digitando `/painel`, cai em "Acesso negado". Nenhum erro no console.

### Perguntas prováveis do professor

1. **"Por que o painel não usa os dados que a tela de Vendas já carregou?"** Porque a lista de Vendas traz no máximo 300 vendas (e todos os itens de cada uma), e o painel precisa somar o período inteiro. Somar no servidor também garante que dinheiro só é calculado num lugar.
2. **"Uma venda estornada entra no faturamento?"** Não. O faturamento conta só status **Paga**. O estorno muda a venda para Estornada, então ela sai da soma e aparece em "Perdas de hoje".
3. **"Como o Caixa é impedido de ver o painel?"** Em dois lugares: no front, o menu e a rota checam o perfil; na API, o `[Authorize(Roles = "Administrador")]` devolve 403. O front é só conforto, quem protege é a API.
4. **"Por que separar remoção antes e depois do Receber?"** Antes do Receber é correção normal de lançamento, sem senha. Depois, o cliente já viu a conta, então exige o Administrador e é o caso que o dono quer acompanhar.
5. **"Esses dados são reais?"** São gerados pelo seed para a demonstração, com semente fixa para sair sempre igual. Em produção o seed não roda, porque ele só executa em Development e com o banco sem vendas.

## Exportar CSV (extra)

Dois botões geram arquivos `.csv` que abrem **direto no Excel em português**, sem precisar de "Importar dados":
- **Vendas → "Exportar" → CSV** (Caixa e Administrador): leva as vendas com os **mesmos filtros da tela** (período, status, forma de pagamento e busca). A tela mostra até 300 linhas; o arquivo leva todas.
- **Painel → "Exportar perdas"** (só Administrador): cada remoção, cancelamento e estorno do período escolhido (hoje, 7 ou 30 dias), com operador, motivo, quem autorizou e se foi antes ou depois do Receber.

### Caminho da requisição

```
VendasPage: botão "Exportar" → CSV
  → vendaService.exportar(filtro)       o mesmo objeto de filtro que a lista usa
  → baixarArquivo()                      axios com responseType 'blob' (leva o token)
  → GET /api/vendas/exportar?de=&ate=&status=&forma=&busca=
  → VendaController.Exportar
  → ExportacaoService.Vendas             reaproveita VendaService.Listar, sem o limite de 300
  → GeradorCsv                           monta as linhas e devolve os bytes
  ← File(bytes, "text/csv", "vendas_2026-11-06_a_2026-12-05.csv")
  ← o navegador baixa o arquivo
```

As perdas fazem o mesmo caminho por `GET /api/painel/perdas/exportar?periodo=7`. Elas reaproveitam o cálculo de "Perdas de hoje" do painel, que agora aceita qualquer intervalo de dias.

### Por que o Excel abre certo

| Detalhe | Motivo |
|---|---|
| Separador `;` | No Brasil a vírgula é o separador decimal, então o Excel em português espera `;` entre as colunas. |
| Decimais com vírgula (`37,50`), sem "R$" | O Excel reconhece como número e deixa somar a coluna. |
| BOM UTF-8 (bytes `EF BB BF` no início) | Sem ele o Excel lê o arquivo em outra codificação e "Refeição" vira "RefeiÃ§Ã£o". |
| Campo com `;`, aspas ou quebra de linha vai entre aspas | Regra do CSV: assim um motivo como `cliente disse "não pedi"; trocou` continua numa coluna só. |
| Texto começando com `=`, `+`, `-` ou `@` ganha um `'` na frente | Evita que o Excel execute como fórmula um texto digitado pelo usuário (injeção de fórmula). |

### Testado

- Pela API (22 verificações): BOM, `;`, 13 colunas, acentos, vírgula decimal e mais de 300 linhas no período de 30 dias. A soma das vendas pagas do CSV bate com o faturamento do painel, e o total das perdas de hoje também. Os filtros são respeitados. Sem token dá 401; Caixa nas perdas dá 403. Um motivo com `;`, aspas e `=` sai inteiro e neutralizado.
- No navegador (Edge, automatizado): o Caixa baixa `vendas_..._a_....csv` com as 1.142 vendas de 30 dias, e o Admin baixa as perdas de 7 dias. Nenhum erro no console.

### Perguntas prováveis do professor

1. **"Por que não um link direto para a URL do CSV?"** A rota exige o token JWT no cabeçalho `Authorization`, e um `<a href>` comum não manda cabeçalho. Por isso o front baixa o arquivo pelo axios (que coloca o token), cria um endereço temporário com `URL.createObjectURL` e clica num link invisível.
2. **"Por que `;` e não vírgula, se CSV é 'comma separated'?"** Porque o Excel configurado em português usa a vírgula como decimal. Com `;` e `37,50` o arquivo abre com as colunas separadas e os valores como número.
3. **"O CSV é gerado no front ou no back?"** No back. Assim os valores vêm do mesmo lugar que calcula o dinheiro (o servidor), e a exportação não fica presa às 300 linhas que a tela carregou.
4. **"O Caixa pode exportar?"** As vendas, sim: são os mesmos dados que ele já vê na tela de Vendas. As perdas não, porque ficam no painel, que é só do Administrador. A API devolve 403 mesmo que alguém chame a rota direto.
5. **"O que é esse `'` antes de alguns textos?"** É a proteção contra injeção de fórmula. Se alguém digitar `=HIPERLINK(...)` no motivo, o Excel mostraria aquilo como fórmula. Com o `'` na frente, vira texto comum.

## Painel em tempo real com SignalR (extra)

O Painel do Dono **atualiza sozinho**, sem apertar F5, quando:
- uma venda é **paga**, **cancelada** ou **estornada**;
- uma bebida **chega ao estoque mínimo**. O aviso sai só quando aquela venda fez o estoque cruzar o mínimo, e não se repete a cada lata vendida depois.

No canto do cabeçalho aparece **"● Ao vivo"** (verde). Se a rede cair, aparece **"Reconectando…"** (amarelo) e a tela tenta de novo sozinha.

### Caminho do aviso

```
Caixa clica em Pagar
  → POST /api/vendas/12/pagar → VendaService.Pagar
      grava a venda e faz o Commit
      → NotificacaoService.VendaPaga(venda)          só depois do Commit
          → IHubContext<PainelHub>.Clients.All.SendAsync("PainelAtualizado", { tipo, mensagem })
              ↓ WebSocket aberto
Painel do Administrador (usePainelTempoReal)
  → conexao.on("PainelAtualizado") → mostra o aviso "Venda #012 paga: R$ 37,00 em Dinheiro"
  → setRecarregar(+1) → GET /api/painel de novo (os números continuam calculados pela API)
```

### As peças

| Arquivo | Papel |
|---|---|
| `Minhapi/Hubs/PainelHub.cs` | O "canal" em `/hubs/painel`. Tem `[Authorize(Roles = "Administrador")]`, então o Caixa não consegue nem conectar. |
| `Minhapi/Services/NotificacaoService.cs` | Monta a frase do aviso e envia. Se o envio falhar, só registra no log: a venda já foi gravada e não pode falhar por causa do aviso. |
| `Minhapi/Program.cs` | `AddSignalR()`, `MapHub<PainelHub>("/hubs/painel")` e a leitura do token pela URL (abaixo). |
| `Frontend/frontend/src/hooks/usePainelTempoReal.ts` | Conecta com `@microsoft/signalr`, reconecta sozinho e devolve o estado para o indicador. |

**O token na URL:** o navegador não deixa mandar o cabeçalho `Authorization` numa conexão WebSocket. Por isso o cliente do SignalR manda o JWT como `?access_token=...`. No `Program.cs`, o evento `OnMessageReceived` lê esse parâmetro **só para endereços que começam com `/hubs`**, e as rotas da API continuam exigindo o cabeçalho. O log da API não grava a URL (nível `Warning` para `Microsoft.AspNetCore`), então o token não aparece no log.

### Testado

- Com o cliente SignalR pelo Node (13 verificações):
  - sem token dá 401 e o Caixa dá 403; o Administrador conecta;
  - chegam avisos de venda paga (com número e valor), estorno e cancelamento (com o nome do operador);
  - um pagamento recusado (valor menor) **não** gera aviso;
  - estoque mínimo: nada enquanto a bebida está acima do mínimo, um aviso ao chegar nele, e nada nas vendas seguintes.
- No navegador, com duas janelas (Edge, automatizado):
  - o Admin abre o painel ("Ao vivo"), e o Caixa faz uma venda de R$ 37,00 só pelo teclado na outra janela;
  - o aviso aparece no painel do Admin em cerca de 0,1 s e o faturamento muda de R$ 776,00 para R$ 813,00;
  - simulando a rede caindo, o indicador vai para "Reconectando…" e volta para "Ao vivo".

### Perguntas prováveis do professor

1. **"O SignalR manda os números novos do painel?"** Não. Ele manda só o aviso ("venda paga"), e o painel pede os números de novo pela rota normal (`GET /api/painel`). Assim o cálculo continua num lugar só, e não existe um segundo caminho para o dinheiro.
2. **"E se o aviso falhar? A venda é perdida?"** Não. O aviso é enviado depois do `Commit`, e o `NotificacaoService` captura qualquer erro e só registra no log. No pior caso o painel fica sem o aviso até o próximo "Atualizar".
3. **"Como o hub sabe quem é o usuário, se WebSocket não tem cabeçalho?"** O token vai em `?access_token=` e o `OnMessageReceived` do JwtBearer o coloca no lugar do cabeçalho, só para `/hubs`. A validação depois é a mesma das rotas: assinatura, validade e role.
4. **"Por que avisar o estoque mínimo só uma vez?"** Porque a regra é "quando atinge". A conta é `estoque <= mínimo && estoque + quantidade vendida > mínimo`, ou seja, foi esta venda que cruzou a linha. Sem isso o dono receberia um aviso a cada lata vendida depois.
5. **"O que acontece se a API reiniciar com o painel aberto?"** O `withAutomaticReconnect` tenta de novo na hora, depois em 2 s, 5 s e então a cada 10 s, sem desistir, e o indicador mostra "Reconectando…". Quando a API volta, a conexão é refeita sozinha.

## E-mail na venda (extra)

- **Ao pagar** uma venda com cliente que tem e-mail, o cliente recebe o **comprovante**: itens, total e forma de pagamento (no dinheiro, também o recebido e o troco).
- **Cancelamento** (com itens) e **estorno** mandam um **alerta para o e-mail do administrador**, com valor, quem fez, quem autorizou e o motivo. Cancelar um atendimento vazio não gera alerta, porque não houve perda (a mesma regra das "Perdas de hoje").
- Venda no Balcão (sem cliente) ou com cliente sem e-mail não envia nada.

### Caminho

```
POST /api/vendas/12/pagar → VendaService.Pagar
  grava e faz o Commit
  → EmailVendaService.Comprovante(venda, email)   monta o texto e o HTML
      → FilaDeEmails.Enfileirar(mensagem)         só coloca na fila: instantâneo
  ← 200 para o caixa (sem esperar o Gmail)

FilaDeEmails (BackgroundService, roda em segundo plano)
  → IEmailService.EnviarAsync
      modo "Log":  EmailLogService escreve o e-mail no console da API
      modo "Smtp": EmailSmtpService envia com MailKit (smtp.gmail.com:587, STARTTLS)
  se der erro → registra no log; a venda continua paga
```

### As peças

| Arquivo | Papel |
|---|---|
| `Services/EmailService.cs` | `IEmailService` (a única abstração de e-mail, que o 2FA também vai usar), a configuração e os dois modos: `EmailLogService` e `EmailSmtpService`. |
| `Services/FilaDeEmails.cs` | Fila em memória (`Channel`) e um `BackgroundService` que envia um por um. |
| `Services/EmailVendaService.cs` | Monta o comprovante e os alertas, em texto e HTML com as cores da marca. Nome do cliente e motivo passam por `HtmlEncode`. |
| `Program.cs` | Lê a seção `Email` e escolhe o modo. Se o modo for `Smtp` e a senha estiver vazia, a API nem sobe e explica o porquê. |

### Configuração (seção `Email`)

| Chave | Exemplo | Onde fica |
|---|---|---|
| `Modo` | `Log` ou `Smtp` | `appsettings.json` (padrão `Log`) |
| `Host`, `Porta`, `UsarStartTls` | `smtp.gmail.com`, `587`, `true` | `appsettings.json` |
| `Usuario`, `Remetente` | a conta do Gmail do projeto | `appsettings.Development.json` |
| `Senha` | senha de app do Gmail (16 letras) | **só** `appsettings.Development.json` (fora do Git) |
| `EmailAdministrador` | quem recebe os alertas: o seu e-mail, nunca um endereço `@churrascaria.com` (domínio de outra pessoa) | `appsettings.Development.json` |

Trocar o Gmail por outro provedor (Brevo, por exemplo) é só mudar esses valores. O passo a passo do Gmail está no README.

Os clientes de exemplo do seed usam e-mails em `example.com`, um domínio reservado que não entrega para ninguém. Assim, com o envio ligado, a demo nunca manda e-mail para uma pessoa real por engano. Para ver o comprovante chegando, cadastre um cliente com o seu e-mail.

### Testado

- **Modo Log (10 verificações):**
  - o pagamento com cliente gera o e-mail no console, com os itens (`1× Refeição no local (4 proteínas)`), `Total: R$ 37,00` e `Troco R$ 13,00`;
  - o Balcão não gera e-mail;
  - estorno e cancelamento com itens geram alerta para o admin, com motivo, quem pediu e quem autorizou;
  - o cancelamento vazio não gera alerta;
  - o pagamento levou 24 ms, porque o e-mail vai para a fila.
- **Modo Smtp contra um servidor SMTP falso local:**
  - a mensagem chegou com remetente, assunto e as partes `text/plain` e `text/html`;
  - com o servidor desligado, o pagamento continuou 200 e "Paga", e o erro foi só para o log.
- **Não testado:** o envio pelo Gmail de verdade, que depende da senha de app da conta do projeto.

### Perguntas prováveis do professor

1. **"Se o Gmail cair, a venda dá erro?"** Não. O e-mail é enviado depois do `Commit`, e numa fila em segundo plano. O `Pagar` só coloca a mensagem na fila e responde. Se o envio falhar, o `FilaDeEmails` registra o erro no log, e a venda já está gravada.
2. **"Por que uma fila e não enviar direto no Pagar?"** Falar com o Gmail leva de 1 a 3 segundos. Enviando direto, o caixa esperaria esse tempo a cada venda, com a fila de clientes parada. Com a fila, o pagamento responde em milissegundos.
3. **"Onde está a senha do e-mail?"** No `appsettings.Development.json`, que está no `.gitignore`. É uma **senha de app** do Gmail, que só serve para enviar e-mail e pode ser revogada a qualquer momento, sem trocar a senha da conta.
4. **"O que é o modo Log?"** Um modo em que nada é enviado: o e-mail completo aparece no console da API. Serve para desenvolver sem spam e como reserva na apresentação, caso a rede da sala bloqueie o Gmail. Troca-se só `Email:Modo` no appsettings.
5. **"Por que MailKit e não o SmtpClient do .NET?"** A própria Microsoft marca o `SmtpClient` como não recomendado para código novo e indica o MailKit. A versão usada (5.0) tem build para .NET 8, conferido antes de instalar.

## Caixa e estoque: operação (backend)

Esta fase não vale ponto, mas é o centro do negócio: o dinheiro da gaveta e as bebidas da geladeira precisam bater.

### Regras (seções 4.4 e 4.5)

| Regra | Como ficou |
|---|---|
| 24. Um caixa aberto por vez; atendimento só com caixa aberto | `POST /api/caixas/abrir` com o saldo inicial (troco da gaveta). Garantido em dois lugares: o service confere, e o **banco** tem um índice único numa coluna calculada (`unico_aberto` = 1 só no caixa aberto). Abrir atendimento com o caixa fechado dá **409**. |
| 25. Dia operacional = data da abertura do caixa | O atendimento recebe a `data_operacional` **do caixa**, não do relógio. Um caixa que passa da meia-noite continua no mesmo dia (numeração `#001`, painel e CSV). |
| 26. Sangria livre até o limite | O limite (`limite_sangria`, padrão R$ 200,00) vale para a **soma** das sangrias do caixa. A sangria que passaria do limite pede e-mail e senha do Administrador. |
| 27. Suprimento com Administrador | Configurável (`suprimento_exige_senha`, padrão ligado). |
| 28. Fechamento cego | `GET /api/caixas/atual` devolve a lista de vendas e estornos **sem valores** e não traz o esperado. Só a resposta do `POST /api/caixas/atual/fechar`, que recebe o valor contado, mostra esperado e diferença. |
| 29. Esperado em dinheiro | saldo inicial + vendas em dinheiro + suprimentos − sangrias − estornos em dinheiro **feitos naquele caixa** |
| 30. Só fecha sem atendimento em aberto; valores congelados | Com atendimento Aberto ou Apresentado: 409. Esperado, contado e diferença são **gravados** no caixa e nunca recalculados. |
| 23. Estoque: entrada, saída e ajuste só pelo Administrador, com histórico de tudo | `movimentacoes_estoque` guarda **toda** mudança: Venda, Devolução (item removido, cancelamento, estorno), Entrada, Saída e Ajuste, com a quantidade (com sinal) e o estoque depois. |

### Caminhos principais

```
Abrir atendimento   POST /api/vendas
  VendaService.Abrir → BEGIN → CaixaRepository.TravarAberto()   SELECT ... FROM caixas WHERE status='Aberto' FOR UPDATE
                     → sem caixa: 409 "O caixa está fechado"
                     → venda.DataOperacional = caixa.DataOperacional, venda.CaixaId = caixa.Id → COMMIT

Fechar o caixa      POST /api/caixas/atual/fechar { valorContado }
  CaixaService.Fechar → BEGIN → TravarAberto() → atendimentos em aberto? 409
                      → esperado = regra 29 → grava contado, esperado, diferença, quem e quando → COMMIT
                      ← só agora devolve esperado e diferença

Lançar bebida       POST /api/vendas/{id}/bebidas
  VendaService → EstoqueService.BaixarPorVenda → UPDATE ... WHERE estoque >= q (atômico)
                                               → INSERT movimentacoes_estoque (Venda, −q, estoque depois)
               → tudo na MESMA transação do atendimento

Entrada manual      POST /api/estoque/movimentacoes { produtoId, tipo, quantidade, motivo }   (Administrador)
  EstoqueService.Movimentar → BEGIN → SELECT ... FROM produtos WHERE id=… FOR UPDATE
                            → calcula o novo estoque → UPDATE + INSERT no histórico → COMMIT
```

**Por que o caixa é "travado" (`FOR UPDATE`)?** Abrir atendimento, estornar, sangria, suprimento e fechamento travam a linha do caixa aberto até o `Commit`. Assim essas ações acontecem uma de cada vez. Sem isso, um atendimento poderia "entrar" num caixa no exato instante em que ele está sendo fechado, e duas sangrias simultâneas poderiam passar juntas do limite.

**Estoque não muda mais pela edição do produto.** O formulário de produto lia o estoque, e o `UPDATE` gravava esse valor de volta. Se uma lata fosse vendida enquanto o dono editava o preço, a baixa da venda era desfeita. Agora o `ProdutoRepository.Update` não grava a coluna `estoque`: o estoque só muda por movimentação, com histórico. O estoque informado no **cadastro** de uma bebida vira a primeira "Entrada".

**Estorno precisa de caixa aberto.** O dinheiro sai da gaveta, então o estorno fica ligado ao caixa aberto (`estornos.caixa_id`) e entra no esperado **dele**, mesmo que a venda tenha sido de outro dia.

**Seed:** cada um dos 30 dias tem o seu caixa. Os dias passados estão fechados, com esperado pela regra 29 e, em alguns dias, uma pequena diferença (como na vida real). O caixa de hoje está aberto, com uma sangria. As bebidas começam com uma "Entrada — estoque inicial" no histórico.

### Testado (46 verificações pela API)

- Visão cega sem valores, segundo caixa recusado, histórico só para o Admin.
- Esperado gravado igual à fórmula nos 29 caixas fechados.
- Sangria: livre até R$ 200 somados; acima disso, 403 sem Admin e 200 com Admin. Suprimento com e sem a configuração.
- Fechamento: recusado com atendimentos abertos; mostra esperado e diferença só depois do valor contado; atendimento, estorno e sangria recusados com o caixa fechado.
- Novo caixa: a numeração do dia continua; esperado = 120 + 37 = 157; um estorno em dinheiro de uma venda do caixa anterior sai do caixa atual.
- Concorrência: **6 aberturas simultâneas abrem 1 caixa só**, e **6 sangrias de R$ 60 ao mesmo tempo passam só 3** (limite R$ 200).
- Estoque:
  - venda, remoção, entrada, saída e ajuste aparecem no histórico com o estoque depois;
  - saída maior que o estoque dá 409, e o Caixa recebe 403;
  - **editar o produto não muda mais o estoque**;
  - uma bebida nova registra a entrada inicial.
- Regressão: as 47 verificações do atendimento, as 22 do CSV e as 13 do SignalR continuam passando.

### Perguntas prováveis do professor

1. **"O que é fechamento cego e por que fazer assim?"** O operador conta a gaveta **sem saber** quanto deveria ter. Se ele visse o esperado antes, poderia "ajustar" a contagem para bater e esconder uma diferença. Por isso a API só devolve o esperado na resposta do fechamento, depois de gravar o valor contado.
2. **"Como vocês garantem um caixa aberto só, se dois clicarem juntos?"** Em dois níveis. O service trava a linha do caixa aberto (`FOR UPDATE`) e confere. E o banco tem a coluna calculada `unico_aberto` (1 quando aberto, NULL quando fechado) com índice único: o MySQL aceita vários NULL, mas não dois 1. Testamos com 6 pedidos simultâneos: abre exatamente 1.
3. **"Por que gravar o esperado em vez de calcular quando precisar?"** Porque o fechamento é um documento: o que valeu naquele dia tem que continuar igual. Se uma regra mudar ou alguém corrigir um dado depois, o fechamento antigo não pode mudar sozinho.
4. **"Uma venda paga em dinheiro e estornada entra no esperado?"** Entra duas vezes, com sinais opostos: a venda soma no caixa em que foi paga (o dinheiro entrou), e o estorno subtrai no caixa em que foi feito (o dinheiro saiu). Se for no mesmo caixa, se anulam.
5. **"Por que o estoque tem uma tabela de histórico se o produto já tem o campo estoque?"** O campo diz **quanto** tem; o histórico diz **por quê**. Com ele dá para explicar qualquer número: vendeu 3, devolveu 3, chegou um fardo de 24, quebraram 2, a contagem deu 40. Cada linha guarda o estoque depois, então dá para conferir a sequência.

## Caixa, estoque e configurações: as telas

Telas novas no front, ligadas aos endpoints da seção anterior:

| Tela | Quem vê | O que faz |
|---|---|---|
| **Caixa** (`/caixa`) | os dois perfis | abrir com o saldo inicial, sangria, suprimento, fechamento cego; o Administrador também vê o histórico |
| **Estoque** (`/estoque`) | Administrador | posição das bebidas, entrada, saída, ajuste e histórico com filtros |
| **Configurações** (`/configuracoes`) | Administrador | ficha obrigatória, vender sem estoque, limite de sangria e "suprimento exige senha" |

Além delas:
- **Atendimento:** ganhou uma barra no topo. Verde mostra "Caixa aberto às 13:42 por Bruno Lima". Âmbar mostra "Caixa fechado" com o botão "Abrir caixa". Com o caixa fechado, o F2 e o "＋ Novo atendimento" só mostram um aviso.
- **Painel:** ganhou o cartão do caixa, com o esperado em dinheiro naquele momento (só o dono vê).
- **Produtos:** ao editar uma bebida, o estoque fica travado, com a dica "use a tela Estoque".

### Caminho do fechamento cego (front)

```
CaixaPage ─ "Fechar caixa" ─► ModalFecharCaixa
  └─ o operador digita o valor contado (a tela NÃO tem o esperado: GET /caixas/atual não devolve)
     └─ caixaService.fechar(valor) → POST /api/caixas/atual/fechar
          └─ a resposta (CaixaResponse) traz contado, esperado, diferença e composição
             └─ o mesmo modal troca para o "resultado" (ResumoCaixa) → Concluir → recarrega a tela
```

### Sangria: quando aparece o bloco do Administrador

O `ModalMovimentoCaixa` calcula o disponível sem senha: limite menos o já retirado, valores que vêm no `GET /caixas/atual`. Enquanto o operador digita, o bloco de e-mail e senha aparece se o valor passar do disponível. Quem decide de verdade é a API. Se ela responder 403 (por exemplo, porque outro operador fez uma sangria no meio tempo), o modal mostra o bloco e a mensagem, e o operador tenta de novo. No suprimento, o bloco aparece conforme a configuração `suprimentoExigeSenha`.

### Componentes

- `pages/CaixaPage.tsx`, `pages/EstoquePage.tsx`, `pages/ConfiguracoesPage.tsx`
- `components/caixa/`:
  - `ModalMovimentoCaixa`: sangria e suprimento;
  - `ModalFecharCaixa`: fechamento cego;
  - `ResumoCaixa`: contado, esperado, diferença e composição;
  - `TabelaMovimentos`;
  - `HistoricoCaixas`: só Admin, com filtros de data e detalhe em modal.
- `components/estoque/ModalMovimentarEstoque.tsx`: mostra uma prévia "52 → 64". O número que vale é o devolvido pela API.
- `services/caixaService.ts`, `services/estoqueService.ts`, `configuracaoService.salvar`, `types/Caixa.ts`, `types/Estoque.ts`.
- `utils/formatadores.lerValor`: aceita "150,50", "150.50" e "1.234,56".
- Os cartões de números (`.cartao-stat`) foram do `painel.css` para o `tema.css`, porque o Caixa também os usa.

### Testado (27 verificações no navegador, Edge via Playwright)

- **Caixa (operador):**
  - vê a barra verde no Atendimento e o menu sem Estoque/Configurações;
  - não vê o histórico nem o esperado;
  - sangria de R$ 50 passa sem senha; digitar R$ 120 mostra o bloco do Administrador;
  - senha errada mostra o erro dentro do modal; com a senha certa aparece "autorizado por";
  - suprimento já abre pedindo a senha;
  - com atendimentos em andamento, o fechamento fica bloqueado;
  - depois de fechar aparecem contado, esperado e diferença;
  - com o caixa fechado, o F2 só avisa; dá para reabrir pelo botão da barra.
- **Administrador:**
  - o cartão do caixa aparece no Painel;
  - o histórico mostra 31 caixas, e o detalhe mostra a composição;
  - entrada de estoque 52 → 64; saída maior que o estoque é recusada pela API;
  - o limite de sangria é salvo e conferido na API;
  - ao editar uma bebida, o estoque fica travado.
- Nenhum erro no console.

### Perguntas prováveis do professor

1. **"Se a tela esconde o esperado, o operador não pode ver pela aba Rede do navegador?"** Não, porque o valor nem chega ao navegador do operador. O `GET /caixas/atual` (`CaixaAtualResponse`) não tem o campo: a lista de lançamentos vem sem valores. O esperado só existe na resposta do fechamento e nas rotas do Administrador. Esconder na tela não seria segurança, então quem esconde é a API.
2. **"Por que o front calcula se a sangria precisa de senha, se a API já confere?"** Só por usabilidade: o operador vê na hora que vai precisar chamar o dono, em vez de descobrir depois de um erro. A regra continua na API. Se as duas discordarem, por exemplo com duas sangrias ao mesmo tempo, vale o 403 da API, e o modal se adapta.
3. **"Por que travar o estoque na edição do produto?"** Para que toda mudança de estoque passe pela tela Estoque, com tipo, motivo e usuário no histórico. Se a edição do produto mudasse o número, o histórico deixaria de explicar o estoque. A API também ignora o campo na edição (defesa dupla).
4. **"O que acontece se o operador tentar abrir atendimento com o caixa fechado?"** A tela avisa e mostra o botão "Abrir caixa". Mesmo que alguém chame a API direto, o `POST /vendas` responde 409 "O caixa está fechado", porque a venda precisa de um caixa para entrar no fechamento.

## 2FA do Administrador (extra)

O login do Administrador ganhou uma segunda etapa: depois da senha, um código de 6 dígitos enviado por e-mail. O Caixa continua com o login direto, porque ele não mexe em configurações nem vê os números do dono.

### Caminho

```
LoginPage (e-mail + senha)
  └─ POST /api/auth/login → AuthController.Login → AuthService.Login
       ├─ confere a senha (BCrypt)
       ├─ Caixa: devolve o token (como antes)
       └─ Administrador: IniciarDesafio
            ├─ código = RandomNumberGenerator (criptográfico), "D6" → 004213
            ├─ CodigoVerificacaoRepository.Criar: invalida os códigos abertos anteriores
            │   e grava id, usuario_id, codigo_hash (BCrypt), expira_em (+10 min), tentativas = 0
            ├─ IEmailService.EnviarAsync (Log: console | Smtp: Gmail). Aqui o envio é AGUARDADO
            │   (sem o e-mail não há como entrar); se falhar → 503 com mensagem
            └─ devolve { exige2FA: true, desafioId, expiraEm, emailMascarado }, SEM token
LoginPage troca para "Confirmação em 2 etapas"
  └─ POST /api/auth/2fa/verificar { desafioId, codigo } → AuthService.VerificarCodigo
       ├─ formato (6 dígitos): erro sem gastar tentativa
       ├─ não existe / já usado → 400 com voltarAoLogin = true
       ├─ vencido → 400 "Clique em Reenviar código"
       ├─ RegistrarTentativa: UPDATE ... SET tentativas = tentativas + 1
       │     WHERE id = @id AND tentativas < 5 AND usado_em IS NULL   (0 linhas → esgotou)
       ├─ BCrypt.Verify(código, hash): errado → 400 "Tentativas restantes: N"
       ├─ MarcarUsado: UPDATE ... SET usado_em = agora WHERE id = @id AND usado_em IS NULL
       └─ devolve o LoginResponse com o token
```

"Reenviar código" é um login novo, com o e-mail e a senha que a tela ainda tem. Assim, reenviar exige a senha (ninguém dispara e-mails só com o número do desafio), e o código anterior deixa de valer.

### Regras e onde estão

| Regra | Como |
|---|---|
| Só o hash no banco | `codigo_hash` com BCrypt, igual à senha |
| 10 minutos | `expira_em` gravado na criação |
| No máximo 5 tentativas | `UPDATE` atômico que só conta enquanto `tentativas < 5` |
| Uso único | `UPDATE ... WHERE usado_em IS NULL`: só o primeiro pedido marca |
| Só o último código vale | `Criar` vence os códigos abertos do mesmo usuário |
| Caixa sem 2FA | `Login` só cria o desafio se o perfil é Administrador |
| Desligar na demo | `Autenticacao:DoisFatoresAdministrador = false` |
| Código para outra caixa de entrada | `Autenticacao:EnviarCodigoPara`: obrigatório no modo Smtp. A caixa `admin@churrascaria.com` é inventada, mas o domínio existe e é de outra pessoa |

A verificação responde **400, e não 401**. O front faz logout automático em qualquer 401, e aqui o erro é só uma mensagem na tela de login (o interceptor também ignora as rotas `/auth/`).

### Testado

- **24 verificações pela API:**
  - o Caixa entra direto; o Administrador recebe um desafio sem token e com o e-mail mascarado;
  - no banco fica só o hash `$2a$11$…`, com expiração de 600 s;
  - formato inválido não gasta tentativa;
  - 4 erros mostram "restantes 4 → 1"; o 5º manda voltar ao login, e depois disso nem o código certo entra;
  - o código certo devolve um token que funciona no `/painel`; reusar o código é recusado;
  - um login novo invalida o código anterior; um código vencido (ajustado no banco) é recusado;
  - **concorrência:** 12 tentativas erradas ao mesmo tempo contam 5; 6 envios do código certo ao mesmo tempo emitem **1** token.
- **12 verificações na tela (Edge):**
  - e-mail mascarado e contador "expira em 10 min";
  - o campo aceita só dígitos;
  - um erro mostra as tentativas restantes;
  - "Reenviar" invalida o código anterior;
  - o código novo leva ao Painel;
  - "Voltar" retorna para e-mail e senha;
  - 5 erros levam de volta ao login com a senha apagada;
  - nenhum erro no console.
- **SMTP (servidor falso local):**
  - o código chegou em `EnviarCodigoPara`, no texto e no HTML, mas não no assunto;
  - com o SMTP desligado, o login do Administrador responde 503 com mensagem clara, o Caixa continua entrando e a falha fica no log.
- **Regressão:** 47 (atendimento) + 22 (CSV) + 10 (e-mail) + 13 (SignalR) + as telas do SignalR e do caixa passam, com os testes fazendo o 2FA pelo console.

### Perguntas prováveis do professor

1. **"Por que guardar só o hash de um código que vale 10 minutos?"** Pelo mesmo motivo da senha: quem lê o banco (um backup, um dump esquecido) não consegue entrar com o que está lá. Com o hash, o código só existe no e-mail do dono.
2. **"6 dígitos são só 1 milhão de combinações. Não dá para chutar?"** Com 5 tentativas por código, a chance é de 5 em 1.000.000. Para pedir outro código é preciso a senha de novo, então chutar exige ter a senha **e** muita sorte. O limite é garantido no banco por um `UPDATE` atômico: testamos 12 tentativas simultâneas e só 5 foram contadas.
3. **"O desafioId é um número sequencial. Isso não é um problema?"** Ele não é segredo: é só o "número do pedido". O segredo é o código, que vai para o e-mail. Conhecer o id não ajuda, porque cada desafio aceita só 5 tentativas e um login novo invalida o anterior.
4. **"E se o Gmail cair no dia da apresentação?"** O login do Administrador responde 503 com mensagem clara, e o Caixa continua funcionando. A reserva é trocar `Email:Modo` para `Log` (o código aparece no console) ou, em último caso, desligar com `DoisFatoresAdministrador = false`. É só configuração, sem mudar código.
5. **"Por que o 2FA é só para o Administrador?"** É ele que vê faturamento, configura regras e autoriza cancelamentos. Se alguém roubar a senha do dono, o estrago é muito maior. O Caixa faz login várias vezes por dia no balcão, e o código ali só atrasaria o atendimento.

## PDF: comprovante e resumo do período (extra)

Dois PDFs gerados na API com a biblioteca **QuestPDF** (versão 2026.9.2, compatível com .NET 8):
- **Comprovante de uma venda** (Caixa e Administrador): botão **"⬇ Comprovante (PDF)"** no painel lateral da venda (tela Vendas) e no aviso de pagamento concluído (tela Atendimento). Traz número, ficha, data e hora, atendente, cliente ("Balcão" se não houver), os itens ativos com a proteína extra logo abaixo da refeição, subtotal, total, forma de pagamento, valor recebido e troco. Venda **estornada** sai com o selo vermelho "ESTORNADA" (data, motivo, quem autorizou e valor); **cancelada**, com "CANCELADA"; ainda **não paga**, com o selo âmbar "NÃO PAGA".
- **Resumo do período** (só Administrador): **Vendas → "Exportar" → PDF (resumo do período)**. Faturamento, vendas pagas, ticket médio, totais por forma de pagamento, refeições no local, marmitas, proteínas extras, bebidas, cancelamentos, estornos e a lista de todas as vendas. Rodapé com a data de geração e "Página X de Y".

Acentos, valores (`R$ 1.234,56`) e datas (`dd/MM/aaaa`) usam a cultura `pt-BR`. As cores são as do protótipo (brasa `#C2410C`, carvão `#1F1B18`).

### Caminho da requisição

```
DrawerVenda / aviso de pagamento: "Comprovante (PDF)"
  → vendaService.comprovante(id) → baixarArquivo()     axios com responseType 'blob' (leva o token)
  → GET /api/vendas/{id}/comprovante → VendaController.Comprovante
  → VendaService.Detalhe(id)                            a mesma venda que a tela mostra (404 se não existe)
  → PdfService.Comprovante(venda)                       descreve a página em C# e GeneratePdf() devolve os bytes
  ← File(bytes, "application/pdf", "comprovante_2026-12-09_015.pdf")

VendasPage: "Exportar" → PDF (resumo do período)
  → GET /api/relatorios/vendas/pdf?de=&ate=             [Authorize(Roles = "Administrador")]: Caixa recebe 403
  → RelatorioService.ResumoVendas(de, ate)              as MESMAS consultas do Painel (IPainelRepository)
  → PdfService.ResumoVendas(resumo)
  ← File(bytes, "application/pdf", "resumo_vendas_2026-12-03_a_2026-12-09.pdf")
```

### As peças

| Arquivo | Papel |
|---|---|
| `Minhapi/Program.cs` | `QuestPDF.Settings.License = LicenseType.Community` e o registro de `IPdfService` e `IRelatorioService` |
| `Minhapi/Services/PdfService.cs` | Desenho dos dois PDFs: cabeçalho com a marca, selos, tabelas e rodapé com "Página X de Y" |
| `Minhapi/Services/RelatorioService.cs` | Junta os números do resumo. Sem datas usa o dia operacional; data final antes da inicial dá 400 |
| `Minhapi/Controllers/Relatorio.cs` | Rota `api/relatorios`, só Administrador |
| `Frontend/frontend/src/components/comum/MenuExportar.tsx` | Botão "Exportar" com os formatos; mostra "Gerando…" e o erro num aviso |
| `Frontend/frontend/src/components/comum/BotaoComprovante.tsx` | Botão do comprovante no painel lateral |
| `Frontend/frontend/src/context/ToastContext.tsx` | O aviso aceita um botão opcional (usado no pagamento) e fica 10 s na tela quando tem botão |

**Licença:** a QuestPDF Community é gratuita para uso individual, aprendizado e projetos de código aberto. Este é um trabalho acadêmico individual, com o repositório público sob a licença MIT.

### Testado

- **Pela API:** o resumo de 03/12 a 09/12 bate com o Painel de 7 dias no mesmo período: faturamento R$ 9.796,00, 245 vendas, ticket R$ 39,98, as quatro formas de pagamento, 241 refeições no local, 103 marmitas, 204 proteínas extras e 298 bebidas (R$ 1.793,00). O PDF tem 10 páginas, e o texto extraído mostra os acentos certos. A venda #015 (estornada) sai com "ESTORNADA", data, motivo e quem autorizou; um atendimento aberto sai com "NÃO PAGA" e, depois de cancelado, com "CANCELADA". O Caixa recebe 403 no resumo; datas invertidas dão 400; venda inexistente dá 404; sem token, 401.
- **No navegador (Chromium, automatizado):** o Administrador vê CSV e PDF no "Exportar", e o Caixa só CSV. Os dois baixam o comprovante pelo painel lateral. Uma venda de R$ 37,00 paga com R$ 50,00 mostra o aviso "Troco R$ 13,00" com o botão "Comprovante (PDF)", e o PDF baixado traz os quatro itens e o troco.
- **Regressão:** 2FA do Administrador, caixa atual, conexão do SignalR, CSV de vendas (com BOM) e o Caixa barrado no Painel continuam funcionando.

### Perguntas prováveis do professor

1. **"Por que gerar o PDF no backend, e não no navegador?"** Porque os valores saem do mesmo lugar que calcula o dinheiro, e o resumo usa as mesmas consultas do Painel, então os totais sempre batem. O arquivo também fica igual em qualquer navegador, e o resumo não depende das 300 linhas que a tela carregou.
2. **"Como o download funciona se a rota exige login?"** Um link comum (`<a href>`) não manda o cabeçalho `Authorization`. O `baixarArquivo` busca o arquivo pelo axios (que coloca o token) com `responseType: 'blob'`, cria um endereço temporário com `URL.createObjectURL` e clica num link invisível. O nome do arquivo vem do cabeçalho `Content-Disposition`, que o CORS libera com `WithExposedHeaders`.
3. **"O Caixa consegue baixar o resumo chamando a URL direto?"** Não. A rota tem `[Authorize(Roles = "Administrador")]` e responde 403. Esconder a opção na tela é só conforto; quem protege é a API. Já o comprovante é liberado para os dois perfis, porque o Caixa precisa entregá-lo ao cliente.

## Excel (.xlsx) e CSV de vendas, clientes e produtos (extra)

Botão **"⬇ Exportar ▾"** com **Excel (.xlsx)** e **CSV** em três telas:
- **Vendas** (Caixa e Administrador): os **mesmos filtros da tela**. O Administrador ainda vê o PDF do resumo.
- **Clientes** (Caixa e Administrador): a mesma busca da tela.
- **Produtos** (só Administrador): todos os produtos, com preço, estoque e estoque mínimo.

O Excel é gerado com o **ClosedXML 0.105.1** (licença MIT; as dependências são MIT e a SixLabors.Fonts 1.0.0 é Apache-2.0; roda no .NET 8 pelo .NET Standard 2.0/2.1). O CSV continua com o `GeradorCsv` que já existia: não usamos o CsvHelper porque o gerador próprio tem poucas linhas, já estava testado e é mais fácil de explicar.

### Caminho da requisição

```
MenuExportar → "Excel (.xlsx)"
  → vendaService.exportar(filtro, 'xlsx') → baixarArquivo()      a mesma função de download do CSV e do PDF
  → GET /api/vendas/exportar?de=&ate=&status=&forma=&busca=&formato=xlsx
  → ExportacaoService.Vendas(filtro, formato)                    formato vazio ou "csv": o CSV de antes
  → ExcelService.Vendas(vendas, de, ate)
  ← File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "vendas_2026-12-03_a_2026-12-09.xlsx")
```

Clientes e produtos seguem o mesmo caminho por `GET /api/clientes/exportar?formato=` e `GET /api/produtos/exportar?formato=`. Os arquivos levam a data no nome: `clientes_2026-12-11.xlsx`, `produtos_2026-12-11.csv`. Um formato desconhecido dá 400.

### Formatação da planilha

| Detalhe | Como |
|---|---|
| Cabeçalho em negrito na cor da marca | Fundo `#C2410C`, letra branca |
| Cabeçalho sempre visível | `SheetView.FreezeRows(1)` (linha congelada) |
| Filtro automático | `SetAutoFilter()` no cabeçalho e nas linhas de dados |
| Largura das colunas | `AdjustToContents()` com folga para a setinha do filtro e limite de 45 |
| Valores como **número** | A célula recebe o `decimal`, com o formato `"R$" #,##0.00`: o Excel em português mostra `R$ 1.234,56` e deixa somar |
| Datas como **data** | A célula recebe o `DateTime`, com o formato `dd/mm/aaaa` (e `dd/mm/aaaa hh:mm` nos horários) |
| Linha de totais | Fórmula `SUM(...)`, que o Excel em português mostra como **SOMA**. O arquivo já sai com o resultado calculado (`EvaluateFormulasBeforeSaving`) |
| Aba **Resumo** (vendas) | Vendas pagas e faturamento por forma de pagamento, total, ticket médio (fórmula) e as canceladas e estornadas à parte |
| Texto do usuário | Vai sempre como texto: um nome começando com `=` não vira fórmula, e telefone, CPF e CEP não perdem o zero da frente |

Na aba **Vendas**, a linha de totais se chama **"Soma das linhas"**, porque soma tudo o que foi filtrado (inclusive canceladas). O **faturamento** (só vendas pagas, a regra do Painel) fica na aba **Resumo**.

### Testado

- **Pela API:** no período de 03/12 a 09/12, a aba Resumo dá 248 vendas pagas e R$ 9.879,00, igual ao Painel de 7 dias e ao PDF do resumo no mesmo período. Lido com o `openpyxl`: duas abas; cabeçalho em negrito com fundo `C2410C`; linha 1 congelada; filtro em `A1:M273`; Data e horários como data; Ficha e Itens como número inteiro; Total como número com o formato de real; a linha de totais com `SUM` e o resultado já salvo. Clientes (6) e produtos (8, com o total do estoque) saem em xlsx e csv; os CSVs têm BOM e `;`. O Caixa recebe 403 nos produtos; formato inválido dá 400; o CSV de vendas e o das perdas continuam iguais.
- **No navegador (Chromium, automatizado):** o Administrador baixa Excel e CSV em Vendas, Clientes e Produtos; o Caixa baixa os clientes e vê Excel e CSV em Vendas, sem o PDF. Nenhum erro no console.

### Perguntas prováveis do professor

1. **"Por que o valor vai como número na célula, e não como o texto 'R$ 37,00'?"** Porque texto o Excel não soma, não ordena do jeito certo e não usa em gráfico. A célula guarda `37` e o formato `"R$" #,##0.00` só muda a exibição. Com isso a SOMA, o filtro e a ordenação funcionam, e cada computador mostra o valor no formato da sua região.
2. **"Se já existia o CSV, por que o Excel?"** O CSV é só texto: o Excel adivinha os tipos e não guarda formatação nem fórmulas. O .xlsx sai pronto para o dono usar, com cabeçalho congelado, filtro, valores em reais, total com SOMA e a aba Resumo. O CSV continua lá para quem quer importar os dados em outro sistema.
