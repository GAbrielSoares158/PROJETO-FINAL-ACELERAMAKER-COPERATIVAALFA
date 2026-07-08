# Relatório de Utilização de IA

Ferramenta utilizada: **Claude (Anthropic)**

---

## Prompt 1 — Arquitetura

**Objetivo:** Definir a arquitetura do projeto.

**Prompt utilizado:**
> "Estou desenvolvendo um projeto de modernização de um sistema legado
> utilizando COBOL e .NET. O sistema deve consultar e atualizar
> clientes, preservando o processamento em COBOL. Sugira uma
> arquitetura simples, explique como ocorrerá a comunicação entre os
> componentes, como os dados serão compartilhados e justifique as
> escolhas."

**Resposta obtida:**

Uma arquitetura simples e coerente com "preservar o processamento em
COBOL" tem quatro componentes:

1. **Frontend** (web ou console) — interface para o atendente consultar e editar dados. Conversa só com a API, nunca diretamente com o COBOL.
2. **API .NET** — camada intermediária que recebe requisições REST/JSON, orquestra a chamada ao COBOL e a persistência, e traduz o resultado de volta para JSON. Funciona como uma "camada anti-corrupção": isola o mundo moderno do formato de registro do COBOL.
3. **Programa COBOL (legado)** — continua responsável pelo processamento/validação das regras de negócio do cadastro (ex.: validar telefone e e-mail). Nunca é contornado — toda consulta e toda atualização passam por ele.
4. **Banco de dados** — persistência dos clientes, acessada pela API.

**Comunicação entre componentes:** a forma mais simples de integrar
.NET e COBOL sem exigir um mainframe real é tratar o COBOL como um
**processo externo**: a API grava um registro em um arquivo de layout
fixo, chama o executável COBOL passando os caminhos de entrada e saída,
e lê o resultado processado de volta. Isso evita ter que compilar o
COBOL como biblioteca nativa e lidar com a inicialização do runtime
dentro do processo .NET — o que é mais frágil entre ambientes
diferentes. Uma alternativa mais performática seria uma ponte in-process
via P/Invoke (o COBOL compilado como biblioteca compartilhada), mas isso
tem um custo maior de complexidade e portabilidade.

**Compartilhamento de dados:** o contrato de dados entre os dois mundos
deve ser **único** — normalmente o copybook COBOL (definição de registro
de tamanho fixo), que o lado .NET apenas espelha em uma classe de
codificação/decodificação. Isso evita que os dois lados divirjam sobre o
formato dos dados.

**Justificativa das escolhas:** cada decisão responde a uma restrição do
problema — preservar o legado (processo externo em vez de reescrever o
COBOL), contrato único de dados (copybook como fonte da verdade), e
camada de API como fachada para permitir integração futura com outras
aplicações sem expor o legado diretamente.

**Análise crítica:** A resposta ajudou a decidir entre uma ponte
in-process (P/Invoke) e um processo externo — optei pelo processo
externo, exatamente pela justificativa de robustez entre ambientes que
a resposta apontou. O que precisei adaptar: no meu ambiente de
desenvolvimento não havia acesso ao NuGet, então também tive que resolver
a persistência sem o driver oficial de banco (Microsoft.Data.Sqlite/EF
Core) — usei a biblioteca nativa do SQLite via P/Invoke direto, uma
adaptação que a resposta original não previu, porque não é um problema
de arquitetura, é uma limitação do ambiente onde o projeto foi montado.

**Como influenciou o desenvolvimento:** Definiu a espinha dorsal do
projeto: Frontend → API .NET → processo externo → COBOL → banco de
dados, exatamente como foi implementado em
`api/CooperativaAlfa.Api/Services/CobolBridgeService.cs`.

---

## Prompt 2 — Estrutura dos dados

**Objetivo:** Criar a estrutura compartilhada.

**Prompt utilizado:**
> "Crie uma estrutura de dados compartilhada entre uma aplicação .NET e
> um programa COBOL para representar um cliente. O cliente deve possuir
> código, nome, telefone e e-mail. Explique como essa estrutura facilita
> a integração."

**Resposta obtida:**

A forma natural de compartilhar essa estrutura é através de um
**copybook COBOL**, que define um registro de tamanho fixo:

```cobol
01  CLIENTE-REGISTRO.
    05  CLI-CODIGO       PIC 9(6).
    05  CLI-NOME         PIC X(40).
    05  CLI-TELEFONE     PIC X(20).
    05  CLI-EMAIL        PIC X(50).
```

Do lado .NET, cria-se uma classe que **espelha exatamente esse layout**
— mesma ordem de campos, mesmo tamanho por campo — com métodos para
codificar (`string → registro`) e decodificar (`registro → string`) no
formato posicional que o COBOL entende:

```csharp
public class RegistroCliente
{
    public int Codigo { get; set; }
    public string Nome { get; set; }
    public string Telefone { get; set; }
    public string Email { get; set; }

    public string Codificar() { /* monta a linha de tamanho fixo */ }
    public static RegistroCliente Decodificar(string linha) { /* faz o inverso */ }
}
```

