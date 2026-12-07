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
- `EmailJs__ServiceId`, `EmailJs__TemplateId`, `EmailJs__PublicKey` e `EmailJs__PrivateKey`: credenciais do EmailJS, usadas para enviar o código de 4 dígitos no login e no cadastro. O template usa `{{email}}` como destinatário e `{{passcode}}` para o código; a opção de acesso à API para aplicações não-browser deve estar ativada.
- `EmailJs__ReminderTemplateId=template_kouycqj`: template do EmailJS para confirmação, cancelamento, remarcação e lembretes. Publique `email/notificacao-agendamento.html` no template, configure o destinatário como `{{email}}` e o assunto como `{{titulo}}`. O conteúdo usa `{{mensagem}}`, `{{nome_cliente}}` (destinatário), `{{nome_agendado}}` (cliente), `{{nome_barbearia}}`, `{{nome_profissional}}`, `{{data_hora}}`, `{{data_hora_anterior}}` e `{{servicos}}`. Configure também essa variável no Render.

O parceiro e o cliente consultam suas próprias notificações em `GET /api/notificacoes` e as marcam como lidas em `POST /api/notificacoes/{id}/lida`; a leitura é independente para cada destinatário. O fluxo autenticado `GET /api/notificacoes/fluxo` informa atualizações em tempo real sem incluir dados pessoais; a caixa é consultada novamente após cada evento e reconexão. `GET /api/notificacoes/lembretes` lista, apenas para o parceiro, os agendamentos confirmados das próximas 24 horas; `GET /api/agenda/lembretes` continua disponível para compatibilidade.

A agenda exibe agendamentos confirmados, cancelados e concluídos; apenas os confirmados ocupam horários. Confirmados são concluídos após o fim do atendimento, na consulta ou pelo processamento periódico. `GET /api/agenda/mes` informa por dia os campos `confirmado`, `concluido` e `cancelado`; `agendado` continua indicando confirmado ou concluído para compatibilidade.
Cliente e parceiro podem remarcar repetidamente para um horário futuro livre. Uma remarcação de agendamento confirmado altera seu horário; em agendamento cancelado ou concluído cria outro confirmado e preserva o histórico. Registros antigos com status remarcado permanecem no banco para preservar o histórico, mas não aparecem como agendamentos ativos. O parceiro usa `POST /api/agenda/agendamentos/{id}/cancelar` ou `POST /api/agenda/agendamentos/{id}/remarcar`, informando `dataHoraInicio` na hora local da barbearia. As operações notificam cliente e parceiro.

Confirmação, cancelamento e remarcação são registrados na mesma transação que o agendamento. O worker é acionado após a alteração e envia e-mails separadamente ao cliente e ao parceiro, com nova tentativa periódica em caso de falha. O lembrete anterior ao horário continua sendo enviado ao cliente nas 24 horas anteriores. A aceitação pelo EmailJS não comprova entrega; uma falha depois da aceitação pode causar duplicação. Agendamentos antigos sem cliente vinculado não possuem destinatário de e-mail do cliente e são registrados no log.

O fluxo usa conexões HTTP contínuas e atualiza imediatamente conexões na mesma instância da API. Com múltiplas instâncias, clientes sincronizam também a cada 15 segundos; a lista persistida é recuperada após reconexão. O proxy deve encaminhar `/api/notificacoes/fluxo` sem armazenar ou interromper o streaming. Verifique o comportamento do rewrite no Render após o deploy.
- `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`, `AWS_ENDPOINT_URL_S3` e `AWS_REGION`: credenciais e endpoint do Neon Object Storage para a branch usada pelo banco. Em produção, configure essas variáveis no ambiente do backend, sem adicioná-las ao repositório.

O bucket privado `uploads` é declarado em `neon.ts`. Depois de vincular a branch, `neon deploy` o cria e grava as variáveis em `.env.local` na raiz do backend. Ao executar a API na raiz do backend ou em `Barbershop.Api`, apenas as variáveis `AWS_*` desse arquivo são carregadas se ainda não estiverem no ambiente; o `DATABASE_URL` existente não é substituído. Mantenha `.env.local` privado.

## Banco de dados

Com `DATABASE_URL` definida, a API conecta no PostgreSQL do Neon e cria as tabelas no primeiro start. Sem ela, usa o arquivo SQLite `Barbershop.Api/barbershop.db`, criado automaticamente, e para zerar os dados basta apagar esse arquivo.

Não há senha: o login e o cadastro são feitos por e-mail, com um código de 4 dígitos válido por 10 minutos. Solicite o código em `POST /api/auth/{barbeiro|cliente}/{login|cadastro}/codigo`.

Cada código permite até cinco tentativas inválidas. Em bancos existentes, aplique `sql/codigos-autenticacao-tentativas.sql` antes do deploy; os endpoints de validação também limitam a 60 requisições por minuto por endereço IP.

Contas de parceiros e clientes ficam nas tabelas `Barbeiros` e `Clientes`. A aplicação cria tabelas apenas em bancos novos; alterações em bancos existentes precisam de migração. O script `sql/remover-contas-legadas.sql` remove `Usuarios` e `Barbearias.DonoId` após a cópia e validação dos dados e o deploy do backend que usa as novas tabelas.

