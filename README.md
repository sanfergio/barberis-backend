# Barberis - Backend

API REST do sistema de barbearias, feita em .NET 10 com Entity Framework Core. Usa PostgreSQL (Neon) quando `DATABASE_URL` está definida no `.env` e SQLite local caso contrário.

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

## Configuração do `.env`

A API lê o arquivo `Barbershop.Api/.env` ao iniciar. Ele não vai para o git. Crie-o a partir do modelo:

```bash
cd Barbershop.Api
cp .env.example .env
```

Preencha as variáveis:

- `DATABASE_URL`: connection string PostgreSQL do Neon (use a versão pooled, com `-pooler` no host). Se estiver vazia ou ausente, a API usa o SQLite local.
- `Jwt__Chave`: chave de assinatura do JWT, com pelo menos 32 caracteres.
- `EmailJs__ServiceId`, `EmailJs__TemplateId`, `EmailJs__PublicKey` e `EmailJs__PrivateKey`: credenciais do EmailJS, usadas para enviar o código de 4 dígitos no login e no cadastro. O template precisa das variáveis `{{to_email}}` e `{{codigo}}`, e a opção de acesso à API para aplicações não-browser deve estar ativada.

## Banco de dados

Com `DATABASE_URL` definida, a API conecta no PostgreSQL do Neon e cria as tabelas no primeiro start. Sem ela, usa o arquivo SQLite `Barbershop.Api/barbershop.db`, criado automaticamente, e para zerar os dados basta apagar esse arquivo.

Não há senha: o login e o cadastro são feitos por e-mail, com um código de 4 dígitos válido por 10 minutos. Solicite o código em `POST /api/auth/{barbeiro|cliente}/{login|cadastro}/codigo`.

Contas de parceiros e clientes ficam nas tabelas `Barbeiros` e `Clientes`. A aplicação cria tabelas apenas em bancos novos; alterações em bancos existentes precisam de migração. O script `sql/remover-contas-legadas.sql` remove `Usuarios` e `Barbearias.DonoId` após a cópia e validação dos dados e o deploy do backend que usa as novas tabelas.

O parceiro pode atualizar ou remover profissionais pelos endpoints `PUT` e `DELETE /api/barbearias/{id}/profissionais/{profissionalId}`. A remoção desativa o profissional, preserva o histórico e retorna 409 se houver agendamentos confirmados futuros ou em andamento. O campo `nome` na atualização de perfil da barbearia é opcional para manter a compatibilidade com clientes existentes.

O anúncio é publicado automaticamente quando há endereço validado pelo ViaCEP, ao menos uma imagem, um barbeiro ativo e um serviço ativo. O proprietário consulta anúncios incompletos em `GET /api/barbearias/minhas/{id}`. Para criar ou alterar endereço, envie `cep`, `numero` e, opcionalmente, `complemento`; a API consulta o ViaCEP e a BrasilAPI antes de salvá-lo. Latitude e longitude são estimadas pelo CEP, sem precisão garantida para o número. Se a localização não estiver disponível, a alteração não é salva. Endereços existentes mantêm as coordenadas anteriores até serem confirmados novamente.

Serviços e pacotes são atualizados por `PUT /api/barbearias/{id}/servicos/{servicoId}` e removidos por `DELETE` na mesma rota. A remoção desativa o item e preserva agendamentos existentes. Um serviço presente em pacote ativo não pode ser removido até o pacote ser alterado ou removido.

Em bancos existentes, aplique `sql/status-anuncio.sql` no PostgreSQL ou `sql/status-anuncio-sqlite.sql` no SQLite antes de iniciar o backend atualizado. Esses scripts não apagam dados: endereços anteriores ficam pendentes de validação e os anúncios indisponíveis até o parceiro confirmar o endereço no painel. Teste primeiro em uma cópia ou branch do banco e faça backup antes de aplicar em produção.

## Configuração

| Arquivo | Para que serve |
| --- | --- |
| `Barbershop.Api/.env` | Variáveis de ambiente locais: `DATABASE_URL`, `Jwt__Chave`, `EmailJs__*` (não versionado) |
| `Barbershop.Api/.env.example` | Modelo do `.env`, só com os nomes das variáveis |
| `Barbershop.Api/appsettings.json` | Connection string do SQLite (`ConnectionStrings:DefaultConnection`), fuso horário e emissor/audiência do JWT |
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