**Por que isso facilita a integração:** o copybook passa a ser a **única
fonte da verdade** do contrato de dados. Se o layout mudar (por exemplo,
aumentar o tamanho do campo de e-mail), só é preciso atualizar o
copybook e a classe espelho — nenhum outro componente do sistema
precisa saber os detalhes de como os bytes estão organizados. Isso evita
o problema clássico de integração legado↔moderno, que é os dois lados
divergirem silenciosamente sobre o formato dos dados.

**Análise crítica:** Os tamanhos de campo sugeridos (código, nome,
telefone, e-mail) fizeram sentido como ponto de partida, mas a estrutura
proposta era simples demais para o fluxo real: eu precisava saber se o
registro era uma consulta ou uma atualização, e precisava de um retorno
de status/mensagem vindo do COBOL (para tratar "telefone inválido",
"e-mail inválido", "cliente não encontrado"). Adicionei três campos que
a resposta não previu: `CLI-OPERACAO` (1 caractere), `CLI-STATUS` (2
caracteres) e `CLI-MENSAGEM` (60 caracteres), totalizando 179 caracteres
no registro final, em vez dos 4 campos originais.

**Como influenciou o desenvolvimento:** Virou a base do copybook real do
projeto (`copybook/CLIENTE.cpy`) e da classe espelho em C#
(`RegistroClienteFixo.cs`), documentados em detalhe em
`docs/EstruturaCompartilhada.md`.

---

## Prompt 3 — Testes

**Objetivo:** Elaborar o plano de testes.

**Prompt utilizado:**
> "Crie um plano de testes para uma aplicação que consulta e atualiza
> clientes. Inclua casos de sucesso, cliente inexistente, atualização de
> telefone e e-mail, resultado esperado e critérios de aceitação. Sugira
> também testes automatizados."

**Resposta obtida:**

| # | Caso | Entrada | Resultado esperado | Critério de aceitação |
|---|---|---|---|---|
| 1 | Consultar cliente existente | Código válido | Retorna os dados do cliente | Resposta contém código, nome, telefone e e-mail corretos |
| 2 | Consultar cliente inexistente | Código que não existe na base | Indica que o cliente não foi encontrado | Resposta clara de "não encontrado", sem erro genérico |
| 3 | Atualizar telefone com valor válido | Novo telefone em formato correto | Telefone atualizado e persistido | Nova consulta reflete o telefone atualizado |
| 4 | Atualizar e-mail com valor válido | Novo e-mail em formato correto | E-mail atualizado e persistido | Nova consulta reflete o e-mail atualizado |
| 5 | Atualizar telefone inválido | Telefone maior/menor que o esperado ou sem dígitos suficientes | Atualização rejeitada | Mensagem de validação clara; dado antigo não é sobrescrito |
| 6 | Atualizar e-mail inválido | E-mail sem "@" ou sem domínio | Atualização rejeitada | Mensagem de validação clara; dado antigo não é sobrescrito |
| 7 | Atualizar cliente inexistente | Código inválido + dados de contato | Indica que o cliente não foi encontrado | Nenhuma escrita ocorre no banco |

**Testes automatizados sugeridos:** cobrir cada um dos 7 casos acima com
testes de integração (subindo a aplicação real e fazendo requisições),
complementados por testes unitários da lógica de validação isolada
(telefone/e-mail) e da codificação/decodificação da estrutura
compartilhada, para garantir que o contrato de dados nunca quebre
silenciosamente. Esses testes automatizados também servem como proteção
de regressão: qualquer alteração futura no COBOL ou na API deve ser
seguida da execução completa da suíte antes de ser aceita.

**Análise crítica:** A tabela cobriu a maior parte dos cenários que o
edital pede, mas os critérios de aceitação originais eram genéricos
demais para provar persistência de verdade. Reforcei o critério dos
casos de atualização inválida (5 e 6) para exigir explicitamente que
**nenhuma escrita ocorra no banco** — e validei isso na prática
consultando o banco SQLite diretamente com o `sqlite3` CLI, fora da API,
depois de uma tentativa de atualização inválida, confirmando que o dado
antigo permanecia intacto.

**Como influenciou o desenvolvimento:** Virou a base direta do
`docs/PlanoDeTestes.md` e dos testes automatizados em
`tests/CooperativaAlfa.Tests/` (`RegistroClienteFixoTests.cs` para o
codec do registro e `ClientesEndpointsTests.cs` para os casos de
integração ponta a ponta).

---

## Resumo da postura crítica adotada

A IA acelerou bastante a etapa de rascunho — arquitetura, layout de
dados e plano de testes saíram de forma coerente logo na primeira
resposta. Mas em nenhum dos três casos usei a resposta exatamente como
veio: sempre precisei adaptar para restrições reais do projeto (campos
de controle que faltavam no layout, critérios de aceitação frouxos
demais nos testes, e limitações do próprio ambiente de desenvolvimento
que a IA usou para montar o código, como falta de acesso a certos
pacotes). O ponto mais forte dessa postura crítica foi na persistência:
quando o ambiente não tinha acesso a um driver de banco de dados
completo, a primeira sugestão foi usar Docker — não aceitei essa
resposta até entender que ela não resolvia a causa raiz do problema, o
que levou a uma correção real (acesso direto ao SQLite nativo) em vez de
uma solução de fachada. O edital deixa claro que o uso da IA em si não é
diferencial — o que conta é essa capacidade de questionar, adaptar e
corrigir o que foi sugerido.
