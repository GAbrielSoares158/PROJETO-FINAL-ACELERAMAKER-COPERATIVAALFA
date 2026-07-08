# Projeto Final COBOL — AceleraMaker Montreal

**Criador:** Gabriel Soares

---

Solução que permite consultar e atualizar o cadastro de clientes de uma
cooperativa financeira, preservando o processamento em um programa
COBOL legado e expondo tudo através de uma API .NET 8 moderna.
## Pré-requisitos

- **.NET 8 SDK**
- **GnuCOBOL** (`gnucobol4` ou `gnucobol` no Ubuntu/Debian; `brew install gnu-cobol` no macOS)

Instalação no Ubuntu/Debian:
```bash
sudo apt-get update
sudo apt-get install -y dotnet-sdk-8.0 gnucobol4
```

## Estrutura do projeto

```
CooperativaAlfa/
├── copybook/CLIENTE.cpy          # Contrato único de dados (fonte da verdade)
├── cobol/CADCLI.cbl              # Programa COBOL legado (validação/processamento)
├── api/CooperativaAlfa.Api/      # API ASP.NET Core 8
│   ├── Models/                   # Modelos de domínio (Cliente, DTOs)
│   ├── Data/                     # Repositório de persistência (SQLite via P/Invoke)
│   ├── Services/                 # Ponte COBOL + codec de layout fixo
│   ├── wwwroot/                  # Frontend (HTML/JS) do atendente
│   └── cobol-bin/CADCLI          # Executável COBOL compilado (gerado pelo build.sh)
├── tests/CooperativaAlfa.Tests/  # Testes automatizados (xUnit)
├── docs/
│   ├── Arquitetura.md
│   ├── EstruturaCompartilhada.md
│   ├── PlanoDeTestes.md
│   └── RelatorioIA.md
├── build.sh
└── run.sh
```

## Como compilar e rodar

```bash
./build.sh   # compila o COBOL e o projeto .NET
./run.sh     # sobe a API em http://localhost:5050
```

Abra `http://localhost:5050` no navegador para usar a interface do
atendente, ou chame a API diretamente:

```bash
# Consultar cliente
curl http://localhost:5050/api/clientes/1

# Atualizar contato
curl -X PUT http://localhost:5050/api/clientes/1 \
  -H "Content-Type: application/json" \
  -d '{"telefone":"31999998888","email":"novo@email.com"}'
```

Clientes de exemplo já cadastrados: códigos `1`, `2` e `3` (veja
`Data/SqliteClienteRepository.cs`).

## Rodar os testes automatizados

```bash
./build.sh     # garante que o executável COBOL existe antes dos testes
dotnet test
```

## ✅ Persistência: SQLite

O requisito não funcional pede um banco de dados robusto. Este projeto
usa **SQLite**, acessado via P/Invoke direto na biblioteca
nativa `libsqlite3`. 

O arquivo do banco fica em `App_Data/cooperativa_alfa.db` e pode ser
inspecionado com o `sqlite3` CLI padrão, fora da API:
```bash
sqlite3 api/CooperativaAlfa.Api/App_Data/cooperativa_alfa.db "SELECT * FROM clientes;"
```

Essa decisão está isolada atrás da interface `IClienteRepository`
(`Data/IClienteRepository.cs`). Se no seu ambiente o NuGet funciona
normalmente e você quer usar SQL Server/PostgreSQL/EF Core em vez de
SQLite puro, é só implementar uma nova classe:

```csharp
public class EfCoreClienteRepository : IClienteRepository { ... }
```

e trocar a linha de registro em `Program.cs`:
```csharp
builder.Services.AddSingleton<IClienteRepository>(new SqliteClienteRepository(caminhoDados));
// troque por:
builder.Services.AddDbContext<AppDbContext>(...);
builder.Services.AddScoped<IClienteRepository, EfCoreClienteRepository>();
```

Isso é exatamente o tipo de decisão que vale documentar no seu Relatório
de Utilização de IA (veja `docs/RelatorioIA.md`).

## Documentos exigidos pelo edital

| Entregável | Arquivo |
|---|---|
| Código-fonte | Este repositório |
| Documento de Arquitetura | `docs/Arquitetura.md` |
| Estrutura Compartilhada | `docs/EstruturaCompartilhada.md` |
| Plano de Testes | `docs/PlanoDeTestes.md` |
| Testes Automatizados | `tests/CooperativaAlfa.Tests/` |
| Relatório de Utilização de IA | `docs/RelatorioIA.md` |

