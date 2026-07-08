using CooperativaAlfa.Api.Models;

namespace CooperativaAlfa.Api.Data;

/// <summary>
/// Abstração da persistência de clientes. Mantida como interface para que
/// a implementação de armazenamento (hoje: arquivo JSON) possa ser trocada
/// no futuro por um banco relacional (SQL Server / EF Core) sem alterar
/// a camada de API ou a integração com o COBOL.
/// </summary>
public interface IClienteRepository
{
    Task<Cliente?> ObterPorCodigoAsync(int codigo);
    Task AtualizarContatoAsync(int codigo, string telefone, string email);
}
