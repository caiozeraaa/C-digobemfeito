using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.FileProviders;
using System.Text;
using Minhaapi.Data;
using Minhaapi.Hubs;
using Minhaapi.Repositories;
using Minhaapi.Services;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF (geração dos PDFs) na licença Community, que é gratuita para uso individual,
// aprendizado e projetos open-source. Este é um trabalho acadêmico individual, com código aberto (MIT).
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();

// 1. Injeção de Dependência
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

// E-mail (seção "Email" do appsettings). Modo "Log" escreve no console; "Smtp" envia de verdade.
var configEmail = builder.Configuration.GetSection("Email").Get<ConfiguracaoEmail>() ?? new ConfiguracaoEmail();
if (configEmail.EnviaDeVerdade && string.IsNullOrWhiteSpace(configEmail.Senha))
    throw new InvalidOperationException(
        "Email:Modo é \"Smtp\", mas Email:Senha está vazia. Coloque a senha de app no appsettings.Development.json ou use Email:Modo = \"Log\".");
builder.Services.AddSingleton(configEmail);
if (configEmail.EnviaDeVerdade)
    builder.Services.AddSingleton<IEmailService, EmailSmtpService>();
else
    builder.Services.AddSingleton<IEmailService, EmailLogService>();
// A fila é um serviço único que também roda em segundo plano (BackgroundService)
builder.Services.AddSingleton<FilaDeEmails>();
builder.Services.AddSingleton<IFilaDeEmails>(sp => sp.GetRequiredService<FilaDeEmails>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<FilaDeEmails>());
builder.Services.AddScoped<IEmailVendaService, EmailVendaService>();

// Tempo real: o painel do dono recebe avisos pelo SignalR (Hubs/PainelHub.cs)
builder.Services.AddSignalR();
builder.Services.AddScoped<IConfiguracaoRepository, ConfiguracaoRepository>();
builder.Services.AddScoped<ICaixaRepository, CaixaRepository>();
builder.Services.AddScoped<ICaixaService, CaixaService>();
builder.Services.AddScoped<IEstoqueRepository, EstoqueRepository>();
builder.Services.AddScoped<IEstoqueService, EstoqueService>();

// 2. Banco de Dados
// A connection string fica no appsettings.Development.json, que NÃO vai para o Git.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. Copie appsettings.Example.json para appsettings.Development.json e preencha.");

// Versão FIXA do MySQL (a instalada é a 8.0.41).
// Por quê: o AutoDetect abre uma conexão só para descobrir a versão,
// então até o "dotnet ef migrations add" falhava com o banco desligado.
var versaoMySql = new MySqlServerVersion(new Version(8, 0, 41));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, versaoMySql));

// 3. CORS: a origem do front vem da configuração (Cors:OrigemFrontend)
var origemFrontend = builder.Configuration["Cors:OrigemFrontend"] ?? "http://localhost:5173";

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins(origemFrontend)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              // Deixa o front ler o nome do arquivo nos downloads de CSV
              .WithExposedHeaders("Content-Disposition"));
});

// 4. JWT Authentication
// A chave fica fora do Git. Com menos de 32 caracteres o HMAC-SHA256 recusa a chave,
// então falhamos logo na inicialização com uma mensagem clara.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Jwt:Key ausente ou com menos de 32 caracteres. Configure no appsettings.Development.json.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(opt => {
    opt.TokenValidationParameters = new TokenValidationParameters {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateLifetime = true
    };
    // O navegador não consegue mandar o cabeçalho Authorization numa conexão WebSocket.
    // O cliente do SignalR manda o token na URL (?access_token=...), e aqui ele é lido,
    // SÓ para os endereços /hubs. As rotas normais da API continuam exigindo o cabeçalho.
    opt.Events = new JwtBearerEvents
    {
        OnMessageReceived = contexto =>
        {
            var token = contexto.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(token) && contexto.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                contexto.Token = token;
            return Task.CompletedTask;
        }
    };
});

// Rede de segurança: toda rota exige usuário logado, mesmo se alguém esquecer o [Authorize].
// Só o que tiver [AllowAnonymous] (o login) fica aberto.
builder.Services.AddAuthorization(opt =>
{
    opt.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Em Development o banco nasce sozinho: aplica as migrations pendentes
    // (cria o banco se não existir) e cadastra os dados iniciais sem duplicar.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    SeedDados.Executar(db, app.Logger, app.Environment.ContentRootPath);
}
app.Logger.LogInformation("E-mail: modo {Modo}.", configEmail.EnviaDeVerdade ? $"Smtp ({configEmail.Host}:{configEmail.Porta})" : "Log (não envia, escreve no console)");

app.UseCors("FrontendPolicy");
app.UseAuthentication();  // 1º quem é você?
// Fotos dos produtos: servidas como arquivo em /uploads/produtos/<nome>.
// Ficam antes do UseAuthorization de propósito: são públicas (só fotos de comida),
// assim a tag <img> do navegador consegue carregar sem mandar o token.
var pastaUploads = Path.Combine(app.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(pastaUploads);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(pastaUploads),
    RequestPath = "/uploads"
});
app.UseAuthorization();   // 2º você pode entrar?
app.MapControllers();
app.MapHub<PainelHub>("/hubs/painel");
app.Run();
