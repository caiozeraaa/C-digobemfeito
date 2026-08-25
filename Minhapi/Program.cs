using Minhaapi.Repositories;
using Minhaapi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();
// Registra o repositório
builder.Services.AddScoped<
    IProdutoRepository,
    ProdutoRepository>();
// Registra a Service    
builder.Services.AddScoped<
    IProdutoService,
    ProdutoService>();    
var app = builder.Build();



if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.MapControllers();
app.Run();


