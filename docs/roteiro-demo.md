# Roteiro da demonstração: Sabor e Brasa

Apresentação em 16/12/2026. Roteiro de cerca de **15 minutos**, na ordem pedida pelo curso: login, cadastros, venda, dashboard e extras.
Em cada passo, o que **fazer**, o que **mostrar** e uma frase para **dizer**.

Os passos 1 a 7 foram executados de ponta a ponta no navegador em 09/12/2026, com o banco recém-criado pelo seed, exatamente como estão escritos (28 conferências, sem erros). O passo 7 usa a ficha 7 e o passo 4 usa a ficha 15. Se você mexer nelas no ensaio, recrie o banco antes de apresentar.

---

## 1. Na véspera (15/12)

- [ ] `git pull` na pasta do projeto e conferir que o `git status` está limpo.
- [ ] **Testar o e-mail na rede da sala** (ou num celular roteando internet), se for usar o Gmail:
  - no `Minhapi/appsettings.Development.json`, deixar `Email:Modo = "Smtp"`, a senha de app em `Email:Senha` e o seu e-mail em `Autenticacao:EnviarCodigoPara` e em `Email:EmailAdministrador`. Os dois são obrigatórios: sem eles, o código e os alertas vão para o domínio `churrascaria.com`, que existe e é de outra pessoa;
  - fazer um login de Administrador e conferir que o código chegou.
- [ ] Ensaiar o roteiro inteiro uma vez, cronometrando.
- [ ] Gerar um dump do banco depois do ensaio, como reserva extra (comando no README, seção "Banco de demonstração").
- [ ] Pausar as atualizações do Windows por 7 dias (Configurações → Windows Update).
- [ ] Desligar as notificações (modo "Não incomodar").
- [ ] Separar os slides e deixar este roteiro impresso ou num celular.

## 2. No dia, antes de começar (10 minutos)

1. **Banco com dados de hoje.** Na pasta `Minhapi`, rode `dotnet ef database drop -f` e depois `dotnet run --launch-profile http`. O seed cria 30 dias de vendas até hoje e deixa:
   - o caixa de hoje aberto, já com uma sangria de R$ 100,00;
   - a **ficha 7** aberta;
   - a **ficha 15** já apresentada, com cliente.

   O roteiro usa os três.
2. Conferir no console da API:
   - `E-mail: modo Smtp (...)` ou `modo Log`;
   - `Now listening on: http://localhost:5085`.
3. Em outro terminal: `cd Frontend/frontend` e `npm run dev`.
4. **Duas janelas do navegador.** Use uma normal e uma **InPrivate** (Ctrl+Shift+N no Edge). O login fica guardado no navegador: duas abas comuns dividiriam o mesmo usuário.
   - **Janela A (normal):** Administrador, na tela Painel.
   - **Janela B (InPrivate):** Caixa, na tela Atendimento.

   Coloque uma ao lado da outra (Windows + seta).
5. Zoom do navegador em 110% ou 125%, para a turma enxergar.
6. Deixar o console da API visível numa terceira área, ou a um Alt+Tab de distância (é onde aparece o código no modo Log).
7. Ter o Excel aberto (para o CSV).

---

## 3. A demonstração

### Passo 1: Login e perfis (2 min), obrigatória 1

| Fazer | Mostrar |
|---|---|
| Janela A: login `admin@churrascaria.com` / `123456` | A tela pede o **código de 6 dígitos** |
| Abrir o e-mail (ou o console da API) e digitar o código | O Painel abre |
| Janela B: login `caixa@churrascaria.com` / `123456` | O Caixa entra direto, e o menu não tem Painel, Produtos, Estoque nem Configurações |
| Janela B: digitar `localhost:5173/painel` na barra | Tela de acesso negado |

> **Dizer:** "O login devolve um token JWT com o perfil dentro. O front esconde os menus, mas quem protege de verdade é a API: se o Caixa chamar uma rota do dono, recebe 403. O Administrador ainda confirma com um código por e-mail, que no banco fica só como hash e vale 10 minutos."

### Passo 2: Cadastros (3 min), obrigatórias 2 e 3

| Fazer | Mostrar |
|---|---|
| Janela A → **Produtos** → aba **Bebidas** → **＋ Novo produto** | Modal de produto |
| Nome "Suco de laranja", preço 8, estoque inicial 20, mínimo 5 → **Enviar foto** (uma imagem JPG ou PNG) → **Salvar** | O cartão aparece com a foto |
| **Clientes** → **＋ Novo cliente** → seu nome, um telefone e **o seu e-mail** → **Salvar** | O cliente aparece na lista (busca por nome, telefone ou e-mail) |

> **Dizer:** "A foto vai por upload. A API confere a extensão e o tamanho (até 5 MB) e grava com um nome novo. Nada é excluído: produto e cliente com histórico são desativados."

### Passo 3: Venda com cliente (4 min), obrigatória 4 e regra 3

