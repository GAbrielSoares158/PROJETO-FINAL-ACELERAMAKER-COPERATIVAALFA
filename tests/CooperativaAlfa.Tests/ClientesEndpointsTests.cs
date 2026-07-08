using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CooperativaAlfa.Tests;

/// <summary>
/// Testes de integração ponta a ponta: sobem a API real (via
/// WebApplicationFactory) e chamam o executável COBOL de verdade.
/// Cobrem os cenários funcionais exigidos: consulta, "cliente não
/// encontrado", atualização válida e validações do legado.
///
/// Pré-requisito para rodar: o executável COBOL precisa existir em
/// api/CooperativaAlfa.Api/cobol-bin/CADCLI (compile com
/// 'cobc -x -I copybook -o cobol-bin/CADCLI cobol/CADCLI.cbl' antes de
/// rodar os testes, ou use o script build.sh na raiz do projeto).
/// </summary>
public class ClientesEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ClientesEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCliente_Existente_DeveRetornar200ComDados()
    {
        var resposta = await _client.GetAsync("/api/clientes/1");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var json = await resposta.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.NotNull(json);
        Assert.Equal(1, ((System.Text.Json.JsonElement)json!["codigo"]).GetInt32());
    }

    [Fact]
    public async Task GetCliente_Inexistente_DeveRetornar404()
    {
        var resposta = await _client.GetAsync("/api/clientes/999999");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task PutCliente_ComDadosValidos_DeveRetornar200EPersistir()
    {
        var payload = new { telefone = "31911112222", email = "atualizado@teste.com" };

        var respostaPut = await _client.PutAsJsonAsync("/api/clientes/1", payload);
        Assert.Equal(HttpStatusCode.OK, respostaPut.StatusCode);

        // confirma persistência consultando novamente
        var respostaGet = await _client.GetAsync("/api/clientes/1");
        var json = await respostaGet.Content.ReadFromJsonAsync<Dictionary<string, object>>();

        Assert.Equal("31911112222", ((System.Text.Json.JsonElement)json!["telefone"]).GetString());
        Assert.Equal("atualizado@teste.com", ((System.Text.Json.JsonElement)json!["email"]).GetString());
    }

    [Fact]
    public async Task PutCliente_ComTelefoneInvalido_DeveRetornar400()
    {
        var payload = new { telefone = "123", email = "valido@teste.com" };

        var resposta = await _client.PutAsJsonAsync("/api/clientes/2", payload);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task PutCliente_ComEmailInvalido_DeveRetornar400()
    {
        var payload = new { telefone = "31999998888", email = "emailsemarroba" };

        var resposta = await _client.PutAsJsonAsync("/api/clientes/2", payload);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task PutCliente_Inexistente_DeveRetornar404()
    {
        var payload = new { telefone = "31999998888", email = "valido@teste.com" };

        var resposta = await _client.PutAsJsonAsync("/api/clientes/999999", payload);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }
}
