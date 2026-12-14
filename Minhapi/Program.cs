// program.cs: o arquivo que liga a api. ele configura tudo e depois coloca o servidor no ar.

// "using" traz bibliotecas para dentro do arquivo, para nao precisar escrever o nome completo
// entity framework core: conversa com o banco de dados
using Microsoft.EntityFrameworkCore;
// autenticacao com token jwt
using Microsoft.AspNetCore.Authentication.JwtBearer;
// regras de autorizacao (quem pode acessar o que)
using Microsoft.AspNetCore.Authorization;
// classes para validar o token (chave, emissor, validade)
using Microsoft.IdentityModel.Tokens;
// serve arquivos de uma pasta (as fotos dos produtos)
using Microsoft.Extensions.FileProviders;
// encoding: transforma texto em bytes (usado na chave do jwt)
using System.Text;
// as pastas do proprio projeto: banco, hub do signalr, repositorios e servicos
using Minhaapi.Data;
using Minhaapi.Hubs;
using Minhaapi.Repositories;
using Minhaapi.Services;

// cria o "construtor" da aplicacao: le o appsettings e prepara a lista de servicos
var builder = WebApplication.CreateBuilder(args);

// licenca gratuita (community) da biblioteca questpdf, que gera os pdfs.
// vale para uso individual, aprendizado e codigo aberto: e o caso deste trabalho (repositorio mit).
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

// liga o swagger: a pagina /swagger que lista e testa todas as rotas da api
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// liga os controllers (as classes da pasta controllers, onde ficam as rotas)
builder.Services.AddControllers();

// ===== 1. injecao de dependencia =====
// cada linha diz: "quando alguem pedir a interface, entregue esta classe".
// addscoped = uma instancia nova por requisicao http.
// assim o controller recebe o service pronto no construtor e nunca usa "new".
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IVendaRepository, VendaRepository>();
builder.Services.AddScoped<IVendaService, VendaService>();
builder.Services.AddScoped<IAutorizacaoService, AutorizacaoService>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICodigoVerificacaoRepository, CodigoVerificacaoRepository>();
builder.Services.AddScoped<IProdutoRepository, ProdutoRepository>();
builder.Services.AddScoped<IProdutoService, ProdutoService>();
builder.Services.AddScoped<IFotoService, FotoService>();
builder.Services.AddScoped<IPainelRepository, PainelRepository>();
builder.Services.AddScoped<IPainelService, PainelService>();
builder.Services.AddScoped<IExportacaoService, ExportacaoService>();
builder.Services.AddScoped<INotificacaoService, NotificacaoService>();
builder.Services.AddScoped<IRelatorioService, RelatorioService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<IExcelService, ExcelService>();

// ===== e-mail =====
// le a secao "email" do appsettings e transforma num objeto. se nao existir, usa os valores padrao.
var configEmail = builder.Configuration.GetSection("Email").Get<ConfiguracaoEmail>() ?? new ConfiguracaoEmail();
// se o modo e "smtp" (enviar de verdade) mas a senha esta vazia, para tudo com uma mensagem clara
if (configEmail.EnviaDeVerdade && string.IsNullOrWhiteSpace(configEmail.Senha))
    throw new InvalidOperationException(
        "Email:Modo é \"Smtp\", mas Email:Senha está vazia. Coloque a senha de app no appsettings.Development.json ou use Email:Modo = \"Log\".");
// addsingleton = uma unica instancia para a aplicacao inteira (a configuracao nao muda)
builder.Services.AddSingleton(configEmail);
// escolhe qual classe envia o e-mail: smtp envia de verdade (gmail), log so escreve no console
if (configEmail.EnviaDeVerdade)
    builder.Services.AddSingleton<IEmailService, EmailSmtpService>();
else
    builder.Services.AddSingleton<IEmailService, EmailLogService>();
// a fila de e-mails: a venda coloca o e-mail na fila e segue; um servico em segundo plano envia depois
builder.Services.AddSingleton<FilaDeEmails>();
// a mesma fila tambem e entregue para quem pedir a interface ifiladeemails
builder.Services.AddSingleton<IFilaDeEmails>(sp => sp.GetRequiredService<FilaDeEmails>());
// addhostedservice: faz a fila rodar sozinha em segundo plano enquanto a api estiver ligada
builder.Services.AddHostedService(sp => sp.GetRequiredService<FilaDeEmails>());
builder.Services.AddScoped<IEmailVendaService, EmailVendaService>();

// ===== tempo real =====
// liga o signalr: o painel do dono recebe avisos na hora (hubs/painelhub.cs)
builder.Services.AddSignalR();
// mais servicos e repositorios: configuracoes, caixa e estoque
builder.Services.AddScoped<IConfiguracaoRepository, ConfiguracaoRepository>();
builder.Services.AddScoped<ICaixaRepository, CaixaRepository>();
builder.Services.AddScoped<ICaixaService, CaixaService>();
builder.Services.AddScoped<IEstoqueRepository, EstoqueRepository>();
builder.Services.AddScoped<IEstoqueService, EstoqueService>();

// ===== 2. banco de dados =====
// le o endereco do banco (connection string). ele fica no appsettings.development.json, que nao vai para o git.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
// sem o endereco do banco a api nao funciona: para com uma mensagem explicando o que fazer
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. Copie appsettings.Example.json para appsettings.Development.json e preencha.");