| Fazer | Mostrar |
|---|---|
| Janela B (Caixa): **F2** → ficha `30` → **Enter** | Novo atendimento `#0xx · Ficha 30` |
| **Refeição no local** → contar **4** proteínas → **Adicionar refeição** | A prévia mostra "Inclui 3 · No prato 4 · 1 extra"; a conta ganha a refeição e a "Proteína extra" |
| Clicar 2 vezes em **Refrigerante lata** | Total **R$ 37,00** (20 + 5 + 12) |
| Clicar em **Balcão ✎** → escolher o cliente que você cadastrou | O nome dele aparece no lugar de Balcão |
| **Enter** (Receber) → **1** (Dinheiro) → digitar `50` → **Enter** | Aviso "pago: R$ 37,00 · Troco **R$ 13,00**" |
| No aviso, clicar em **Comprovante (PDF)** e abrir o arquivo | Cabeçalho Sabor e Brasa, os itens com a proteína extra abaixo da refeição, recebido R$ 50,00 e troco R$ 13,00 |
| Olhar a **janela A** (Painel), sem clicar em nada | Aviso "ao vivo" e o faturamento muda sozinho |
| Abrir o e-mail (ou o console da API) | Comprovante da venda, com os itens e o troco |

> **Dizer:** "O navegador só manda *o que* foi lançado: quantas proteínas, qual bebida, quanto o cliente entregou. Preço, total e troco são calculados no servidor. Cada mudança roda numa transação que trava a venda, e o estoque baixa com um UPDATE que só acontece se ainda houver unidades."

### Passo 4: Cancelamento com senha e "Perdas de hoje" (2 min)

| Fazer | Mostrar |
|---|---|
| Janela B: na lista, abrir a **ficha 15** (já apresentada) → **Cancelar atendimento** | Modal pede motivo **e** e-mail e senha do Administrador |
| Primeiro, uma senha errada | Erro dentro do modal, e o Caixa continua logado |
| Depois, motivo "Cliente desistiu", `admin@churrascaria.com` / `123456` | O atendimento sai da lista |
| Janela A: rolar até **⚠️ Perdas de hoje** | O cancelamento aparece com o operador, o valor, o motivo e quem autorizou |

> **Dizer:** "A senha do dono vai junto com a ação e a API confere na mesma requisição; nada fica guardado no navegador. A venda não é apagada: ela fica com o status Cancelada, e por isso aparece nas perdas."

### Passo 5: Painel (2 min), obrigatória 5

Mostrar na janela A:
- os cartões: faturamento, vendas, ticket médio, refeições, proteínas extras, bebidas e atendimentos em andamento;
- o cartão do **caixa**, com o esperado em dinheiro;
- o gráfico de faturamento por dia (trocar o período para **30 dias**) e o de formas de pagamento;
- **Estoque baixo** (água com gás e suco natural estão abaixo do mínimo no seed).

> **Dizer:** "Todos os números vêm prontos da API: o repository busca as vendas do período no MySQL e o service soma e agrupa. O front só desenha (com Recharts)."

### Passo 6: Exportações: CSV, Excel e PDF (3 min), extras

Janela A → **Vendas** → **⬇ Exportar ▾** → **CSV** → abrir o arquivo no Excel: acentos certos, valores com vírgula, uma coluna por campo. O arquivo leva o que está filtrado na tela (o padrão é hoje). Para um arquivo maior, mude o período antes de exportar.

Ainda em **Vendas**: período **Últimos 7 dias** → **⬇ Exportar ▾** → **PDF (resumo do período)** → abrir o PDF e comparar o faturamento com o **Painel** de 7 dias: os números são os mesmos. Depois clicar numa venda **Estornada** → **Comprovante (PDF)**: o selo vermelho "ESTORNADA" mostra a data, o motivo e quem autorizou.

Ainda em **Vendas**, com os mesmos 7 dias: **⬇ Exportar ▾** → **Excel (.xlsx)** → abrir no Excel. Mostrar o cabeçalho congelado (rolar para baixo), o filtro na coluna Status, um valor somado com a seleção (barra de status do Excel) e a aba **Resumo**: o faturamento é o mesmo do Painel e do PDF. Em **Produtos**, **Exportar** → **Excel** traz o estoque de cada bebida.

> **Dizer (Excel):** "No Excel o valor vai como número de verdade, com o formato de real só na exibição. Por isso a SOMA funciona. A linha de totais é uma fórmula, e o arquivo é gerado na API com o ClosedXML, que tem licença MIT."

> **Dizer (PDF):** "O PDF é gerado na API com a QuestPDF, a partir das mesmas consultas do Painel, por isso os totais batem. O navegador baixa pelo axios, que leva o token, e o Caixa que tentar a URL do resumo recebe 403."

> **Dizer:** "O arquivo sai com ponto e vírgula, vírgula decimal e o marcador UTF-8 que o Excel brasileiro espera. Um nome que começa com `=` é neutralizado, para não virar fórmula."

### Passo 7: Caixa e fechamento cego (3 min)

