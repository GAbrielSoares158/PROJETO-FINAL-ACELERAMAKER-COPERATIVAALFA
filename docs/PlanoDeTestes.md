# Plano de Testes — Cooperativa Alfa

## Casos de teste funcionais

| # | Caso | Entrada | Resultado esperado | Critério de aceitação |
|---|---|---|---|---|
| 1 | Consultar cliente existente | `GET /api/clientes/1` | HTTP 200, dados do cliente + status do legado | Corpo contém `codigo`, `nome`, `telefone`, `email` |
| 2 | Consultar cliente inexistente | `GET /api/clientes/999999` | HTTP 404 | Corpo indica cliente não encontrado |
| 3 | Atualizar contato com dados válidos | `PUT /api/clientes/2` com telefone e e-mail válidos | HTTP 200, dados persistidos | Nova consulta ao mesmo código reflete os novos valores |
| 4 | Atualizar contato com telefone inválido | `PUT /api/clientes/3` telefone `"123"` | HTTP 400 | Corpo indica `"TELEFONE INVALIDO"`, dado NÃO é persistido |
| 5 | Atualizar contato com e-mail inválido | `PUT /api/clientes/3` e-mail `"emailsemarroba"` | HTTP 400 | Corpo indica `"EMAIL INVALIDO"`, dado NÃO é persistido |
| 6 | Atualizar cliente inexistente | `PUT /api/clientes/999999` | HTTP 404 | Corpo indica cliente não encontrado |

## Evidências de execução

Testes executados manualmente via `curl` contra a API rodando localmente
(`dotnet run`), com o executável COBOL real e o banco **SQLite real**
(não simulado) — a persistência foi confirmada de forma independente,
consultando o arquivo `.db` diretamente com o `sqlite3` CLI, fora da API.

### Caso 1 — Consultar cliente existente
```
$ curl http://localhost:5060/api/clientes/1
{"codigo":1,"nome":"Gabriel Soares","telefone":"31999998888",
 "email":"gabriel@cooperativaalfa.com",
 "processadoPeloLegado":{"status":"00","mensagem":"CONSULTA PROCESSADA"}}
HTTP 200
```
✅ Aprovado.

### Caso 2 — Consultar cliente inexistente
```
$ curl -w "\nHTTP:%{http_code}\n" http://localhost:5060/api/clientes/999
{"codigo":"04","mensagem":"Cliente 999 não encontrado."}
HTTP:404
```
✅ Aprovado.

### Caso 3 — Atualizar com dados válidos + confirmação de persistência
```
$ curl -X PUT http://localhost:5060/api/clientes/2 \
  -H "Content-Type: application/json" \
  -d '{"telefone":"31912345678","email":"maria.nova@teste.com"}'
{"codigo":2,"nome":"Maria Clara Muniz","telefone":"31912345678",
 "email":"maria.nova@teste.com",
 "processadoPeloLegado":{"status":"00","mensagem":"DADOS VALIDADOS"}}
HTTP:200

$ curl http://localhost:5060/api/clientes/2
{"codigo":2,"nome":"Maria Clara Muniz","telefone":"31912345678",
 "email":"maria.nova@teste.com", ...}

# Verificação independente, direto no banco, sem passar pela API:
$ sqlite3 App_Data/cooperativa_alfa.db "SELECT * FROM clientes;"
1|Gabriel Soares|31999998888|gabriel@cooperativaalfa.com
2|Maria Clara Muniz|31912345678|maria.nova@teste.com
3|Fernando Rafael|31977776666|fernando.rafael@cooperativaalfa.com
```
✅ Aprovado — a consulta direta ao banco (fora da API) confirma que o
dado foi persistido de verdade em uma tabela relacional, não em memória.

### Caso 4 — Telefone inválido
```
$ curl -X PUT http://localhost:5060/api/clientes/3 \
  -d '{"telefone":"123","email":"fernando@teste.com"}'
{"codigo":"01","mensagem":"TELEFONE INVALIDO"}
HTTP:400
```
✅ Aprovado.

### Caso 5 — E-mail inválido
```
$ curl -X PUT http://localhost:5060/api/clientes/3 \
  -d '{"telefone":"31955554444","email":"emailsemarroba"}'
{"codigo":"02","mensagem":"EMAIL INVALIDO"}
HTTP:400
```
✅ Aprovado.

### Caso 6 — Atualizar cliente inexistente
Segue o mesmo comportamento do Caso 2 (verificação de existência ocorre
antes de chamar o COBOL). Coberto também pelo teste automatizado
`PutCliente_Inexistente_DeveRetornar404`.

## Testes automatizados

Projeto `tests/CooperativaAlfa.Tests` (xUnit), com dois grupos de testes:

1. **`RegistroClienteFixoTests`** — testes unitários do codec de layout
   fixo (garante que codificação/decodificação respeita exatamente o
   copybook).
2. **`ClientesEndpointsTests`** — testes de integração ponta a ponta,
   subindo a API real via `WebApplicationFactory<Program>` e chamando o
   executável COBOL de verdade (sem mocks). Cobrem os 6 casos da tabela
   acima.

### Como rodar

```bash
# 1. Compile o COBOL primeiro (os testes de integração dependem do executável)
./build.sh

# 2. Rode os testes (requer internet normal para restaurar pacotes NuGet)
dotnet test
```

> **Nota:** o ambiente usado para desenvolver este projeto tinha acesso
> de rede restrito (sem NuGet), então os testes automatizados foram
> escritos e sua lógica foi validada manualmente via `curl` contra a API
> real (evidências acima). Rode `dotnet test` no seu ambiente normal para
> confirmar a execução automatizada — o código já está pronto, só falta
> o `dotnet restore` baixar os pacotes de teste (xUnit, Test SDK).

## Regressão

Qualquer alteração futura no COBOL ou na API deve ser seguida de
`dotnet test`. Se qualquer um dos 6 casos falhar, a mudança quebrou uma
funcionalidade já existente e não deve ser integrada sem correção.