`EnsureCreated()` não atualiza bancos existentes. Um SQLite local criado por uma versão anterior pode não ter a tabela `CodigosAutenticacao` e ainda exigir a coluna `Usuarios.SenhaHash`, incompatível com o cadastro atual. Para um banco local descartável, pare a API e apague `Barbershop.Api/barbershop.db`; na próxima inicialização, o schema atual será criado. Isso apaga todos os dados e não deve ser feito em bancos com dados a preservar ou em produção; nesses casos, aplique uma migração de schema.

O parceiro pode atualizar ou remover profissionais pelos endpoints `PUT` e `DELETE /api/barbearias/{id}/profissionais/{profissionalId}`. A remoção desativa o profissional, preserva o histórico e retorna 409 se houver agendamentos confirmados futuros ou em andamento. O campo `nome` na atualização de perfil da barbearia é opcional para manter a compatibilidade com clientes existentes.

O anúncio é publicado automaticamente quando há endereço validado pelo ViaCEP, ao menos uma imagem, um barbeiro ativo e um serviço ativo. O proprietário consulta anúncios incompletos em `GET /api/barbearias/minhas/{id}`. Para criar ou alterar endereço, envie `cep`, `numero` e, opcionalmente, `complemento`; a API consulta o ViaCEP e a BrasilAPI antes de salvá-lo. Latitude e longitude são estimadas pelo CEP, sem precisão garantida para o número. Se a localização não estiver disponível, a alteração não é salva. Endereços existentes mantêm as coordenadas anteriores até serem confirmados novamente.

O parceiro envia até cinco imagens PNG, JPG/JPEG ou WebP de até 5 MB e 40 megapixels em `POST /api/barbearias/{id}/imagens/upload`, com o campo multipart `arquivo`. A primeira é a foto de perfil, alterável em `PUT /api/barbearias/{id}/imagens/{imagemId}/principal`; `DELETE` na rota da imagem a remove. As imagens do Neon usam links temporários de uma hora; URLs antigas são preservadas. Se a remoção no armazenamento falhar depois da exclusão do cadastro, a API registra o erro e informa a necessidade de limpeza.

Serviços e pacotes são atualizados por `PUT /api/barbearias/{id}/servicos/{servicoId}` e removidos por `DELETE` na mesma rota. A remoção desativa o item e preserva agendamentos existentes. Um serviço presente em pacote ativo não pode ser removido até o pacote ser alterado ou removido.

Em bancos existentes, aplique `sql/status-anuncio.sql` no PostgreSQL ou `sql/status-anuncio-sqlite.sql` no SQLite antes de iniciar o backend atualizado. Esses scripts não apagam dados: endereços anteriores ficam pendentes de validação e os anúncios indisponíveis até o parceiro confirmar o endereço no painel. Teste primeiro em uma cópia ou branch do banco e faça backup antes de aplicar em produção.

Avaliações são públicas em `GET /api/barbearias/{id}/avaliacoes` e podem ser criadas por clientes autenticados em `POST` na mesma rota, com `profissionalId` de um barbeiro ativo da barbearia, `nota` de 1 a 5 e `comentario` de até 500 caracteres. As chaves estrangeiras vinculam cada avaliação ao cliente, à barbearia e ao profissional dessa barbearia. Apenas anúncios publicados podem receber e exibir avaliações. A busca inclui média e quantidade reais.

Em bancos existentes, a tabela de avaliações deve ser criada antes do deploy deste backend: use `sql/avaliacoes.sql` no PostgreSQL ou `sql/avaliacoes-sqlite.sql` no SQLite. Teste o script correspondente em uma cópia ou branch e faça backup antes de aplicá-lo em produção. Sem essa migração, a busca e as avaliações não funcionarão.

O cadastro de clientes exige o aceite da versão 1.0 dos termos e registra a data/hora UTC e a versão aceita. Em bancos existentes, aplique `sql/aceite-termos-postgres.sql` ou `sql/aceite-termos-sqlite.sql`. Os lembretes precisam de `sql/lembretes-agendamento-postgres.sql` ou `sql/lembretes-agendamento-sqlite.sql`; as notificações precisam de `sql/notificacoes-agendamento-postgres.sql` ou `sql/notificacoes-agendamento-sqlite.sql`, seguidos de `sql/eventos-notificacoes-postgres.sql` ou `sql/eventos-notificacoes-sqlite.sql`. Verifique o schema existente antes de aplicar os scripts, teste-os em uma cópia/branch e faça backup antes da implantação; não reaplique scripts já executados.

Para a caixa de notificações do cliente, aplique também `sql/notificacoes-cliente-postgres.sql` ou `sql/notificacoes-cliente-sqlite.sql` no banco existente, depois das migrações anteriores e antes de iniciar o backend atualizado.

Para permitir remarcações repetidas e preservar os horários de cada notificação, aplique `sql/remarcacoes-repetidas-postgres.sql` ou `sql/remarcacoes-repetidas-sqlite.sql` após as migrações anteriores. Teste primeiro em uma cópia e faça backup; os scripts não devem ser reaplicados.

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
