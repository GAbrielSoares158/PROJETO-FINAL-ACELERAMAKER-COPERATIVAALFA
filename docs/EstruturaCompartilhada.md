# Estrutura de Dados Compartilhada

O requisito não funcional pede **uma definição única** da estrutura de
dados usada entre os componentes da solução. Essa definição única é o
**copybook COBOL** `copybook/CLIENTE.cpy`.

## Por que o copybook é a fonte da verdade

O COBOL trabalha com registros de tamanho fixo (posicional). O lado .NET
precisa apenas **espelhar** esse layout — por isso a classe
`RegistroClienteFixo` (em `api/CooperativaAlfa.Api/Services/`) existe
unicamente para codificar/decodificar essa mesma estrutura em C#. Se o
copybook mudar, é a única classe do lado .NET que precisa mudar junto.

## Layout do registro (179 caracteres fixos)

| Posição | Tamanho | Campo | Descrição |
|---|---|---|---|
| 1 | 1 | `CLI-OPERACAO` | `'C'` = Consulta, `'A'` = Atualização |
| 2–7 | 6 | `CLI-CODIGO` | Código do cliente, numérico, zero-padded |
| 8–47 | 40 | `CLI-NOME` | Nome do cliente |
| 48–67 | 20 | `CLI-TELEFONE` | Telefone |
| 68–117 | 50 | `CLI-EMAIL` | E-mail |
| 118–119 | 2 | `CLI-STATUS` | `'00'` OK · `'01'` telefone inválido · `'02'` e-mail inválido · `'99'` operação inválida |
| 120–179 | 60 | `CLI-MENSAGEM` | Mensagem descritiva do resultado |

## Arquivos que implementam esse contrato

- `copybook/CLIENTE.cpy` — definição oficial em COBOL.
- `cobol/CADCLI.cbl` — usa `COPY "CLIENTE.cpy"` diretamente (nunca duplica os campos).
- `api/CooperativaAlfa.Api/Services/RegistroClienteFixo.cs` — espelho em C#, com `Codificar()`/`Decodificar()`.

## Exemplo de registro codificado

```
A000001GABRIEL SOARES                          31999998888         gabriel@teste.com                                 00DADOS VALIDADOS
```

Decompondo:
- `A` → operação de atualização
- `000001` → código 1
- `GABRIEL SOARES` (preenchido até 40 posições)
- `31999998888` (preenchido até 20 posições)
- `gabriel@teste.com` (preenchido até 50 posições)
- `00` → status OK
- `DADOS VALIDADOS` (preenchido até 60 posições)
