# Termos de Uso e Política de Privacidade no cadastro

**ID** `001-registration-terms-and-privacy` · **Data** 2026-12-05 · **Status** Planejado

## Resumo

O EI Dungeon terá Termos de Uso e Política de Privacidade em páginas públicas do front, com links no cadastro, no rodapé da página inicial e em Configurações. Toda conta nova do beta, por e-mail ou Google, exige um único aceite dos Termos. O back valida a versão exibida e salva a versão e a data na própria entidade `User` ao criar a conta.

## O que muda

| Área | Mudança | Impacto |
|---|---|---|
| Front | Páginas `/terms` e `/privacy` em português, inglês e espanhol | Abertura direta e consulta antes e depois do cadastro |
| Cadastro | Caixa de aceite abaixo de Confirmar senha, acima dos botões | A Política pode ser consultada sem uma segunda caixa |
| Google | Login encaminha novos cadastros para `/signup` | Contas vinculadas entram pelo fluxo atual |
| API | Exige a versão vigente ao criar a conta e grava o aceite no usuário | A regra também vale para chamadas diretas à API |

## Escopo

| Incluído | Fora do escopo |
|---|---|
| Cadastro por e-mail e Google, documentos públicos e revisão da mensagem de exclusão | Aceite retroativo, histórico de aceites, reaceite e verificação de idade |

## Visão do trabalho

| Fase | Entrega | Arquivos principais | Dependência |
|---|---|---|---|
| 1 | Documentos e links públicos | `web/src/app/pages/`, `web/src/i18n/` | Texto provisório para testar. Texto aprovado para publicar. |
| 2 | Aceite no cadastro e persistência | Cadastro, serviços de autenticação e `User.cs` | Versão inicial acordada para front e API |
| 3 | Conferência de publicação | Guias do front, API e Google | Jornadas validadas |

## Riscos e premissas

| Item | Impacto |
|---|---|
| Retenção, treinamento e região dos provedores de IA e prazo dos backups ainda precisam ser confirmados | A Política deve refletir as práticas verificadas antes de ser publicada |
| Front e API compartilham a mesma versão dos Termos por convenção de release | Divergências devem impedir o cadastro com versão desatualizada |

## Como validar

Rode `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release` e as verificações de testes, build e SEO do `web/`. Confira as URLs públicas, os dois cadastros sem e com aceite, a gravação em `User` e o login de uma conta existente.

Os detalhes para `/aipartner-execute` estão em `agent-artifacts/`.

## Histórico

| Data | Mudança |
|---|---|
| 2026-12-05 | Plano inicial |
| 2026-12-06 | Implementação e testes com texto provisório. Conferências do OpenRouter e dos backups pendentes para publicação. |
