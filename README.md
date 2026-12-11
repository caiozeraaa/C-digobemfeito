# Sabor e Brasa: Sistema de Gestão para Churrascaria

Sistema web de atendimento, caixa e estoque para uma churrascaria self-service que cobra por refeição e por proteína.
Trabalho final do curso de Desenvolvimento Full-Stack (SENAI).

**O que o sistema faz:**
- login com JWT e dois perfis (Administrador e Caixa);
- cadastros de produtos (com foto) e de clientes;
- atendimento completo (lançar, receber, pagar, remover, cancelar, estornar) com atalhos de teclado, e histórico de vendas;
- painel do dono: faturamento, ticket médio, formas de pagamento, estoque baixo, perdas do dia e situação do caixa;
- caixa com abertura, sangria, suprimento e fechamento cego; estoque de bebidas com histórico; configurações.

**Extras:** comprovante da venda e resumo do período em PDF (QuestPDF), exportação de vendas, clientes e produtos em Excel (.xlsx, com ClosedXML) e CSV, exportação das perdas em CSV, painel em tempo real com SignalR, e-mail na venda (comprovante para o cliente e alertas para o dono) e confirmação do login do Administrador por código enviado por e-mail (2FA).

## Tecnologias

| Parte | Tecnologia |
|---|---|
| Backend (`/Minhapi`) | .NET 8 (ASP.NET Core Web API), Entity Framework Core 8 + Pomelo (MySQL), JWT, BCrypt, SignalR, MailKit (e-mail) |
| Frontend (`/Frontend/frontend`) | React 19 + TypeScript + Vite, axios, React Router, Recharts, SignalR |
| Banco | MySQL Community Server 8 |

## Pré-requisitos

- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js](https://nodejs.org/) 20 ou mais novo
- MySQL Community Server 8 rodando como serviço do Windows (porta 3306)
- Ferramenta do Entity Framework, para recriar o banco e criar migrations: `dotnet tool install --global dotnet-ef --version 8.0.23`

## 1. Preparar o banco (só na primeira vez)

Entre no MySQL como `root` e crie um usuário só para o sistema. Troque `SUA_SENHA` por uma senha sua:

```sql
CREATE USER 'churrascaria'@'localhost' IDENTIFIED BY 'SUA_SENHA';
GRANT ALL PRIVILEGES ON churrascaria.* TO 'churrascaria'@'localhost';
```

O banco `churrascaria` **não precisa ser criado à mão**: a API cria o banco e as tabelas ao iniciar.

## 2. Configurar o backend

Os segredos (senha do banco e chave do JWT) **não ficam no Git**. Copie o arquivo de exemplo e preencha:

```bash
cd Minhapi
cp appsettings.Example.json appsettings.Development.json
```

No `appsettings.Development.json`:
- `ConnectionStrings:DefaultConnection`: coloque a senha do usuário `churrascaria`.
- `Jwt:Key`: coloque uma chave aleatória com **pelo menos 32 caracteres**.

## 3. Rodar

Em um terminal, o backend:

```bash
cd Minhapi
dotnet run --launch-profile http
```

A API sobe em `http://localhost:5085` e o Swagger em `http://localhost:5085/swagger`.
Em Development, ao iniciar, ela **aplica as migrations** (criando o banco do zero se preciso) e **cadastra os dados iniciais**, sem duplicar: usuários, produtos com foto, clientes e 30 dias de vendas de exemplo para o painel. Para recomeçar com dados novos, pare a API, rode `dotnet ef database drop -f` (dentro de `Minhapi`) e suba a API de novo.

Em outro terminal, o frontend:

```bash
cd Frontend/frontend
npm install
npm run dev
```

O front abre em `http://localhost:5173`. A porta é fixa, porque o CORS da API libera só ela.
Se a API estiver em outro endereço, copie `Frontend/frontend/.env.example` para `Frontend/frontend/.env` e ajuste `VITE_API_URL`.

## E-mail (opcional)

Por padrão o e-mail fica no **modo Log**: nada é enviado, e cada e-mail (comprovante da venda, alerta de cancelamento ou estorno) aparece completo no console da API. O sistema funciona inteiro assim.

Para enviar de verdade pelo Gmail:
1. Use uma conta do Gmail **só para o projeto** e ative a **verificação em duas etapas** nela.
2. Em https://myaccount.google.com/apppasswords, crie uma **senha de app** (16 letras).
3. No `Minhapi/appsettings.Development.json` (que não vai para o Git), preencha:

```json
"Email": {
  "Modo": "Smtp",
  "Usuario": "conta.do.projeto@gmail.com",
  "Senha": "a senha de app, sem espaços",
  "Remetente": "conta.do.projeto@gmail.com",
  "EmailAdministrador": "o seu e-mail (recebe os alertas)"
}
```

4. Preencha também `Autenticacao:EnviarCodigoPara` com o seu e-mail (veja "Código de acesso do Administrador" abaixo).
5. Reinicie a API. O console mostra `E-mail: modo Smtp (smtp.gmail.com:587)`.

> **Atenção:** no modo Smtp, `Email:EmailAdministrador` e `Autenticacao:EnviarCodigoPara` precisam ter o **seu** e-mail. Os usuários do seed usam o domínio `churrascaria.com`, que **existe e é de outra pessoa** (só as caixas `admin@` e `caixa@` são inventadas). Com um desses campos vazio ou com um endereço `@churrascaria.com`, o código do 2FA ou os alertas são enviados para esse domínio de terceiros.

Os clientes de exemplo usam e-mails `@example.com`, que não entregam para ninguém. Para ver um comprovante chegando, cadastre um cliente com o seu e-mail e faça uma venda para ele.

### Código de acesso do Administrador (2FA)

O login do **Administrador** pede, depois da senha, um **código de 6 dígitos enviado por e-mail** (vale 10 minutos, no máximo 5 tentativas, uso único). O Caixa entra direto.

- **No modo Log**, o código aparece no console da API: procure por `Seu código de acesso ao Sabor e Brasa é:`.
- **No modo Smtp**, o código vai para o e-mail do usuário, `admin@churrascaria.com`. Essa caixa é inventada, mas o domínio `churrascaria.com` existe e é de outra pessoa. Por isso, **sempre** mande o código para a sua caixa de entrada:

```json
"Autenticacao": {
  "EnviarCodigoPara": "seu.email@gmail.com"
}
```

- **Reserva da apresentação:** `"DoisFatoresAdministrador": false` na seção `Autenticacao` desliga o 2FA (o Administrador volta a entrar só com a senha).

## Banco de demonstração (dump)

`docs/banco/churrascaria-demo.sql` é uma cópia do banco com os dados de exemplo, gerada pelo `mysqldump`. É a reserva da apresentação: volta o banco a um estado conhecido em segundos.

Para **restaurar**, pare a API e, na pasta raiz do projeto, rode no PowerShell (a senha pedida é a do usuário `churrascaria`):

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u churrascaria -p -e "source docs/banco/churrascaria-demo.sql"
```

O arquivo apaga e recria o banco `churrascaria` inteiro (tabelas, dados e o registro das migrations). Depois é só subir a API: ela não recria nem duplica nada.

Para **gerar um dump novo** do banco atual (por exemplo, na véspera da apresentação):

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysqldump.exe" -u churrascaria -p --databases churrascaria --add-drop-database --single-transaction --no-tablespaces --set-gtid-purged=OFF --default-character-set=utf8mb4 --skip-dump-date --result-file=docs/banco/churrascaria-demo.sql
```

Use `--result-file` em vez de `>`: no PowerShell 5, o `>` grava o arquivo em UTF-16, e o MySQL não consegue ler.

As datas do dump são as do dia em que ele foi gerado (o seed cria 30 dias de vendas até "hoje" e deixa o caixa daquele dia aberto). Para ter vendas com a data de hoje, recrie o banco com o seed (`dotnet ef database drop -f` e suba a API). As fotos dos produtos não ficam no dump: as do seed são copiadas de `Minhapi/SeedData/fotos` quando a API sobe.

## Usuários de teste

Criados automaticamente pelo seed, **só no ambiente de desenvolvimento**:

| Perfil | E-mail | Senha |
|---|---|---|
| Administrador | admin@churrascaria.com | 123456 |
| Caixa | caixa@churrascaria.com | 123456 |

O Administrador confirma o login com o código do e-mail (veja "Código de acesso do Administrador" acima).

## Estrutura

```
Minhapi/             API .NET (Controller → Service → Repository), migrations em Minhapi/Migrations
Frontend/frontend/   aplicação React + TypeScript
docs/
  como-funciona.md   cada parte do sistema: caminho da requisição, regras e perguntas prováveis
  guia-de-estudo.md  o que estudar para explicar o código na apresentação
  roteiro-demo.md    passo a passo da demonstração, preparação e planos B
  banco/             dump do banco com os dados de demonstração
```

## Licença

MIT. Veja [LICENSE](LICENSE).
