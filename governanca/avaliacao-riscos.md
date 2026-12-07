# Avaliação de riscos de segurança e qualidade

Esta avaliação cobre os componentes gerados com apoio de IA ao longo do projeto (backend, frontend e mobile). Cada risco foi identificado a partir de evidência no código.

Escala: probabilidade (B/M/A) × impacto (B/M/A). Prioridade: Alta, Média ou Baixa.

## Riscos identificados

| ID | Risco | Evidência no código | Prob. | Impacto | Prioridade |
|---|---|---|---|---|---|
| R01 | Segredos versionados: chave JWT e senha de seed do barbeiro em texto puro | `backend/Barbershop.Api/appsettings.Development.json` (`Jwt:Chave`, `Barbeiro:Senha`) | A | A | Alta |
| R02 | Token JWT armazenado em `localStorage`, exposto a XSS | `frontend/src/app/core/auth/auth.service.ts` | M | A | Alta |
| R03 | Banco criado por `EnsureCreated`, sem migrations formais; bancos existentes dependem de scripts SQL manuais | `backend/Barbershop.Api/Program.cs`, `backend/sql/` | A | M | Alta |
| R04 | Swagger habilitado em todos os ambientes, expondo a superfície da API | `backend/Barbershop.Api/Program.cs` (`UseSwagger`/`UseSwaggerUI` sem condição) | A | B | Média |
| R05 | `AllowedHosts: "*"` e ausência de `UseHttpsRedirection` | `backend/Barbershop.Api/appsettings.json`, `Program.cs` | M | M | Média |
| R06 | Token com validade de 8 horas, sem renovação nem revogação | `backend/Barbershop.Api/Services/TokenService.cs` (linha 29) | M | M | Média |
| R07 | Mobile usa HTTP em texto puro como padrão de desenvolvimento | `mobile/lib/barbearia_api.dart` (linha 24, `http://10.0.2.2:5000`) | M | M | Média |
| R08 | Fontes carregadas de domínio externo, com transferência do IP do usuário (LGPD) | `frontend/src/index.html` (linhas 9–11, Google Fonts) | A | B | Baixa |
| R09 | Cobertura de testes das regras de agenda permanece desigual entre web e mobile | Testes backend e frontend; cobertura mobile ainda reduzida | M | M | Média |
| R10 | Dependências sem monitoramento automático | Ausência de Dependabot e de auditoria bloqueante no pipeline | M | M | Média |
| R11 | Imagens Docker não validadas localmente e configuração operacional de produção fora dos workflows | Workflows constroem/testam imagens; autodeploy Render informado pelo responsável, sem etapa declarada nos YAMLs | M | A | Alta |

## Controles já existentes

- Senhas armazenadas com `PasswordHasher` (`AuthService.cs`), não em texto puro.
- Índice único em `Email` e `Nickname` (`AppDbContext.cs`, linhas 49 e 53).
- Índice único `ProfissionalId + DataHoraInicio` em agendamentos (`AppDbContext.cs`, linhas 43–44), que impede dupla marcação no banco.
- Autorização por papel com `[Authorize(Roles=...)]` nos controllers.
- Middleware de tratamento de exceção (`ExceptionHandlingMiddleware`), que evita vazamento de stack trace.
- Sessão do mobile mantida apenas em memória.
- Na validação local de 7/12/2026, 58 testes backend e 55 testes frontend passaram; os workflows continuam exigindo build e testes.

## Mitigações propostas

| ID | Mitigação | Responsável | Prazo sugerido |
|---|---|---|---|
| R01 | Remover os valores de `appsettings.Development.json` e usar User Secrets ou variáveis de ambiente. Rotacionar a chave JWT e a senha de seed. Se o repositório for público, considerar reescrever o histórico. | Dev backend | Imediato |
| R02 | Migrar o token para cookie `HttpOnly`, `Secure`, `SameSite=Strict`. Enquanto isso, manter a validade curta e aplicar Content Security Policy. | Dev frontend | Curto prazo |
| R03 | Adotar migrations versionadas e tratar os scripts SQL existentes como migrações explícitas, testadas antes de aplicar em bancos existentes. | Dev backend | Curto prazo |
| R04 | Habilitar Swagger apenas em `Development`, com `if (app.Environment.IsDevelopment())`. | Dev backend | Curto prazo |
| R05 | Restringir `AllowedHosts` por ambiente e adicionar `UseHttpsRedirection`. | Dev backend | Curto prazo |
| R06 | Reduzir a validade para 1 hora e adicionar renovação de token. | Dev backend | Médio prazo |
| R07 | Usar HTTPS nas URLs de produção e manter HTTP apenas em configuração de desenvolvimento, controlada por variável. | Dev mobile | Médio prazo |
| R08 | Hospedar as fontes localmente e remover a dependência externa. | Dev frontend | Médio prazo |
| R09 | Adicionar testes para as regras de conflito de agenda e de cancelamento antes de alterar essas regras. | Todos | Contínuo |
| R10 | Ativar Dependabot nos três repositórios e manter `npm audit` e `dotnet list package --vulnerable` no pipeline. | Mantenedor | Curto prazo |
| R11 | Validar containers em CI e conferir a configuração externa do Render, variáveis de runtime, persistência e gates humanos antes de releases. | Mantenedor | Contínuo |

## Riscos específicos de código gerado por IA

- Código plausível mas incorreto: as regras de agenda e de cancelamento precisam de revisão humana e de teste antes de merge.
- Complexidade desnecessária: o projeto evitou metodologias avançadas, e a revisão deve confirmar isso em cada PR.
- Dependências sugeridas sem verificação: cada novo pacote deve ser confirmado no registro oficial e no `dotnet list package --vulnerable`.
