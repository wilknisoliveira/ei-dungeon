# Alterações após a implementação — Geração automática de personagem

**ID** `001-geracao-automatica-personagem`

## 2026-12-08 — Rótulos da coluna Type

**Relato** Após o ajuste de **Select** e **Source**, a coluna **Type** passou a quebrar linha.

**Tipo** Defeito visual no acervo administrativo (US2).

**Alteração** O template e o SCSS de `web/src/app/pages/admin/character-catalog/` preservam os cabeçalhos, tipos, nomes das fontes e ações em uma linha. A coluna de texto e os detalhes de origem podem quebrar linha.

**Verificação** Build de produção e 331 testes ChromeHeadless passaram. No Chromium, verifiquei os cabeçalhos, tipos, nome completo do Skeeto e os controles de edição em 320, 390 e 1280 pixels.

## 2026-12-08 — Largura das colunas Select e Source

**Relato** As colunas de seleção e origem tinham pouco espaço horizontal, e os rótulos ou nomes quebravam a linha.

**Tipo** Defeito visual no acervo administrativo (US2).

**Alteração** O template e o SCSS do acervo dão largura mínima para as duas colunas. O cabeçalho **Select** e os nomes das fontes aparecem em uma linha. Os detalhes da fonte podem quebrar linha, e a rolagem permanece na tabela.

**Verificação** Build de produção e 331 testes ChromeHeadless passaram. No Chromium, confirmei os cabeçalhos e o nome completo do Skeeto em uma linha em 320, 390 e 1280 pixels.

## 2026-12-08 — Tabela mobile e espaçamento ao adicionar entrada

**Relato** Na Administração, “os nomes ficam quebrados horizontalmente” no celular. Ao clicar em **Add entry**, o conteúdo abaixo fica sem espaçamento.

**Causa** As colunas podiam encolher até quebrar palavras. O formulário de adição não reservava espaço entre os filtros e a tabela.

**Tipo** Defeito de apresentação na Administração. A seleção e as ações do acervo mantêm os critérios da US2.

| Arquivo | Alteração |
|---|---|
| `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.html` | Identifica o editor, a coluna de texto e a região de rolagem acessível pelo teclado. |
| `web/src/app/pages/admin/character-catalog/admin-character-catalog.component.scss` | Define larguras mínimas para a tabela e a coluna de texto e adiciona espaço acima e abaixo do editor. |

**Verificação** O build de produção e os 331 testes ChromeHeadless passaram. No Chromium, confirmei a legibilidade dos nomes e o espaçamento em 320, 390 e 1280 pixels. Em telas estreitas, a tabela rolou com o teclado sem ampliar a página.

## 2026-12-08 — Título da aventura e ação no topo do formulário

**Pedido** O usuário propôs incluir “o nome do jogo tbm na geração randomica” e reposicionar o botão para deixar claro quais campos ele preenche. Confirmou que o idioma escolhido orienta a geração e autorizou a implementação.

**Contexto** A primeira entrega limitava o preenchimento automático aos campos do personagem. A nova ação preenche também o título da aventura no idioma selecionado, com o mesmo custo por geração.

| Arquivo | Alteração |
|---|---|
| `api/ei-back/Core/Application/UseCase/Game/GenerateCharacterUseCase.cs` e `api/ei-back/Core/Application/UseCase/Game/Dtos/GeneratedCharacterDto.cs` | A mesma chamada à LLM gera título e descrição. O título respeita o limite de 2 a 20 caracteres. |
| `api/ei-back/Core/Domain/Entity/CharacterSuggestion.cs` e `api/ei-back/Infrastructure/Migrations/20261208123038_AddGameNameToCharacterSuggestions.cs` | A sugestão paga guarda o título para recuperar o resultado sem novo débito. Sugestões antigas podem ser recuperadas sem título. |
| `web/src/app/pages/home/components/first-steps/first-steps.component.html` e `web/src/app/pages/home/components/first-steps/first-steps.component.ts` | A ação **Preencher aleatoriamente** fica acima dos campos. Um resultado novo substitui o título e os dados do personagem. O idioma escolhido orienta a geração. |
| `api/ARCHITECTURE.md`, `api/README.md` e `web/README.md` | Documentação do preenchimento, da cobrança e da recuperação de sugestões. |

**Tipo** Mudança de decisão. FR-003 e SC-001 da especificação original tratam o nome da aventura como entrada exclusivamente manual. O preenchimento agora inclui uma sugestão de título, e a aventura é criada quando o jogador envia o formulário.

**Verificação** Em uma aventura com título e raça preenchidos, acione **Preencher aleatoriamente**, confira o título, a ficha e o idioma selecionado, edite qualquer campo e envie o formulário. A validação automatizada cobre o limite do título, a posição do botão e a recuperação de sugestões novas e antigas.

Passaram 241 testes da API e 331 testes em ChromeHeadless. A migração foi aplicada em PostgreSQL isolado com um registro anterior sem título. O build localizado, a verificação de SEO e o fluxo no Chromium com API simulada passaram em inglês, português e espanhol.
