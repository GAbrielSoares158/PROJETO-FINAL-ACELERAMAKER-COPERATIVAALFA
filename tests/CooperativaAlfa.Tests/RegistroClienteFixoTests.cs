using CooperativaAlfa.Api.Services;
using Xunit;

namespace CooperativaAlfa.Tests;

/// <summary>
/// Testes do codec de layout fixo — garante que a codificação/decodificação
/// respeita exatamente o tamanho e as posições definidas no copybook
/// CLIENTE.cpy. Se esse contrato quebrar, a integração com o COBOL quebra
/// silenciosamente, então esses testes são a primeira linha de defesa.
/// </summary>
public class RegistroClienteFixoTests
{
    [Fact]
    public void Codificar_DeveGerarLinhaComTamanhoExatoDoCopybook()
    {
        var registro = new RegistroClienteFixo
        {
            Operacao = 'C',
            Codigo = 1,
            Nome = "Gabriel Soares",
            Telefone = "31999998888",
            Email = "gabriel@teste.com",
            Status = "",
            Mensagem = ""
        };

        string linha = registro.Codificar();

        Assert.Equal(RegistroClienteFixo.TamanhoTotal, linha.Length);
    }

    [Fact]
    public void Codificar_DeveTruncarCamposMaioresQueOTamanhoDefinido()
    {
        var registro = new RegistroClienteFixo
        {
            Operacao = 'A',
            Codigo = 2,
            Nome = new string('X', 100), // maior que os 40 caracteres do copybook
            Telefone = "31988887777",
            Email = "teste@teste.com"
        };

        string linha = registro.Codificar();

        Assert.Equal(RegistroClienteFixo.TamanhoTotal, linha.Length);
    }

    [Fact]
    public void Decodificar_DeveRecuperarOsMesmosValoresCodificados()
    {
        var original = new RegistroClienteFixo
        {
            Operacao = 'A',
            Codigo = 123,
            Nome = "Maria Clara",
            Telefone = "31912345678",
            Email = "maria@teste.com",
            Status = "00",
            Mensagem = "DADOS VALIDADOS"
        };

        string linha = original.Codificar();
        var decodificado = RegistroClienteFixo.Decodificar(linha);

        Assert.Equal(original.Operacao, decodificado.Operacao);
        Assert.Equal(original.Codigo, decodificado.Codigo);
        Assert.Equal(original.Nome, decodificado.Nome);
        Assert.Equal(original.Telefone, decodificado.Telefone);
        Assert.Equal(original.Email, decodificado.Email);
        Assert.Equal(original.Status, decodificado.Status);
        Assert.Equal(original.Mensagem, decodificado.Mensagem);
    }
}
