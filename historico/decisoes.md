# Histórico de decisões (TP1 a TP5)

Registro das decisões técnicas e de gestão do projeto. A fonte de cada entrada está indicada entre parênteses.

## TP1: Definição do problema

- Domínio: agendamento de horários em barbearias (`README.md`, seção "Problema").
- Escopo inicial priorizado em alta, média e baixa prioridade (`README.md`, seção "Escopo inicial priorizado").
- Primeiro registro do repositório raiz: setembro de 2026 (`files/barberis-git-backup.bundle`).

## TP2 e TP3: Requisitos, backlog e sprints

- Requisitos funcionais RF01 a RF08 e não funcionais em `README-backlog.md`.
- Quatro sprints planejadas, iniciando em 26/10, 09/11, 23/11 e 07/12/2026, com 12 itens e 37 dias planejados (`README-sprints.md`).
- Destino de deploy definido como Azure, com segredos em cofre (premissa do TP3).

## TP4: Implementação guiada por especificação

- Backend em .NET 8 com autenticação JWT e papéis de barbeiro e cliente.
- Frontend em Angular 17 e mobile em Flutter, restrito ao papel de barbeiro (`README.md`, seção "Plataformas").
- Banco SQLite criado por `EnsureCreated`, sem migrations (`README.md`, seção de execução).

## Evolução pós-TP4: pivô para SaaS e refatoração

- Cada barbeiro tem a própria barbearia, acessada por apelido (`@`), por exemplo `/barbearias/barbeariacentral`.
- Busca de barbearias por proximidade, com raio em quilômetros.
- Entrada por três caminhos: link direto, link vindo do Google e busca interna.
- Carrinho de serviços e pacotes, com cadastro do cliente solicitado no final do agendamento.
- Backend: camada `Repository` como acesso a dados; regras de negócio concentradas em `Services`; DTOs e Models separados; middleware de exceção.
- Classes estáticas removidas dos serviços e mantidas apenas em utilitários.
- Frontend: CSS por componente e por página, com estilo global mais genérico, e login e cadastro separados por papel.
- Repositórios separados por diretório: `barberis-backend`, `barberis-frontend` e `barberis-mobile`.

## TP5: Entrega e governança

- Pipeline de CI/CD em GitHub Actions para os três repositórios (`pipeline/README.md`).
- Sem deploy por enquanto: a hospedagem (Azure ou outra) ainda não foi decidida, e a premissa do TP3 fica em aberto. O banco continua SQLite local.
- Dockerfile em cada repositório: backend com estágio de teste, frontend com Nginx e proxy `/api`, mobile com geração do APK dentro do container. As imagens são construídas e testadas no pipeline, sem publicação.
- Avaliação de riscos com mitigações (`governanca/avaliacao-riscos.md`).
- Política de revisão humana (`governanca/politica-revisao-humana.md`).
- Relatório consolidado em `GIOVANI_FERREIRA_PB_TP5.PDF`.

## Decisões em aberto

- Remover segredos versionados e rotacionar credenciais (R01).
- Trocar `EnsureCreated` por migrations e definir a persistência do banco em produção (R03).
- Migrar o token de `localStorage` para cookie `HttpOnly` (R02).
