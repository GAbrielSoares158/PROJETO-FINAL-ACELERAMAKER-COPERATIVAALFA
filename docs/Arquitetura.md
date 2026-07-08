# Documento de Arquitetura — Modernização Cooperativa Alfa

## 1. Cenário e restrição de negócio

A Cooperativa Financeira Alfa mantém um sistema legado, escrito em COBOL,
responsável pelo processamento cadastral de clientes. O sistema é
confiável e estável, mas não integra com aplicações novas. A empresa
**não** quer substituí-lo — quer permitir que ele continue processando
enquanto novas aplicações passam a consumi-lo. Essa é a restrição que
orienta toda decisão de arquitetura abaixo.

## 2. Visão geral dos componentes

```
┌─────────────┐     HTTP/JSON      ┌───────────────────────┐
│  Frontend   │ ─────────────────▶ │  API .NET 8            │
│  (HTML/JS)  │ ◀───────────────── │  (camada anti-corrupção)│
└─────────────┘                    └──────────┬────────────┘
                                               │
                          ┌────────────────────┼────────────────────┐
                          │                    │                    │
                          ▼                    ▼                    ▼
                 ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────┐
                 │ Repositório      │  │ Ponte COBOL      │  │ (futuro: outras │
                 │ de Clientes      │  │ (processo         │  │  aplicações     │
                 │ (JSON local)     │  │  externo)         │  │  consumindo a   │
                 └─────────────────┘  └────────┬────────┘  │  mesma API)      │
                                                │            └─────────────────┘
                                                ▼
                                     ┌─────────────────────┐
                                     │ Programa COBOL        │
                                     │ CADCLI (legado)        │
                                     │ — valida/processa      │
                                     │   telefone e e-mail    │
                                     └─────────────────────┘
```

## 3. Componentes e justificativas

### 3.1 Frontend (HTML/JS estático)
Interface simples para o atendente consultar e editar contato. Conversa
apenas com a API via HTTP/JSON — nunca sabe que existe COBOL por trás.
Isso atende ao requisito não funcional de "interface que facilite a
utilização" sem acoplar a interface ao legado.

### 3.2 API .NET 8 (camada anti-corrupção)
Recebe requisições REST, orquestra a chamada ao legado e à persistência,
e traduz o resultado para JSON. É a fachada moderna que isola o mundo
externo do formato de registro fixo do COBOL — por isso "camada
anti-corrupção": nenhuma característica do legado (layout fixo,
return codes) vaza para quem consome a API.

### 3.3 Ponte de integração COBOL (processo externo)
**Decisão:** a API invoca o executável COBOL compilado (`CADCLI`) como um
**processo externo**, trocando um único registro por **arquivo**, no
layout fixo definido pelo copybook `CLIENTE.cpy`.

**Por que processo externo em vez de uma ponte in-process (P/Invoke)?**
- Não exige lidar com a inicialização do runtime GnuCOBOL dentro do
  processo .NET, o que é mais frágil e sensível ao ambiente.
- Mantém o COBOL testável isoladamente, de forma independente da API —
  dá para rodar `CADCLI entrada.txt saida.txt` na linha de comando e
  conferir o resultado sem subir a API.
- O contrato de dados (layout fixo) é exatamente o mesmo do copybook,
  atendendo ao requisito de definição única da estrutura de dados.

**Trade-off assumido:** cada chamada sobe um processo novo, o que custa
mais que uma chamada in-process. Para o volume de um sistema de
atendimento cadastral (poucas requisições por segundo), esse custo é
aceitável. Se o volume crescesse, a evolução natural seria migrar para
uma ponte in-process (P/Invoke sobre `libcob`) ou isolar o COBOL atrás de
uma fila.

### 3.4 Programa COBOL `CADCLI` (legado)
Continua sendo o responsável pelas regras de negócio do cadastro:
- Operação `'C'` (consulta): processa o registro para exibição.
- Operação `'A'` (atualização): valida telefone (mínimo de 8 dígitos) e
  e-mail (formato com `@` e `.`, sem espaços) antes de autorizar a
  persistência.

O legado nunca é contornado: toda consulta e toda atualização passam por
ele antes de chegar/sair do banco.

### 3.5 Persistência (repositório de clientes) — SQLite via P/Invoke nativo
**Decisão:** persistência real em **banco de dados relacional (SQLite)**,
acessado diretamente pela biblioteca nativa `libsqlite3` via P/Invoke —
sem depender de nenhum pacote NuGet (Microsoft.Data.Sqlite/EF Core), que
não estava acessível no ambiente onde este projeto foi montado.

**Por que P/Invoke direto e não EF Core?**
- A biblioteca nativa (`libsqlite3-0`) já vem instalada no sistema
  operacional (pacote do apt), não depende de download via NuGet.
- Ainda assim é um **banco relacional de verdade**: schema com
  `CREATE TABLE`, `SELECT`/`UPDATE` parametrizados, arquivo `.db`
  inspecionável com o `sqlite3` CLI padrão — não é uma simulação.
- A persistência continua isolada atrás de `IClienteRepository`, então
  trocar para SQL Server no futuro (ex. em produção, com múltiplos
  atendentes concorrentes em rede) significa apenas escrever uma nova
  classe (`EfCoreClienteRepository`) e trocar o registro em
  `Program.cs` — nenhuma outra parte do sistema muda.

**Trade-off assumido:** SQLite é um banco embarcado (arquivo local), ótimo
para o volume de um projeto acadêmico, mas não é a melhor escolha para
múltiplos servidores de API acessando o mesmo banco em produção — nesse
cenário, migraria para SQL Server ou PostgreSQL usando a mesma interface.

## 4. Fluxo de execução

### Consulta (`GET /api/clientes/{codigo}`)
1. Frontend chama `GET /api/clientes/{codigo}`.
2. API busca o cliente no repositório.
3. Se não existir → resposta **404** com mensagem "cliente não encontrado".
4. Se existir → API monta o registro no layout do copybook, chama o
   COBOL com operação `'C'`, recebe o registro processado e devolve JSON
   com os dados e o status retornado pelo legado.

### Atualização (`PUT /api/clientes/{codigo}`)
1. Frontend envia novo telefone/e-mail.
2. API busca o cliente; se não existir → **404**.
3. API monta o registro com operação `'A'` e chama o COBOL.
4. Se o COBOL retornar status diferente de `'00'` → resposta **400** com
   o código e a mensagem de validação do legado (telefone ou e-mail
   inválido).
5. Se o status for `'00'` → API persiste a alteração e responde **200**.

## 5. Requisitos atendidos

| Requisito | Onde é atendido |
|---|---|
| Consultar cliente pelo código | `GET /api/clientes/{codigo}` |
| Exibir código, nome, telefone, e-mail | Resposta do `GET` |
| Alterar telefone e e-mail | `PUT /api/clientes/{codigo}` |
| Informar cliente não encontrado | HTTP 404 em ambos os endpoints |
| Persistir alterações | `IClienteRepository.AtualizarContatoAsync` (SQLite real, via P/Invoke) |
| Usar .NET e COBOL obrigatoriamente | API .NET 8 + programa `CADCLI` |
| Definição única da estrutura de dados | Copybook `CLIENTE.cpy` + `RegistroClienteFixo` |
| Interface de fácil uso | `wwwroot/index.html` |
| Integração futura com outros sistemas | Contrato REST/JSON documentável via OpenAPI |
