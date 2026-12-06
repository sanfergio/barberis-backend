# Barberis - Backend

API REST do sistema de barbearias, feita em .NET 10 com Entity Framework Core e SQLite.

## Pré-requisitos

- [.NET SDK 10.0](https://dotnet.microsoft.com/download/dotnet/10.0) (confira com `dotnet --version`, deve começar com `10.`)
- Git

## Instalação

```bash
git clone https://github.com/sanfergio/barberis-backend.git
cd barberis-backend
dotnet restore Barbershop.sln
```

## Executar localmente

```bash
cd Barbershop.Api
dotnet run --launch-profile http
```

Com a API no ar:

- API: `http://localhost:5000`
- Swagger: `http://localhost:5000/swagger`

O banco é um arquivo SQLite (`Barbershop.Api/barbershop.db`). Ele é criado automaticamente na primeira execução, junto com as tabelas. Para zerar os dados, pare a API e apague esse arquivo.

Na primeira execução também é criado um usuário barbeiro de desenvolvimento, definido em `appsettings.Development.json`:

- E-mail: `barbeiro@barberis.local`
- Senha: `barbeiro123`

Esses valores são só para desenvolvimento. Troque antes de qualquer uso fora da máquina local, junto com a chave `Jwt:Chave`.

## Configuração

| Arquivo | Para que serve |
| --- | --- |
| `Barbershop.Api/appsettings.json` | Connection string do SQLite (`ConnectionStrings:DefaultConnection`), fuso horário e emissor/audiência do JWT |
| `Barbershop.Api/appsettings.Development.json` | Chave JWT de desenvolvimento e usuário barbeiro inicial |
| `Barbershop.Api/Properties/launchSettings.json` | Porta usada pelo perfil `http` (`5000`) |

## Testes

Na raiz do backend:

```bash
dotnet test Barbershop.sln
```

Os testes de integração sobem a API com um arquivo SQLite temporário próprio e não usam o `barbershop.db`.

## Estrutura

```
Barbershop.Api/
  Controllers/    endpoints REST
  Services/       regras de negócio
  Repositories/   acesso ao banco (CRUD)
  Models/         entidades do banco
  Dtos/           payloads de entrada e saída
  Middleware/     tratamento global de exceções
  Data/           AppDbContext e seed do barbeiro
Barbershop.Api.Tests/
  Testes de integração dos endpoints
```

## Problemas comuns

- **Porta 5000 ocupada:** encerre o processo que está usando a porta ou altere a URL em `launchSettings.json`. Se mudar, ajuste também `proxy.conf.json` no frontend.
- **`dotnet run` falha com `MSB4062` citando `Microsoft.NET.ProjectData.targets`:** o terminal integrado do VS Code pode receber variáveis da extensão C# Dev Kit (`CustomAfterMicrosoftCommonTargets`, `EnableProjectDataOnBuild`). O `Barbershop.Api.csproj` já ignora essas variáveis, então o `dotnet run` funciona mesmo com elas definidas. Se o erro voltar, feche e reabra o terminal.
- **`dotnet` não encontrado:** confirme a instalação do SDK 10 e reabra o terminal.
