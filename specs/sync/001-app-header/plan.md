# Barra superior da Home e de Configurações

**ID** `001-app-header` · **Criado em** 2026-12-03 · **Status** Planejado

## Resumo

Padronizar a altura, os recuos e o alinhamento dos controles na Home e em Configurações. Mover **Configurações** para o conteúdo e mostrar **Conta** ou **Segurança** como subtítulo da seção aberta. Manter a gaveta e colocar a seta de retorno antes do botão de menu. A seta abre a lista de campanhas, inclusive no mobile.

## O que muda

| Área | Mudança | Impacto |
|---|---|---|
| Barra superior | Compartilhar regras de espaçamento e alinhamento | Controles ocupam posições consistentes nas duas telas |
| Configurações | Mostrar título e subtítulo no conteúdo | O título completo cabe no mobile e a seção fica identificada com a gaveta fechada |
| Retorno | Seta leva para a Home com a lista aberta | A pessoa pode escolher uma campanha em qualquer tamanho de tela |

## Escopo

| Incluído | Fora do escopo |
|---|---|
| Home, Configurações, navegação de retorno e traduções da interface afetada | Abas no lugar da gaveta, outros cabeçalhos e mudanças nos formulários ou na API |

## Etapas

| Fase | Trabalho | Arquivos | Depende de |
|---|---|---|---|
| 1 | Mover títulos e implementar o retorno | Componentes Home e Configurações | — |
| 2 | Aplicar o layout compartilhado | SCSS das duas páginas e estilos compartilhados | — |
| 3 | Conferir traduções e fluxos | Catálogos, testes e documentação web | Fases 1 e 2 |

## Riscos e premissas

| Tipo | Item |
|---|---|
| Premissa | A lista abre automaticamente nesse retorno. A entrada normal na Home mantém o comportamento atual. |
| Risco | No mobile, o estado inicial da gaveta pode fechar a lista antes que ela apareça. O teste deve cobrir o retorno abaixo de 768 px. |

## Como validar

Em `web/`, executar `npx tsc --project tsconfig.app.json --noEmit`, `npm test -- --watch=false --browsers=ChromeHeadless` e `npm run build` com `SITE_URL` e `API_URL` configurados. Conferir alinhamento, foco, textos ampliados e títulos completos em português, inglês e espanhol nos dois temas. Alternar a seção pela gaveta e verificar o retorno à lista no mobile e no desktop.

## Detalhes para execução

[Especificação](agent-artifacts/spec.md) · [Tarefas](agent-artifacts/tasks.md)

## Histórico

| Data | Alteração |
|---|---|
| 2026-12-03 | Plano inicial |
| 2026-12-04 | Especificação promovida para sync com o histórico de correções. |
