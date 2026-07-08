using CooperativaAlfa.Api.Data;
using CooperativaAlfa.Api.Models;
using CooperativaAlfa.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ------------------------------------------------------------------
// Injeção de dependências
// ------------------------------------------------------------------
string caminhoDados = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "cooperativa_alfa.db");
Directory.CreateDirectory(Path.GetDirectoryName(caminhoDados)!);

builder.Services.AddSingleton<IClienteRepository>(new SqliteClienteRepository(caminhoDados));
builder.Services.AddSingleton<CobolBridgeService>();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();

// ------------------------------------------------------------------
// GET /api/clientes/{codigo} — Consulta
// Fluxo: banco (existência) -> COBOL (operação 'C', processamento/formatação)
// ------------------------------------------------------------------
app.MapGet("/api/clientes/{codigo:int}", async (int codigo, IClienteRepository repo, CobolBridgeService cobol) =>
{
    var cliente = await repo.ObterPorCodigoAsync(codigo);
    if (cliente is null)
    {
        return Results.NotFound(new RespostaErro
        {
            Codigo = "04",
            Mensagem = $"Cliente {codigo} não encontrado."
        });
    }

    var processado = await cobol.ProcessarConsultaAsync(cliente.Codigo, cliente.Nome, cliente.Telefone, cliente.Email);

    return Results.Ok(new
    {
        codigo = cliente.Codigo,
        nome = cliente.Nome,
        telefone = cliente.Telefone,
        email = cliente.Email,
        processadoPeloLegado = new { status = processado.Status, mensagem = processado.Mensagem.Trim() }
    });
})
.WithName("ConsultarCliente");

// ------------------------------------------------------------------
// PUT /api/clientes/{codigo} — Atualização de contato
// Fluxo: banco (existência) -> COBOL (operação 'A', validação) -> persistência
// ------------------------------------------------------------------
app.MapPut("/api/clientes/{codigo:int}", async (int codigo, AtualizarContatoRequest request, IClienteRepository repo, CobolBridgeService cobol) =>
{
    var cliente = await repo.ObterPorCodigoAsync(codigo);
    if (cliente is null)
    {
        return Results.NotFound(new RespostaErro
        {
            Codigo = "04",
            Mensagem = $"Cliente {codigo} não encontrado."
        });
    }

    var processado = await cobol.ProcessarAtualizacaoAsync(cliente.Codigo, cliente.Nome, request.Telefone, request.Email);

    if (processado.Status.Trim() != "00")
    {
        return Results.BadRequest(new RespostaErro
        {
            Codigo = processado.Status.Trim(),
            Mensagem = processado.Mensagem.Trim()
        });
    }

    await repo.AtualizarContatoAsync(codigo, request.Telefone, request.Email);

    return Results.Ok(new
    {
        codigo = cliente.Codigo,
        nome = cliente.Nome,
        telefone = request.Telefone,
        email = request.Email,
        processadoPeloLegado = new { status = processado.Status.Trim(), mensagem = processado.Mensagem.Trim() }
    });
})
.WithName("AtualizarContatoCliente");

app.Run();

// Necessário para expor a classe Program aos testes de integração (WebApplicationFactory)
public partial class Program { }
