# Slides da apresentação: Sabor e Brasa (16/12/2026)

11 slides, cerca de 14 minutos: 7 de slides e 7 de demonstração. Depois vem a revisão de código (seção final).
Em cada slide, **Na tela** é o texto do slide e **Você fala** é o que dizer. Fale com as suas palavras: o texto é um guia, não para ler.

| # | Slide | Tempo |
|---|---|---|
| 1 | Capa | 0:30 |
| 2 | O problema | 1:00 |
| 3 | A solução | 1:00 |
| 4 | Tecnologias | 0:45 |
| 5 | Arquitetura | 1:15 |
| 6 | Funcionalidades obrigatórias | 0:45 |
| 7 | Extras | 0:45 |
| 8 | Segurança | 1:15 |
| 9 | Demonstração | 7:00 |
| 10 | Aprendizados | 1:00 |
| 11 | Obrigado: perguntas e código | — |

---

## Slide 1: Capa

**Na tela**
- **Sabor e Brasa**
- Sistema de gestão para churrascaria self-service
- Seu nome · Curso · SENAI · 16/12/2026

**Você fala**
> "Boa tarde. Eu sou o [nome] e vou apresentar o Sabor e Brasa, um sistema de gestão para uma churrascaria self-service: do atendimento no balcão até o painel do dono."

---

## Slide 2: O problema

**Na tela**
- Cobrança por refeição **e** por proteína extra
- Conta feita de cabeça: erro no total e no troco
- Cancelamentos e descontos sem controle
- O dono não sabe quanto vendeu até fechar o dia
- Caixa conferido "no olho"

**Você fala**
> "Numa churrascaria self-service o cliente paga a refeição, que já inclui algumas proteínas, e paga à parte cada proteína a mais. Quando isso é feito de cabeça, erra-se no total e no troco. Um cancelamento ou um item tirado da conta não deixa rastro. E o dono só descobre quanto vendeu, e se o dinheiro do caixa bate, no fim do dia."

---

## Slide 3: A solução

**Na tela**
- Atendimento por comanda: o sistema calcula tudo
- Ações sensíveis só com a senha do dono
- Painel que atualiza **ao vivo**
- Caixa com fechamento **cego**
- Nada é apagado: tudo fica registrado

**Você fala**
> "O caixa abre um atendimento, informa quantas proteínas o cliente pegou, e o sistema calcula as extras, o total e o troco. Cancelar, estornar ou tirar um item depois de apresentar a conta exige o e-mail e a senha do dono, e o sistema registra quem pediu e quem autorizou. O dono acompanha tudo num painel que atualiza sozinho. No fim do dia o operador conta o dinheiro sem saber quanto deveria ter: é o fechamento cego."

---

## Slide 4: Tecnologias

**Na tela**
- **Backend:** C# · ASP.NET Core 8 · Entity Framework Core · MySQL 8
- **Frontend:** React · TypeScript · Vite · axios · Recharts
- **Bibliotecas:** JWT · BCrypt · SignalR · MailKit · QuestPDF · ClosedXML

**Você fala**
> "A API é em C# com ASP.NET Core 8, e o acesso ao MySQL é pelo Entity Framework. O front é React com TypeScript. Para segurança usei JWT e BCrypt; para o tempo real, SignalR; para e-mail, MailKit; e para os arquivos, QuestPDF no PDF e ClosedXML no Excel."

---

## Slide 5: Arquitetura

**Na tela**
```
React (navegador)
   │ HTTP + JSON, com o token JWT
   ▼
API .NET 8
   Controller  → recebe o pedido e responde
   Service     → regras de negócio
   Repository  → consultas ao banco
   ▼
MySQL 8: 11 tabelas criadas por migrations
```

**Você fala**
> "O sistema tem três camadas. O controller só recebe o pedido HTTP e devolve a resposta. O service tem as regras: calcular, validar, abrir transação. O repository é o único que fala com o banco. As tabelas são criadas por migrations: com o banco vazio, basta subir a API que ele nasce com as tabelas e os dados de exemplo."

---

## Slide 6: Funcionalidades obrigatórias

**Na tela**
- ✔ Login com JWT e rotas protegidas
- ✔ Cadastro de clientes
- ✔ Cadastro de produtos com foto
- ✔ Vendas com clientes e produtos
- ✔ Painel com dados reais
- ✔ Banco MySQL completo

**Você fala**
> "Os seis itens obrigatórios estão feitos e vou mostrar todos na demonstração. Um detalhe: clientes e produtos não são apagados, são desativados. Um produto que já foi vendido precisa continuar no histórico."

---

## Slide 7: Extras

**Na tela**
- **Tempo real (SignalR):** o painel muda sozinho a cada venda
- **2FA:** código por e-mail no login do dono
- **E-mail na venda:** comprovante e alertas para o dono
- **PDF:** comprovante da venda e resumo do período
- **Excel e CSV:** vendas, clientes e produtos
- Além disso: caixa (abertura, sangria, fechamento cego) e estoque

**Você fala**
> "Fiz seis extras. Os dois mais difíceis: o painel em tempo real com SignalR e a confirmação do login do dono por um código enviado por e-mail. Também há e-mail na venda, comprovante e resumo em PDF, e exportação para Excel e CSV. E, como regra do negócio, o controle de caixa e de estoque."

---

## Slide 8: Segurança

**Na tela**
- Senha guardada só como **hash** (BCrypt)
- Token JWT com o perfil: **Caixa** ou **Administrador**
- Toda rota exige login; rotas do dono exigem o perfil
- Preço, total e troco calculados **no servidor**
- Estoque e venda protegidos contra cliques simultâneos
- Senhas e chaves **fora do Git**

