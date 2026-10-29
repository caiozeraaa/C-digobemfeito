# Relatório: edição/exclusão de vendas e login com JWT

**Período:** commits de 16/10/2026 (`019586e`) e 21/10/2026 (`8aee54b`)
**Escopo:** edição e exclusão de vendas, e login com JWT

Na verificação de 23/10/2026, o **backend compila sem erros** (`dotnet build`) e o **frontend compila sem erros** (`tsc`). O funcionamento real não foi testado porque o MySQL estava desligado; por isso, as partes que dependem do banco estão marcadas como "não testado".

---

## Parte 1: editar e excluir vendas

### Backend

| Arquivo | O que foi feito |
|---|---|
| [Controllers/Venda.cs](../Minhapi/Controllers/Venda.cs) | Novas rotas `PUT /api/venda/{id}` (editar) e `DELETE /api/venda/{id}` (excluir). Os erros passaram a ser devolvidos como `{ message: "..." }`. |
| [Services/IVenda.Service.cs](../Minhapi/Services/IVenda.Service.cs) e [Services/Venda.Service.cs](../Minhapi/Services/Venda.Service.cs) | Novos métodos `Update` e `Delete`, com as regras de estoque |
| [Repositories/IVendaRepository.cs](../Minhapi/Repositories/IVendaRepository.cs) e [Repositories/VendaRepository.cs](../Minhapi/Repositories/VendaRepository.cs) | SQL de `UPDATE` e `DELETE`. A listagem passou a trazer também `cliente_id` e `produto_id`. |
| [Models/VendaDetalhada.cs](../Minhapi/Models/VendaDetalhada.cs) | Novos campos `ClienteId` e `ProdutoId` |
| [Repositories/IProdutoRepository.cs](../Minhapi/Repositories/IProdutoRepository.cs) e [Repositories/ProdutoRepository.cs](../Minhapi/Repositories/ProdutoRepository.cs) | Novo método `IncrementarEstoque`, que devolve unidades ao estoque |

**Regras de estoque implementadas:**

- **Excluir uma venda** devolve a quantidade vendida ao estoque do produto.
- **Editar com o mesmo produto** desconta só a **diferença**. Exemplo: de 5 para 6 unidades, desconta 1. Isso corrigiu o bug que recusava edições válidas.
- **Editar trocando de produto** devolve tudo ao produto antigo e desconta do novo.
- **O valor total é recalculado pela API**, e a data original da venda é mantida.
- **Transações:** criar, editar e excluir rodam dentro de uma transação (`TransactionScope`). A ideia é que, se um passo falhar, nada fique pela metade.

### Frontend

| Arquivo | O que foi feito |
|---|---|
| [services/vendaService.ts](../Frontend/frontend/src/services/vendaService.ts) | Novos métodos `editarVenda` e `excluirVenda` |
| [types/Venda.ts](../Frontend/frontend/src/types/Venda.ts) | `VendaDetalhada` ganhou `clienteId` e `produtoId` |
| [components/VendaList.tsx](../Frontend/frontend/src/components/VendaList.tsx) | Nova coluna "Ações" com os botões ✏️ editar e 🗑️ excluir |
| [components/VendaForm.tsx](../Frontend/frontend/src/components/VendaForm.tsx) | Modo edição: preenche o formulário, muda o título para "Editando Venda #0001" e troca os botões para "Atualizar" e "Cancelar Edição" |
| [pages/VendasPage.tsx](../Frontend/frontend/src/pages/VendasPage.tsx) | Controla qual venda está em edição e confirma antes de excluir |

---

## Parte 2: login com JWT

**Como funciona, em resumo:** o usuário digita email e senha; a API confere a senha e devolve um **token**, uma espécie de crachá digital válido por 60 minutos; o front guarda esse token e o envia junto em todo pedido seguinte.

### Backend

| Arquivo | O que faz |
|---|---|
| [Models/Usuario.cs](../Minhapi/Models/Usuario.cs) | Modelo do usuário: id, nome, email, hash da senha e se está ativo |
| [Models/LoginRequest.cs](../Minhapi/Models/LoginRequest.cs) e [Models/LoginResponse.cs](../Minhapi/Models/LoginResponse.cs) | O que o login **recebe** (email e senha) e o que **devolve** (token, nome e email) |
| [Repositories/IUsuarioRepository.cs](../Minhapi/Repositories/IUsuarioRepository.cs) e [Repositories/UsuarioRepository.cs](../Minhapi/Repositories/UsuarioRepository.cs) | Busca o usuário ativo pelo email na tabela `usuarios` |
| [Services/IAuth.Service.cs](../Minhapi/Services/IAuth.Service.cs) e [Services/Auth.Service.cs](../Minhapi/Services/Auth.Service.cs) | Confere a senha com **BCrypt** e gera o token **JWT** com nome, email e id do usuário |
| [Controllers/AuthController.cs](../Minhapi/Controllers/AuthController.cs) | Rota `POST /api/auth/login`: devolve 200 com o token, ou 401 se as credenciais forem inválidas |
| [Program.cs](../Minhapi/Program.cs) | Configura a validação do token (chave, emissor, público, validade), ativa `UseAuthentication` e `UseAuthorization`, e remove a linha duplicada do `IProdutoService` |
| [appsettings.json](../Minhapi/appsettings.json) | Nova seção `Jwt` com chave, emissor, público e tempo de expiração |
| [Minhapi.csproj](../Minhapi/Minhapi.csproj) | Novos pacotes: `BCrypt.Net-Next` e `Microsoft.AspNetCore.Authentication.JwtBearer` |

