using System.Diagnostics;

namespace CooperativaAlfa.Api.Services;

/// <summary>
/// Ponte de integração entre a API .NET e o programa COBOL legado (CADCLI).
///
/// DECISÃO DE ARQUITETURA: a comunicação é feita via PROCESSO EXTERNO,
/// trocando um único registro por arquivo, no layout fixo definido pelo
/// copybook (RegistroClienteFixo espelha CLIENTE.cpy). Optei por essa
/// abordagem (em vez de uma ponte in-process via P/Invoke) porque:
///   1) Não exige compilar o COBOL como biblioteca compartilhada nem
///      lidar com a inicialização do runtime GnuCOBOL dentro do processo
///      .NET, o que é mais frágil entre ambientes.
///   2) Mantém o COBOL como uma "caixa preta" testável isoladamente
///      (dá pra rodar o CADCLI na linha de comando, sem a API).
///   3) O contrato de dados (o layout fixo) fica idêntico ao que já é
///      usado pelo copybook, preservando a exigência de "definição única
///      da estrutura de dados compartilhada".
/// O custo dessa escolha é performance (cada chamada sobe um processo),
/// o que é aceitável para o volume de um sistema de atendimento cadastral
/// e foi um trade-off consciente — vale mencionar isso na defesa.
/// </summary>
public class CobolBridgeService
{
    private readonly string _executavelCobol;
    private readonly ILogger<CobolBridgeService> _logger;

    public CobolBridgeService(IConfiguration configuration, IHostEnvironment ambiente, ILogger<CobolBridgeService> logger)
    {
        string caminhoConfigurado = configuration["CobolExecutavel"]
            ?? throw new InvalidOperationException("Configuração 'CobolExecutavel' não definida.");

        // Resolve o caminho relativo ao content root, para funcionar
        // igualmente em 'dotnet run' e após 'dotnet publish'.
        _executavelCobol = Path.IsPathRooted(caminhoConfigurado)
            ? caminhoConfigurado
            : Path.Combine(ambiente.ContentRootPath, caminhoConfigurado);

        _logger = logger;
    }

    /// <summary>
    /// Chama o COBOL para a operação de CONSULTA ('C'). Usado para deixar
    /// o legado como responsável por processar/formatar o registro exibido,
    /// mesmo em uma simples leitura — mantendo-o no fluxo de processamento
    /// conforme pedido pelo cenário da Cooperativa Alfa.
    /// </summary>
    public Task<RegistroClienteFixo> ProcessarConsultaAsync(int codigo, string nome, string telefone, string email)
    {
        var registro = new RegistroClienteFixo
        {
            Operacao = 'C',
            Codigo = codigo,
            Nome = nome,
            Telefone = telefone,
            Email = email
        };
        return ExecutarAsync(registro);
    }

    /// <summary>
    /// Chama o COBOL para a operação de ATUALIZAÇÃO ('A'), que valida
    /// telefone e e-mail segundo as regras de negócio do legado.
    /// </summary>
    public Task<RegistroClienteFixo> ProcessarAtualizacaoAsync(int codigo, string nome, string telefone, string email)
    {
        var registro = new RegistroClienteFixo
        {
            Operacao = 'A',
            Codigo = codigo,
            Nome = nome,
            Telefone = telefone,
            Email = email
        };
        return ExecutarAsync(registro);
    }

    private async Task<RegistroClienteFixo> ExecutarAsync(RegistroClienteFixo entrada)
    {
        string pastaTemp = Path.Combine(Path.GetTempPath(), "cooperativa-alfa");
        Directory.CreateDirectory(pastaTemp);

        string arquivoEntrada = Path.Combine(pastaTemp, $"in_{Guid.NewGuid():N}.txt");
        string arquivoSaida = Path.Combine(pastaTemp, $"out_{Guid.NewGuid():N}.txt");

        try
        {
            await File.WriteAllTextAsync(arquivoEntrada, entrada.Codificar() + Environment.NewLine);

            var psi = new ProcessStartInfo
            {
                FileName = _executavelCobol,
                ArgumentList = { arquivoEntrada, arquivoSaida },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var processo = Process.Start(psi)
                ?? throw new InvalidOperationException("Não foi possível iniciar o processo COBOL.");

            string stdErr = await processo.StandardError.ReadToEndAsync();
            await processo.WaitForExitAsync();

            if (processo.ExitCode != 0)
            {
                _logger.LogError("CADCLI encerrou com código {ExitCode}. Stderr: {StdErr}", processo.ExitCode, stdErr);
                throw new InvalidOperationException($"Processo COBOL falhou (exit code {processo.ExitCode}).");
            }

            if (!File.Exists(arquivoSaida))
            {
                throw new InvalidOperationException("Processo COBOL não gerou arquivo de saída.");
            }

            string linhaSaida = (await File.ReadAllLinesAsync(arquivoSaida)).FirstOrDefault()
                ?? throw new InvalidOperationException("Arquivo de saída do COBOL está vazio.");

            return RegistroClienteFixo.Decodificar(linhaSaida);
        }
        finally
        {
            TentarApagar(arquivoEntrada);
            TentarApagar(arquivoSaida);
        }
    }

    private static void TentarApagar(string caminho)
    {
        try { if (File.Exists(caminho)) File.Delete(caminho); } catch { /* best-effort cleanup */ }
    }
}
