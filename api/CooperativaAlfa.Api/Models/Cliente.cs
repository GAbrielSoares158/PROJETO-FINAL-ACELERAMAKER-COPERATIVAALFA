namespace CooperativaAlfa.Api.Models;

/// <summary>
/// Representa o cliente cadastrado. Os campos e tamanhos espelham
/// exatamente o copybook CLIENTE.cpy, que é o contrato único de dados
/// compartilhado entre a API .NET e o programa COBOL legado.
/// </summary>
public class Cliente
{
    public int Codigo { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Telefone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

/// <summary>DTO de entrada para atualização de contato.</summary>
public class AtualizarContatoRequest
{
    public string Telefone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

/// <summary>DTO de resposta padrão de erro/validação.</summary>
public class RespostaErro
{
    public string Codigo { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;
}
