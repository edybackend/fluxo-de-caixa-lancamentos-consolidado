using Consolidado.Api;
using Consolidado.Application;
using Consolidado.Infrastructure;
using Consolidado.Infrastructure.Banco;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddScoped<IProcessadorDeLancamentos, ProcessadorDeLancamentos>();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddExceptionHandler<TratamentoDeErros>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Cria o banco e as tabelas na primeira execução.
await app.Services.CriarBancoSeNaoExistirAsync();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
