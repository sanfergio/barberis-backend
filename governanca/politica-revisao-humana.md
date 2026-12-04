# Política de revisão humana

Esta política define quais automações exigem decisão humana antes de chegar à produção. Ela vale para os três repositórios: `barberis-backend`, `barberis-frontend` e `barberis-mobile`.

## Princípios

1. Nenhuma alteração entra em `main` sem Pull Request revisado.
2. Nenhum deploy de produção ocorre sem aprovação humana no ambiente `producao`.
3. Código gerado por IA recebe a mesma revisão que código escrito por humano.
4. Segredos nunca são escritos no repositório.

## Gates humanos

| Automação | Gate humano | Quem aprova | Evidência exigida |
|---|---|---|---|
| Deploy do backend (Azure App Service) | Aprovação do ambiente `producao` | Mantenedor do projeto | Pipeline verde e descrição do PR |
| Deploy do frontend (Azure Static Web Apps) | Aprovação do ambiente `producao` | Mantenedor do projeto | Pipeline verde e teste manual do fluxo de agendamento |
| Publicação do app na loja | Manual, fora do pipeline | Mantenedor com a chave de assinatura | APK de release testado em dispositivo |
| Alteração de schema do banco | Revisão obrigatória do script de migration | Dono do backend | Script revisado e backup do banco antes de aplicar |
| Alteração de autenticação (JWT, senha, papéis) | Revisão por segundo revisor | Segundo desenvolvedor | Checklist de segurança preenchido no PR |
| Alteração de regras de agenda e cancelamento | Revisão com teste novo | Dono do backend | Teste cobrindo o caso alterado |
| Atualização de dependências (Dependabot) | Revisão do changelog e do resultado do pipeline | Mantenedor | PR com pipeline verde |
| Rotação de segredos | Execução manual e registro | Mantenedor | Registro da data e do responsável |

## Checklist para PR com código gerado por IA

- [ ] O código foi lido e entendido por quem submete o PR.
- [ ] Nenhum segredo, token ou senha foi incluído.
- [ ] Novos pacotes foram verificados no registro oficial.
- [ ] Testes cobrem o comportamento alterado.
- [ ] A alteração não introduz complexidade desnecessária.
- [ ] Mudanças de autenticação ou de agenda passaram por segundo revisor.

## Revisão periódica

- A cada sprint: revisar os riscos de `governanca/avaliacao-riscos.md` e atualizar o status.
- A cada release: confirmar que os gates de produção continuam ativos nos três repositórios.
- Trimestral: revisar esta política e as permissões de quem aprova deploy.

## Responsabilidades

| Papel | Responsabilidade |
|---|---|
| Mantenedor | Aprovar deploys, rotacionar segredos e revisar esta política |
| Dono do backend | Revisar migrations e regras de agenda |
| Dono do frontend | Validar o fluxo de agendamento antes do deploy |
| Dono do mobile | Testar o APK de release antes da publicação |