**Você fala**
> "A senha nunca fica no banco, só o hash. Depois do login a API entrega um token assinado com o perfil do usuário, e toda rota exige esse token: o Caixa que tentar abrir o painel recebe 403. O navegador nunca manda preço nem total, só o que foi lançado; o servidor calcula. Se dois caixas venderem a última lata ao mesmo tempo, o banco deixa só um. E as senhas e chaves ficam num arquivo que não vai para o GitHub."

---

## Slide 9: Demonstração

**Na tela**
- Login (com o código do dono)
- Cadastros
- Venda com cliente: R$ 37,00, troco R$ 13,00
- Painel ao vivo
- Cancelamento com senha
- PDF e Excel

**Você fala**
> "Agora vou mostrar funcionando. Tenho duas janelas: à esquerda o dono, à direita o caixa."

**Passo a passo (7 min)**

| Tempo | Fazer | Mostrar |
|---|---|---|
| 1:00 | Janela A: login do Administrador → digitar o código do e-mail. Janela B: login do Caixa | O dono passa pelo código e o Caixa entra direto, com menos menus |
| 1:00 | Janela A: **Clientes** → cadastrar um cliente. **Produtos** → mostrar um produto com foto | Cadastro e upload de imagem |
| 2:00 | Janela B: **F2** → ficha 30 → Refeição no local com **4** proteínas → 2 latas → vincular o cliente → **Receber** → Dinheiro, R$ 50 | Total **R$ 37,00**, troco **R$ 13,00**; clicar em **Comprovante (PDF)** no aviso |
| 0:30 | Olhar a janela A, sem clicar | O aviso "ao vivo" e o faturamento mudando sozinho |
| 1:30 | Janela B: abrir outro atendimento com um item → **Cancelar** → pedir a senha do dono | Sem a senha não cancela; o cancelamento aparece em **Perdas de hoje** no painel |
| 1:00 | Janela A: **Vendas** → **Exportar** → **Excel** e **PDF (resumo)** | Valores como número, a aba Resumo e o PDF com o mesmo faturamento do painel |

Se sobrar tempo: o fechamento cego na tela **Caixa**. Se algo falhar, use os planos B da seção 4 do `docs/roteiro-demo.md`.

---

## Slide 10: Aprendizados

> Adapte com o que foi verdade para você: o professor percebe quando o aprendizado é real.

**Na tela**
- Separar em camadas deixa o código fácil de achar e de mudar
- Nunca confiar no que vem do navegador
- Pensar em dois usuários fazendo a mesma coisa ao mesmo tempo
- Segredo não vai para o Git
- Documentar enquanto faz

**Você fala**
> "Aprendi que separar em camadas não é burocracia: quando uma regra mudava, eu sabia exatamente onde mexer. Aprendi a não confiar no navegador, porque qualquer um pode mandar o que quiser pela API. Aprendi a pensar em concorrência: dois caixas vendendo a última lata. Aprendi a manter senhas fora do repositório. E documentar enquanto fazia me ajudou a explicar o sistema hoje."

---

## Slide 11: Obrigado

**Na tela**
- **Obrigado!**
- Perguntas?
- Código: github.com/caiozeraaa/C-digobemfeito

**Você fala**
> "Obrigado. Fico à disposição para perguntas, e posso abrir qualquer parte do código."

---

## Depois da apresentação: revisão de código

O professor vai pedir para ver código. Deixe tudo pronto **antes** de começar:

- VS Code aberto na pasta do projeto, com zoom alto (**Ctrl +** umas três vezes) para o fundo da sala enxergar.
- As abas abaixo já abertas, nesta ordem.
- Atalhos: **Ctrl+P** abre um arquivo pelo nome; **Ctrl+Shift+O** pula para um método do arquivo; **F12** vai para a definição.

| Ordem | Arquivo → método | O que mostrar (até 1 min cada) |
|---|---|---|
| 1 | `Minhapi/Program.cs` | Injeção de dependência (`AddScoped`), JWT, a `FallbackPolicy` que exige login em tudo, a licença da QuestPDF |
| 2 | `Minhapi/Controllers/Venda.cs` → `Pagar` | O controller só chama o service; o `Executar` traduz erro em 400, 403, 404 ou 409 |
| 3 | `Minhapi/Services/VendaService.cs` → `AdicionarRefeicao` | `extras = Math.Max(0, proteínas - incluídas)`; refeição e proteína extra na mesma transação |
| 4 | `Minhapi/Services/VendaService.cs` → `Pagar` | Total somado no banco; troco = recebido − total; depois do `Commit`, o aviso ao painel e o e-mail |
| 5 | `Minhapi/Repositories/ProdutoRepository.cs` → `BaixarEstoque` | O UPDATE que só baixa se `estoque >= quantidade` |
| 6 | `Minhapi/Services/Auth.Service.cs` → `Login` e `GerarToken` | BCrypt, o perfil como claim, o desvio do dono para o 2FA |
| 7 | `Minhapi/Data/AppDbContext.cs` | Um mapeamento: nome de coluna, índice único, chave estrangeira |
| 8 | `Frontend/frontend/src/services/api.ts` | Os dois interceptors: token em toda requisição e logout no 401 |
| 9 | `Minhapi/Services/PdfService.cs` e `ExcelService.cs` | O PDF descrito em C#; no Excel, o valor como número e o formato de R$ |

Se pedirem algo fora da lista, diga onde está ("isso fica no `CaixaService`, deixa eu abrir") e use o **Ctrl+P**. As perguntas prováveis, com respostas, estão no `docs/guia-de-estudo.md` (seção 5) e no fim de cada seção do `docs/como-funciona.md`.
