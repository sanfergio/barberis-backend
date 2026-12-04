# Pipeline de entrega contínua (CI/CD)

O pipeline é definido com GitHub Actions em um workflow por repositório:

- `barberis-backend/.github/workflows/ci-cd.yml`
- `barberis-frontend/.github/workflows/ci-cd.yml`
- `barberis-mobile/.github/workflows/ci-cd.yml`

Este diretório documenta o que cada etapa verifica. A configuração executável fica nos repositórios acima.

## Gatilhos

| Evento | Etapas executadas |
|---|---|
| `pull_request` para `main` | Build e testes (sem deploy) |
| `push` para `main` | Build, testes e deploy (com aprovação humana) |

## Backend (.NET 8)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `dotnet restore` | Dependências NuGet resolvem | Sim |
| `dotnet build -c Release` | O código compila sem erro | Sim |
| `dotnet test` | Os 35 testes de serviços, autenticação, barbearias, agendamentos e bloqueios passam | Sim |
| `dotnet list package --vulnerable` | Pacotes NuGet com vulnerabilidades conhecidas | Não (informativo) |
| `docker build --target test` | Executa `dotnet test` dentro do container de build | Sim |
| `docker build` | Gera a imagem de deploy (ASP.NET 8, porta 8080, usuário não root) | Sim |
| Smoke test | Sobe o container e exige HTTP 200 em `/swagger/index.html` | Sim |
| Deploy (Azure App Service, imagem GHCR) | Envia a imagem ao GHCR e publica no ambiente `producao` | Exige aprovação do revisor |

## Frontend (Angular 17)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `npm ci` | Instalação reprodutível pelo `package-lock.json` | Sim |
| `npm audit --audit-level=high` | Dependências npm com vulnerabilidade alta ou crítica | Não (informativo) |
| `npm run build -- --configuration production` | Compilação de produção sem erro de template ou tipo | Sim |
| `ng test --watch=false --browsers=ChromeHeadless` | Testes unitários (Karma) | Sim |
| `docker build` | Gera a imagem Nginx com o build de produção do Angular | Sim |
| Smoke test | Sobe o container e exige resposta HTTP em `/` | Sim |
| Deploy (Azure App Service, imagem GHCR) | Envia a imagem ao GHCR e publica no ambiente `producao` | Exige aprovação do revisor |

## Mobile (Flutter)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `flutter pub get` | Dependências resolvem | Sim |
| `flutter analyze` | Análise estática (lints do Dart) | Sim |
| `flutter test` | Testes unitários e de widget | Sim |
| `flutter build apk --release` | Geração do APK em modo release | Sim |
| `docker build --target apk` | Gera o APK dentro do container Flutter, com `API_URL` padrão | Sim |

A publicação na loja não é automatizada. Ela exige chave de assinatura guardada fora do repositório e segue como passo manual com revisão humana (ver `governanca/politica-revisao-humana.md`).

## Segredos e variáveis necessários

| Nome | Tipo | Uso |
|---|---|---|
| `AZURE_WEBAPP_PUBLISH_PROFILE` | Secret | Deploy do backend |
| `AZURE_WEBAPP_NAME` | Variable | Nome do App Service do backend |
| `AZURE_WEBAPP_FRONTEND_PUBLISH_PROFILE` | Secret | Deploy do frontend (container) |
| `AZURE_WEBAPP_FRONTEND_NAME` | Variable | Nome do App Service do frontend |
| Ambiente `producao` | Environment | Exige revisor humano antes do deploy |

Os containers recebem segredos da aplicação por variáveis de ambiente (`Jwt__Chave`, `Barbeiro__Senha`), configuradas no App Service e nunca gravadas na imagem.

## Limitações conhecidas

- Os workflows não foram executados localmente. Foram validados apenas quanto à sintaxe YAML. O resultado real depende da primeira execução no GitHub Actions.
- Docker, Node.js e Flutter não estão instalados no ambiente de desenvolvimento. Os Dockerfiles do frontend e do mobile não foram construídos localmente. O backend foi validado com `dotnet test` (35 testes), mas a imagem Docker não foi construída.
- O backend usa SQLite com `EnsureCreated`. Dentro do container o arquivo fica em `/app/data`, que é um volume. No App Service exige armazenamento persistente montado, senão os dados se perdem a cada reinício (risco R03 em `governanca/avaliacao-riscos.md`).
- O frontend espera o backend em `BACKEND_URL` (padrão `http://backend:8080`). No App Service é preciso configurar essa variável com a URL pública da API.
- Os nomes de recursos Azure são premissas e devem ser ajustados ao ambiente real.
