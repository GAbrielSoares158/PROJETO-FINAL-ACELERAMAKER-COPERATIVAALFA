using System.Globalization;

namespace CooperativaAlfa.Api.Services;

/// <summary>
/// Espelho em C# do copybook CLIENTE.cpy (arquivo:
/// /copybook/CLIENTE.cpy). Este é o ÚNICO lugar do lado .NET que conhece
/// o layout posicional do registro. Se o copybook mudar, esta classe deve
/// mudar junto — é a definição compartilhada exigida pelo requisito não
/// funcional do projeto.
///
/// Layout (179 caracteres totais):
///   Posição   Tamanho  Campo
///   1         1        Operacao   ('C' = consulta, 'A' = atualização)
///   2-7       6        Codigo     (numérico, zero-padded)
///   8-47      40       Nome
///   48-67     20       Telefone
///   68-117    50       Email
///   118-119   2        Status     ('00' ok, '01' telefone inválido,
///                                  '02' email inválido, '99' operação inválida)
///   120-179   60       Mensagem
/// </summary>
public class RegistroClienteFixo
{
    public const int TamanhoTotal = 179;

    public char Operacao { get; set; }
    public int Codigo { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Telefone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;

    public string Codificar()
    {
        return
            Operacao.ToString() +
            Codigo.ToString("D6", CultureInfo.InvariantCulture) +
            AjustarTamanho(Nome, 40) +
            AjustarTamanho(Telefone, 20) +
            AjustarTamanho(Email, 50) +
            AjustarTamanho(Status, 2) +
            AjustarTamanho(Mensagem, 60);
    }

    public static RegistroClienteFixo Decodificar(string linha)
    {
        linha = linha.PadRight(TamanhoTotal);
        int pos = 0;

        char operacao = linha[pos]; pos += 1;
        string codigoStr = linha.Substring(pos, 6); pos += 6;
        string nome = linha.Substring(pos, 40).TrimEnd(); pos += 40;
        string telefone = linha.Substring(pos, 20).TrimEnd(); pos += 20;
        string email = linha.Substring(pos, 50).TrimEnd(); pos += 50;
        string status = linha.Substring(pos, 2); pos += 2;
        string mensagem = linha.Substring(pos, 60).TrimEnd();

        return new RegistroClienteFixo
        {
            Operacao = operacao,
            Codigo = int.Parse(codigoStr, CultureInfo.InvariantCulture),
            Nome = nome,
            Telefone = telefone,
            Email = email,
            Status = status,
            Mensagem = mensagem
        };
    }

    private static string AjustarTamanho(string valor, int tamanho)
    {
        if (valor.Length > tamanho)
            return valor[..tamanho];
        return valor.PadRight(tamanho);
    }
}
