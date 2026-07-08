using CooperativaAlfa.Api.Models;

namespace CooperativaAlfa.Api.Data;

/// <summary>
/// Persistência real em banco de dados relacional (SQLite), usando a
/// biblioteca nativa via P/Invoke (ver SqliteNative.cs) — sem depender de
/// pacotes NuGet, que não estavam acessíveis no ambiente de desenvolvimento.
///
/// Continua implementando IClienteRepository, então a API, o COBOL e o
/// frontend não sabem (nem precisam saber) que a persistência trocou de
/// arquivo JSON para um banco de verdade.
/// </summary>
public class SqliteClienteRepository : IClienteRepository
{
    private readonly string _caminhoArquivo;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public SqliteClienteRepository(string caminhoArquivo)
    {
        _caminhoArquivo = caminhoArquivo;
        InicializarBanco();
    }

    private void InicializarBanco()
    {
        using var conexao = new SqliteNative.Connection(_caminhoArquivo);

        conexao.Executar(@"
            CREATE TABLE IF NOT EXISTS clientes (
                codigo   INTEGER PRIMARY KEY,
                nome     TEXT NOT NULL,
                telefone TEXT NOT NULL,
                email    TEXT NOT NULL
            );");

        // Popula com dados de exemplo apenas se a tabela estiver vazia.
        using var contagem = conexao.Preparar("SELECT COUNT(*) FROM clientes;");
        contagem.Proximo();
        int total = contagem.ColunaInt(0);

        if (total == 0)
        {
            conexao.Executar(
                "INSERT INTO clientes (codigo, nome, telefone, email) VALUES (?, ?, ?, ?);",
                1, "Gabriel Soares", "31999998888", "gabriel@cooperativaalfa.com");
            conexao.Executar(
                "INSERT INTO clientes (codigo, nome, telefone, email) VALUES (?, ?, ?, ?);",
                2, "Maria Clara Muniz", "31988887777", "maria.clara@cooperativaalfa.com");
            conexao.Executar(
                "INSERT INTO clientes (codigo, nome, telefone, email) VALUES (?, ?, ?, ?);",
                3, "Fernando Rafael", "31977776666", "fernando.rafael@cooperativaalfa.com");
        }
    }

    public Task<Cliente?> ObterPorCodigoAsync(int codigo)
    {
        return Task.Run(async () =>
        {
            await _lock.WaitAsync();
            try
            {
                using var conexao = new SqliteNative.Connection(_caminhoArquivo);
                using var stmt = conexao.Preparar(
                    "SELECT codigo, nome, telefone, email FROM clientes WHERE codigo = ?;", codigo);

                if (!stmt.Proximo())
                    return null;

                return new Cliente
                {
                    Codigo = stmt.ColunaInt(0),
                    Nome = stmt.ColunaTexto(1),
                    Telefone = stmt.ColunaTexto(2),
                    Email = stmt.ColunaTexto(3)
                };
            }
            finally
            {
                _lock.Release();
            }
        });
    }

    public Task AtualizarContatoAsync(int codigo, string telefone, string email)
    {
        return Task.Run(async () =>
        {
            await _lock.WaitAsync();
            try
            {
                using var conexao = new SqliteNative.Connection(_caminhoArquivo);
                conexao.Executar(
                    "UPDATE clientes SET telefone = ?, email = ? WHERE codigo = ?;",
                    telefone, email, codigo);
            }
            finally
            {
                _lock.Release();
            }
        });
    }
}