// versao do mysql escrita fixa (8.0.41).
// motivo: o modo automatico abre uma conexao so para descobrir a versao,
// e ai ate o "dotnet ef migrations add" falhava com o banco desligado.
var versaoMySql = new MySqlServerVersion(new Version(8, 0, 41));

// registra o appdbcontext (a classe que representa o banco) usando mysql
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, versaoMySql));

// ===== 3. cors =====
// cors e uma regra do navegador: so deixa o site da origem liberada chamar a api.
// a origem vem da configuracao; se nao tiver, usa o endereco do vite (porta 5173).
var origemFrontend = builder.Configuration["Cors:OrigemFrontend"] ?? "http://localhost:5173";

// cria a regra de cors chamada "frontendpolicy"
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        // so o front pode chamar
        policy.WithOrigins(origemFrontend)
              // aceita qualquer cabecalho (por exemplo o authorization com o token)
              .AllowAnyHeader()
              // aceita get, post, put, patch, delete
              .AllowAnyMethod()
              // permite credenciais (necessario para o signalr)
              .AllowCredentials()
              // deixa o front ler o nome do arquivo nos downloads (csv, excel, pdf)
              .WithExposedHeaders("Content-Disposition"));
});

// ===== 4. autenticacao jwt =====
// le a chave secreta que assina os tokens. ela fica fora do git.
var jwtKey = builder.Configuration["Jwt:Key"];
// a chave precisa ter pelo menos 32 caracteres (exigencia do hmac-sha256). senao, para com mensagem clara.
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Jwt:Key ausente ou com menos de 32 caracteres. Configure no appsettings.Development.json.");

// diz que o jeito de autenticar e o token jwt no cabecalho "authorization: bearer <token>"
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(opt => {
    // o que a api confere em cada token que chega
    opt.TokenValidationParameters = new TokenValidationParameters {
        // confere a assinatura: o token foi gerado com a nossa chave?
        ValidateIssuerSigningKey = true,
        // a chave usada para conferir a assinatura
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        // confere quem emitiu o token
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        // confere para quem o token foi feito
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        // confere se o token ainda esta dentro da validade
        ValidateLifetime = true
    };
    // o navegador nao consegue mandar o cabecalho authorization numa conexao websocket.
    // por isso o signalr manda o token na url (?access_token=...) e aqui ele e lido,
    // so para os enderecos /hubs. as rotas normais continuam exigindo o cabecalho.
    opt.Events = new JwtBearerEvents
    {
        // roda quando chega uma requisicao, antes de validar o token
        OnMessageReceived = contexto =>
        {
            // pega o token da url, se tiver
            var token = contexto.Request.Query["access_token"];
            // so usa o token da url se o endereco comeca com /hubs
            if (!string.IsNullOrEmpty(token) && contexto.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                contexto.Token = token;
            // terminou (nao tem nada assincrono aqui)
            return Task.CompletedTask;
        }
    };
});

// rede de seguranca: toda rota exige usuario logado, mesmo se alguem esquecer o [authorize].
// so o que tiver [allowanonymous] (o login e a verificacao do codigo) fica aberto.
builder.Services.AddAuthorization(opt =>
{
    opt.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

// monta a aplicacao com tudo o que foi configurado acima
var app = builder.Build();

// so no ambiente de desenvolvimento (no meu computador)
if (app.Environment.IsDevelopment())
{
    // liga a pagina do swagger
    app.UseSwagger();
    app.UseSwaggerUI();

    // o banco nasce sozinho: aplica as migrations que faltam (cria o banco se nao existir)
    // e cadastra os dados iniciais sem duplicar.
    // createscope: cria um "escopo" para pegar o appdbcontext fora de uma requisicao
    using var scope = app.Services.CreateScope();
    // pega o appdbcontext
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // aplica as migrations pendentes (cria e atualiza as tabelas)
    db.Database.Migrate();
    // cadastra usuarios, produtos, clientes e o historico de vendas de exemplo
    SeedDados.Executar(db, app.Logger, app.Environment.ContentRootPath);
}
// escreve no console em qual modo o e-mail esta (smtp envia de verdade, log so escreve no console)
app.Logger.LogInformation("E-mail: modo {Modo}.", configEmail.EnviaDeVerdade ? $"Smtp ({configEmail.Host}:{configEmail.Porta})" : "Log (não envia, escreve no console)");

// a partir daqui, a ordem importa: cada requisicao passa por estas etapas, de cima para baixo
// aplica a regra de cors
app.UseCors("FrontendPolicy");
// 1o: quem e voce? (le e confere o token)
app.UseAuthentication();
// fotos dos produtos: servidas como arquivo em /uploads/produtos/<nome>.
// ficam antes do useauthorization de proposito: sao publicas (so fotos de comida),
// assim a tag <img> do navegador consegue carregar sem mandar o token.
// monta o caminho da pasta uploads
var pastaUploads = Path.Combine(app.Environment.ContentRootPath, "uploads");
// cria a pasta se ela nao existir
Directory.CreateDirectory(pastaUploads);
// serve os arquivos da pasta no endereco /uploads
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(pastaUploads),
    RequestPath = "/uploads"
});
// 2o: voce pode entrar? (confere login e perfil de cada rota)
app.UseAuthorization();
// liga as rotas dos controllers
app.MapControllers();
// liga o hub do signalr no endereco /hubs/painel
app.MapHub<PainelHub>("/hubs/painel");
// coloca o servidor no ar e fica esperando requisicoes
app.Run();
