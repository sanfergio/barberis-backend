# Pipeline de entrega contínua (CI/CD)

O pipeline é definido com GitHub Actions em um workflow por repositório:

- `barberis-backend/.github/workflows/ci-cd.yml`
- `barberis-frontend/.github/workflows/ci-cd.yml`
- `barberis-mobile/.github/workflows/ci-cd.yml`

Este diretório documenta o que cada etapa verifica. A configuração executável fica nos repositórios acima.

## Gatilhos

| Evento | Etapas executadas |
|---|---|
| `pull_request` para `main` | Build e testes |
| `push` para `main` | Build e testes |

## Backend (.NET 10)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `dotnet restore` | Dependências NuGet resolvem | Sim |
| `dotnet build -c Release` | O código compila sem erro | Sim |
| `dotnet test` | Suíte de testes de serviços, autenticação, barbearias, agendamentos, bloqueios, agenda semanal e lembretes | Sim |
| `dotnet list package --vulnerable` | Pacotes NuGet com vulnerabilidades conhecidas | Não (informativo) |
| `docker build --target test` | Executa `dotnet test` dentro do container de build | Sim |
| `docker build` | Gera a imagem (ASP.NET 10, porta 8080, usuário não root) | Sim |
| Smoke test | Sobe o container e exige HTTP 200 em `/swagger/index.html` | Sim |

## Frontend (Angular 22)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `npm ci` | Instalação reprodutível pelo `package-lock.json` | Sim |
| `npm audit --audit-level=high` | Dependências npm com vulnerabilidade alta ou crítica | Não (informativo) |
| `npm run build -- --configuration production` | Compilação de produção sem erro de template ou tipo | Sim |
| `ng test --watch=false --browsers=ChromeHeadless` | Testes unitários (Karma) | Sim |
| `docker build` | Gera a imagem Nginx com o build de produção do Angular | Sim |
| Smoke test | Sobe o container e exige resposta HTTP em `/` | Sim |

## Mobile (Flutter)

| Etapa | O que verifica | Bloqueia? |
|---|---|---|
| `flutter pub get` | Dependências resolvem | Sim |
| `flutter analyze` | Análise estática (lints do Dart) | Sim |
| `flutter test` | Testes unitários e de widget | Sim |
| `flutter build apk --release` | Geração do APK em modo release | Sim |
| `docker build --target apk` | Gera o APK dentro do container Flutter, com `API_URL` padrão | Sim |

A publicação na loja não é automatizada. Ela exige chave de assinatura guardada fora do repositório e segue como passo manual com revisão humana (ver `governanca/politica-revisao-humana.md`).

## Deploy

Os workflows não contêm uma etapa de deploy. Segundo a configuração informada pelo responsável do projeto, os serviços do Render fazem autodeploy depois que a pipeline passa. Essa configuração está fora destes arquivos e não foi verificada diretamente no painel do Render; portanto, o pipeline localmente documenta build, testes e containers, enquanto o autodeploy depende da configuração externa do Render.

## Segredos e variáveis

Os testes do container recebem um valor fictício de `Jwt__Chave` apenas para o smoke test. Credenciais de runtime, como `DATABASE_URL`, JWT e EmailJS, devem ser configuradas no ambiente do serviço hospedado e não gravadas no repositório ou na imagem.

## Limitações conhecidas

- O resultado dos workflows deve ser confirmado no GitHub Actions; a execução local não substitui essa evidência.
- Na validação local de 7/12/2026, 58 testes do backend e 55 testes do frontend passaram. O build de produção do frontend também passou com a otimização de fontes externas desativada; Docker e Flutter não foram validados localmente.
- O backend usa SQLite local com `EnsureCreated`; em produção depende da configuração externa de `DATABASE_URL`. `EnsureCreated` não atualiza bancos existentes, que precisam dos scripts de schema descritos no README do backend.
- O frontend espera o backend em `BACKEND_URL` (padrão `http://backend:8080`). Essa variável deve apontar para a API em cada ambiente em que o container for executado.