| Fazer | Mostrar |
|---|---|
| Janela B → **Caixa** | Caixa aberto, sangria do seed (R$ 100,00) e lançamentos **sem valores** |
| **− Sangria** → R$ 50,00, motivo "Depósito no banco" | Passa sem senha (total R$ 150,00) |
| **− Sangria** → digitar R$ 100,00 | Aparece o bloco do Administrador: o total passaria do limite de R$ 200,00 |
| Fechar o modal. Em **Atendimento**, abrir a **ficha 7** → **Enter** (Receber) → **2** (Pix) → **Enter** | Agora não há atendimentos em andamento |
| **Caixa** → **Fechar caixa** → digitar um valor contado (ex.: `300`) → **Confirmar e fechar** | Só agora aparecem o **esperado**, a **diferença** e a conta que levou ao esperado |
| Janela A → **Caixa** → histórico → clicar no caixa de hoje | O dono vê o mesmo resultado, gravado |
| Janela B → **Atendimento** → **F2** | "Caixa fechado": não abre atendimento. **Abrir caixa** → saldo inicial 100 |

> **Dizer:** "Fechamento cego: quem conta a gaveta não sabe quanto deveria ter, então não dá para 'ajustar' a contagem. O esperado nem chega ao navegador do operador antes do fechamento: a API não manda. Os valores ficam gravados (congelados)."

### Passo 8: Revisão de código ao vivo (se pedirem)

Trechos curtos e fáceis de explicar (detalhes em `docs/guia-de-estudo.md`, seção 4):
1. `Minhapi/Services/VendaService.cs` → `AdicionarRefeicao`: a regra das proteínas extras.
2. `Minhapi/Services/VendaService.cs` → `Pagar`: o total vem do banco e o troco é calculado ali.
3. `Minhapi/Repositories/ProdutoRepository.cs` → `BaixarEstoque`: o UPDATE atômico.
4. `Minhapi/Services/Auth.Service.cs` → `Login` e `GerarToken`: BCrypt, perfil no token e 2FA.
5. `Frontend/frontend/src/services/api.ts`: o interceptor que põe o token em toda requisição.

---

## 4. Se algo der errado (planos B)

| Problema | O que fazer |
|---|---|
| O código do 2FA não chega (rede bloqueia o Gmail) | Trocar `Email:Modo` para `"Log"` no `appsettings.Development.json`, reiniciar a API (Ctrl+C e `dotnet run --launch-profile http`) e pegar o código no console |
| O 2FA atrapalha de vez | `Autenticacao:DoisFatoresAdministrador = false` e reiniciar a API: o Administrador entra só com a senha |
| "Sem conexão com o servidor" na tela | A API caiu ou não subiu: olhar o terminal dela e rodar de novo |
| A API não sobe: erro de conexão com o MySQL | Abrir `services.msc` e iniciar o serviço **MySQL80** |
| O banco ficou bagunçado depois do ensaio | Pare a API e escolha: (a) `dotnet ef database drop -f` e suba a API (1 minuto, dados com a data de hoje); (b) restaurar o dump (comando no README; as datas serão as do dia em que o dump foi gerado) |
| O front abre em outra porta ou dá erro de CORS | Outro Vite ficou aberto. Fechar os terminais antigos e rodar `npm run dev` de novo (a porta 5173 é fixa) |
| O indicador do painel fica em "Reconectando…" | F5 na janela do Administrador |
| O token expirou ("sessão" caiu) | Login de novo. Em Development, o token vale 8 horas |
| Algum passo trava na hora | Pular para o próximo e voltar no fim. Os passos são independentes, exceto o 7, que precisa da ficha 7 paga ou cancelada |

## 5. Checklist final (seção 9 do prompt mestre)

- [x] Clone limpo builda e roda seguindo só o README (testado em 09/12/2026)
- [x] O banco nasce do zero com um comando; dump salvo em `docs/banco/churrascaria-demo.sql` (restauração testada em 09/12/2026)
- [ ] Fluxo completo: login → cliente → produto com foto → comanda → Receber → pagamento → dashboard (passos 1 a 5)
- [ ] Pelo menos uma venda **com cliente cadastrado** (passo 3)
- [ ] Cancelamento com senha do Administrador aparecendo em "Perdas de hoje" (passo 4)
- [ ] Conferência da regra 3: R$ 37,00, troco R$ 13,00 (passo 3)
- [ ] Abertura, sangria e fechamento cego do caixa (passo 7)
- [ ] CSV abre certinho no Excel (passo 6)
- [ ] Excel de vendas abre com valores em número e a aba Resumo bate com o Painel (passo 6)
- [ ] Resumo em PDF bate com o Painel e o comprovante da venda estornada mostra o selo (passos 3 e 6)
- [ ] SignalR com duas janelas (passo 3, janela A)
- [ ] E-mail e 2FA testados **na rede da sala** dias antes; modo "Log" pronto como reserva
- [x] Token não expira durante a apresentação (8 horas em Development)
- [ ] Atualizações do Windows pausadas
- [x] Nenhum segredo no repositório público: o histórico do GitHub começa limpo e cada commit foi conferido antes do push
