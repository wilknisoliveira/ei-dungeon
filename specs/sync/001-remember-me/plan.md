# Manter-me conectado

**ID** `001-remember-me` · **Data** 2026-12-06 · **Status** Planejado

## Resumo

O login terá a opção **Manter-me conectado neste navegador**, desmarcada por padrão. Nos dois modos, o app renova a sessão automaticamente enquanto ela for válida. A opção marcada permite retomá-la depois de fechar e reabrir o navegador. O token de acesso fica na memória do Angular, e o token de renovação fica em um cookie `HttpOnly`. Ao abrir uma página protegida, o app tenta restaurar a sessão antes de pedir login.

## O que muda

| Área | Mudança | Impacto |
|---|---|---|
| Login | Uma opção para senha e Google | O usuário escolhe se a sessão pode durar entre reaberturas. |
| Navegação | Restauração ao recarregar ou abrir outra aba | Guild Mail funciona em outra aba. As rotas internas reutilizam o token válido. |
| API | Cookie de renovação e revogação ao sair | Uma sessão expirada ou revogada exige novo login. |

## Escopo

| Incluído | Fora do escopo |
|---|---|
| Persistência por navegador, renovação, revogação e migração do armazenamento atual | Preenchimento de credenciais, sessão sem prazo e autenticação das rotas protegidas por cookie |

## Etapas

| Etapa | Trabalho | Arquivos principais | Depende de |
|---|---|---|---|
| API | Emitir, renovar e revogar a sessão | `AuthController.cs`, `GoogleAuthController.cs`, `ApplicationSessionService.cs` | — |
| Angular | Conectar formulário, rotas e chamadas à API | `auth.component.*`, `auth.service.ts`, `auth.guard.ts`, `auth-interceptor.ts`, `play.service.ts` | Contrato da API |
| Validação | Cobrir os dois modos, expiração, abas e saída | Testes do Angular e da API | API e Angular |

## Riscos e premissas

| Item | Decisão |
|---|---|
| Prazo persistente | Usar 30 dias como limite total inicial e manter os 7 dias atuais sem renovação. |
| Sessões atuais | Prever um novo login na migração das sessões salvas no navegador. |
| Restauração de janelas | Alguns navegadores restauram cookies de sessão ao reabrir. O modo desmarcado segue o ciclo de vida do cookie de sessão do navegador. |

## Como validar

Rodar `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release` e, em `web/`, `npm test -- --watch=false --browsers=ChromeHeadless`. Verificar os dois modos com senha e Google, F5, Guild Mail em outra aba, reabertura e saída.

Os detalhes para `/aipartner-execute` estão em [especificação](agent-artifacts/spec.md) e [tarefas](agent-artifacts/tasks.md).

## Histórico

| Data | Mudança |
|---|---|
| 2026-12-06 | Plano inicial |