**Ponto de segurança positivo:** a senha nunca é comparada em texto puro, só pelo hash BCrypt. A mensagem de erro é a mesma para email inexistente e para senha errada ("Credenciais inválidas."), o que não revela quais emails existem.

### Frontend

| Arquivo | O que faz |
|---|---|
| [types/Auth.ts](../Frontend/frontend/src/types/Auth.ts) | Tipos do login e do usuário logado |
| [services/authService.ts](../Frontend/frontend/src/services/authService.ts) | Chama `POST /auth/login` |
| [context/AuthContext.tsx](../Frontend/frontend/src/context/AuthContext.tsx) | Guarda quem está logado e oferece `login`, `logout` e `isAuthenticated` para o app inteiro. Salva no `localStorage`, então o login sobrevive ao F5. |
| [services/api.ts](../Frontend/frontend/src/services/api.ts) | **Interceptor**: antes de cada pedido, coloca o token no cabeçalho `Authorization: Bearer ...` |
| [components/ProtectedDroute.tsx](../Frontend/frontend/src/components/ProtectedDroute.tsx) | "Porteiro" das telas: quem não está logado é mandado para `/login` |
| [pages/LoginPage.tsx](../Frontend/frontend/src/pages/LoginPage.tsx) | Tela de login com email, senha e mensagem de erro |
| [App.tsx](../Frontend/frontend/src/App.tsx) | Rota `/login` pública. Vendas, Produtos e Clientes protegidas. A Sidebar só aparece para quem está logado. |
| [components/Sidebar.tsx](../Frontend/frontend/src/components/Sidebar.tsx) | Rodapé com o nome do usuário e o botão "🚪 Sair" |

---

## O que ainda falta ou merece atenção

### Importante

1. **A API ainda não está protegida.** Nenhum controller tem `[Authorize]`, então qualquer pessoa consegue chamar `/api/produtos`, `/api/venda` etc. **sem token**. O login hoje só esconde as telas no front. Falta colocar `[Authorize]` nos controllers de Produto, Cliente, Venda e Funcionário, mas **não** no `AuthController`.
2. **A tabela `usuarios` não está no projeto.** Não há migration nem script para ela. Se ela não existir no banco, o login dá erro 500. A coluna `senha_hash` precisa receber o **hash BCrypt** da senha, não a senha pura. *(Não foi possível conferir no banco.)*
3. **As transações não foram testadas.** O `TransactionScope` envolve duas formas diferentes de acessar o banco: o Entity Framework (no estoque) e SQL direto (na venda). Essa combinação pode dar erro na hora de executar, mesmo compilando. É preciso testar criar, editar e excluir uma venda e conferir o estoque depois.

### Ajustes menores

4. **Mensagem de erro ao excluir venda:** a API agora devolve `{ message: "..." }`, mas a `VendasPage.tsx` (linha 42) mostra `error.response?.data` direto. O alerta vai aparecer como `[object Object]`. Use `.message`, como o `VendaForm` já faz.
5. **Destino depois do login:** o `/` leva para `/vendas`, mas o `LoginPage` manda para `/produtos`. É melhor escolher um destino só.
6. **Token vencido:** depois de 60 minutos o token expira, mas o front continua "logado". Quando o `[Authorize]` for colocado, as chamadas vão começar a dar 401. Vale um interceptor de **resposta** no `api.ts` que faça logout ao receber 401.
7. **URL fixa no `api.ts`:** a porta 5085 está certa, mas o `.env` (`VITE_API_URL`) deixou de ser usado. Melhor voltar para `import.meta.env.VITE_API_URL`.
8. **Nome do arquivo `ProtectedDroute.tsx`:** o "D" maiúsculo é erro de digitação. Funciona porque o import está igual, mas o certo é `ProtectedRoute.tsx`.
9. **Visual do login:** a tela usa `style` inline e não segue o CSS das outras. Dá para reaproveitar as classes `form-card`, `campo` e `btn btn-primario`.

---

## Como testar tudo

1. Ligar o MySQL no XAMPP e confirmar que a tabela `usuarios` existe e tem um usuário com senha em hash BCrypt.
2. Rodar `dotnet watch run` em `Minhapi` e testar o `POST /api/auth/login` no Swagger.
3. Rodar `npm run dev` em `Frontend/frontend`, fazer o login, navegar pelas telas e clicar em Sair.
4. Em Vendas: criar, editar (mesmo produto e outro produto) e excluir uma venda, conferindo o estoque em Produtos a cada passo.
