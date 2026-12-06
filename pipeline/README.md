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
| `dotnet test` | Os 35 testes de serviços, autenticação, barbearias, agendamentos e bloqueios passam | Sim |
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

Não há deploy automatizado no momento. Os containers são construídos e testados no pipeline, mas não são publicados em nenhum ambiente. O banco continua sendo SQLite local. A decisão sobre o destino de hospedagem fica em aberto.

## Segredos e variáveis

Não são usados segredos nem variáveis no pipeline. Os testes do container recebem valores fictícios de `Jwt__Chave` e `Barbeiro__Senha` apenas para o smoke test. Em execução real, esses valores devem vir de variáveis de ambiente, nunca gravados na imagem.

## Limitações conhecidas

- Os workflows não foram executados localmente. Foram validados apenas quanto à sintaxe YAML. O resultado real depende da primeira execução no GitHub Actions.
- Docker, Node.js e Flutter não estão instalados no ambiente de desenvolvimento. Os Dockerfiles do frontend e do mobile não foram construídos localmente. O backend foi validado com `dotnet test` (35 testes), mas a imagem Docker não foi construída.
- O backend usa SQLite local com `EnsureCreated`. Dentro do container o arquivo fica em `/app/data`, declarado como volume. Sem deploy, o risco de perda de dados fica restrito ao ambiente local (risco R03 em `governanca/avaliacao-riscos.md`).
- O frontend espera o backend em `BACKEND_URL` (padrão `http://backend:8080`). Essa variável deve apontar para a API em cada ambiente em que o container for executado.
