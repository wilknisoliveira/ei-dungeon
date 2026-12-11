# Correções da barra superior da Home e de Configurações

**ID** `001-app-header`

## 2026-12-11 — Administration segue o padrão de Settings

**Relato.** O retorno e o título ainda apareciam na barra de Administration. O usuário aprovou aplicar o padrão de Settings à área administrativa.

**Causa.** Administration usava um layout próprio de barra e cabeçalho de conteúdo.

| Arquivo | Alteração |
|---|---|
| `web/src/app/pages/admin/admin.component.html` e `web/src/app/pages/admin/admin.component.scss` | Barra compartilhada com a gaveta à esquerda e tema à direita. Link Campanhas em inglês, acima de Administration, com retorno à lista aberta. A seção ativa aparece como subtítulo. |
| `web/src/app/pages/admin/admin.component.spec.ts` | Cobertura da posição da gaveta, dos rótulos e da navegação. |
| `web/src/app/styles/_app-header.scss` e `web/src/app/pages/settings/settings.component.scss` | Reuso dos estilos do título, subtítulo e retorno entre Settings e Administration. |
| `web/src/app/shared/theme-toggle/theme-toggle.component.html`, `web/src/app/shared/theme-toggle/theme-toggle.component.ts` e `web/src/i18n/messages.xlf` | Rótulo de tema em inglês na área administrativa e localizado no restante da aplicação. |
| `web/README.md` | Documenta o padrão compartilhado. |

**Tipo.** Mudança de decisão. A exclusão de outros cabeçalhos da seção Out of scope foi ampliada para incluir Administration. Os títulos, descrições e rótulos administrativos seguem em inglês.

**Verificação.** TypeScript, 324 testes, build localizado e SEO passaram. Chromium verificou o fluxo de Administration para a lista de campanhas na rota pt-BR a 320 e 1280 px. A auditoria encontrou 3 ocorrências de alta severidade e 7 de severidade moderada nas dependências existentes.

## 2026-12-04 — Retorno para Campanhas acima do título

**Relato.** “O problema eh que o botão da gaveta fica distante de onde a gaveta estaria ‘escondida’.” O usuário escolheu colocar o retorno no conteúdo acima do título, com o nome do destino.

**Causa.** A primeira posição da barra estava reservada para o retorno, deslocando o botão da gaveta da borda de abertura.

| Arquivo | Alteração |
|---|---|
| `web/src/app/pages/settings/settings.component.html` | Primeiro controle da barra passa a ser o da gaveta. Link com seta e o rótulo Campanhas fica acima do título e mantém o retorno à lista aberta. |
| `web/src/app/pages/settings/settings.component.scss` | Alvo de toque e foco visível no link. |
| `web/src/app/pages/settings/settings.component.spec.ts` | Cobertura da nova ordem, do rótulo e do destino. |
| `web/src/i18n/messages.xlf`, `web/src/i18n/messages.pt-BR.xlf`, `web/src/i18n/messages.es.xlf` | Reuso de Campaigns, Campanhas e Campañas. Remoção do rótulo anterior. |
| `web/README.md` | Documenta o retorno acima do título. |

**Tipo.** Mudança de decisão. O requisito FR-003 e a posição citada no primeiro cenário da US2 foram substituídos pelo novo desenho. O destino definido no FR-004 continua válido.

**Verificação.** TypeScript, 323 testes, build localizado e SEO passaram. Chromium confirmou o fluxo da prévia a 320 e 1280 px. A auditoria ainda aponta as três ocorrências de alta severidade nas dependências existentes.
