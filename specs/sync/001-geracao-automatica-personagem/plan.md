# Geração automática de personagem

**ID** `001-geracao-automatica-personagem` · **Data** 2026-12-08 · **Status** Planejado

## Resumo

Cada clique em **Gerar personagem** sorteia um nome, uma raça e os seis atributos. A LLM escreve a descrição no idioma da aventura usando os dados sorteados no acervo local. Cada geração bem-sucedida custa **1 Spark**. O jogador pode editar qualquer campo antes de criar a aventura. Na Administração, o acervo terá busca, filtros, edição, exclusão em lote e importação de candidatos do Skeeto, IPIP e D&D SRD oficial.

## O que muda

| Área | Mudança | Impacto |
|---|---|---|
| Criação de jogo | Preencher o personagem com um clique, inclusive trocar a raça já escolhida | A ficha sai com os 30 pontos distribuídos e pode ser editada |
| Sparks | Cobrar a geração como operação própria | Uma nova ficha é uma nova geração. Repetir a requisição da mesma geração recupera o resultado |
| Administração | Gerenciar `GameInfo` e revisar candidatos antes de importar | Atualizar o acervo pelo painel, preservando os idiomas e a origem dos itens importados |

## Escopo

| Incluído | Fora do escopo |
|---|---|
| Sorteio da ficha, descrição localizada e curadoria do acervo | Gerar nome ou idioma da aventura junto com a ficha |
| Skeeto para nomes, IPIP para traços e SRD 5.2.1 para antecedentes | IBGE, Random User e D&D 5e API como fontes de importação |

## Visão do trabalho

| Etapa | Entrega | Áreas | Dependência |
|---|---|---|---|
| 1 | Preparar o acervo local | API e `GameInfo` | Base existente |
| 2 | Gerar a ficha e cobrar Sparks | API e formulário | Acervo local |
| 3 | Gerenciar e importar o acervo | API e Administração | Acervo local |

## Riscos e premissas

| Ponto | Tratamento |
|---|---|
| Cobrança | Aplicar a política atual por perfil. No Free, gerar uma ficha e depois criar a aventura custa 2 Sparks |
| Falha da geração | Preservar o formulário e liberar a reserva do Spark quando falhar sem entregar ficha |
| Conteúdo importado | Revisar antes de gravar. Preservar idioma e acentos, tratar duplicatas e registrar a atribuição do SRD |

## Como validar

Rodar `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release` e, em `web/`, `npm test -- --watch=false --browsers=ChromeHeadless`. Gerar uma ficha com a raça já preenchida, verificar os 30 pontos e o débito único. No painel, importar um lote misto e confirmar a exclusão de cinco itens selecionados.

[Especificação](agent-artifacts/spec.md) · [Tarefas](agent-artifacts/tasks.md)

## Histórico

| Data | Mudança |
|---|---|
| 2026-12-08 | Plano inicial |
