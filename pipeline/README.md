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
| `dotnet publish` | Gera o artefato de publicação | Sim |
| Deploy (Azure App Service) | Publica no ambiente `producao` | Exige aprovação do revisor |

## Frontend (Angular 17)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `npm ci` | Instalação reprodutível pelo `package-lock.json` | Sim |
| `npm audit --audit-level=high` | Dependências npm com vulnerabilidade alta ou crítica | Não (informativo) |
| `npm run build -- --configuration production` | Compilação de produção sem erro de template ou tipo | Sim |
| `ng test --watch=false --browsers=ChromeHeadless` | Testes unitários (Karma) | Sim |
| Deploy (Azure Static Web Apps) | Publica `dist/frontend/browser` no ambiente `producao` | Exige aprovação do revisor |

## Mobile (Flutter)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `flutter pub get` | Dependências resolvem | Sim |
| `flutter analyze` | Análise estática (lints do Dart) | Sim |
| `flutter test` | Testes unitários e de widget | Sim |
| `flutter build apk --release` | Geração do APK em modo release | Sim |

A publicação na loja não é automatizada. Ela exige chave de assinatura guardada fora do repositório e segue como passo manual com revisão humana (ver `governanca/politica-revisao-humana.md`).

## Segredos e variáveis necessários

| Nome | Tipo | Uso |
|---|---|---|
| `AZURE_WEBAPP_PUBLISH_PROFILE` | Secret | Deploy do backend |
| `AZURE_WEBAPP_NAME` | Variable | Nome do App Service |
| `AZURE_STATIC_WEB_APPS_TOKEN` | Secret | Deploy do frontend |
| Ambiente `producao` | Environment | Exige revisor humano antes do deploy |

## Limitações conhecidas

- Os workflows não foram executados localmente. Foram validados apenas quanto à sintaxe YAML. O resultado real depende da primeira execução no GitHub Actions.
- O frontend e o mobile não foram compilados neste ambiente, porque Node.js e Flutter não estão instalados nele.
- O backend usa SQLite com `EnsureCreated`. O deploy no App Service exige persistência externa do arquivo de banco antes de ir para produção (risco R03 em `governanca/avaliacao-riscos.md`).
- Os nomes de recursos Azure são premissas e devem ser ajustados ao ambiente real.
