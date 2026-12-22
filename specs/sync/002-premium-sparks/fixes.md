# Correções da assinatura Premium e Sparks

**ID** `002-premium-sparks`

## 22/12/2026 — Cadastro como entrada da assinatura Premium

**Relato**

Quem clica em Assinar Premium sem sessão deve abrir o cadastro, com um caminho para quem já tem conta. A oferta deve continuar disponível após a autenticação.

**Causa**

O clique de assinatura encaminhava visitantes para o login, conforme a jornada original.

**Alterações**

| Arquivos | Mudança |
|---|---|
| `web/src/app/service/subscription/premium-offer.service.ts` e `web/src/app/pages/premium/premium.component.ts` | O visitante começa em `/signup`. A compra retoma a oferta selecionada e exige nova confirmação se o preço mudar. |
| `web/src/app/pages/signup/`, `web/src/app/pages/auth/`, `web/src/app/pages/email-verification/`, `web/src/app/pages/forgot-password/`, `web/src/app/pages/reset-password/` e `web/src/app/guards/auth.guard.ts` | O cadastro mostra o preço e o link Já tenho conta. A intenção é preservada no cadastro, na verificação, no login e na recuperação de senha. |
| `web/src/i18n/messages*.xlf` e `web/README.md` | Textos em inglês, português e espanhol e documentação do fluxo. |

**Tipo**

Mudança acordada na etapa 5 da jornada de compra e no requisito FR-030. Para visitantes sem sessão, o cadastro substitui o login como primeira tela após escolher assinar. O login continua acessível pelo cadastro.

**Verificação**

Passaram 375 testes Angular. O build nos três idiomas e o SEO passaram. No Chrome, as jornadas de conta nova e existente chegaram uma vez cada ao Checkout simulado com a oferta original. Os cenários foram conferidos a 320 e 390 px, com o botão Google visível. O navegador não efetuou uma cobrança na Stripe.

## 20/12/2026 — Encerramento da cobrança ao excluir a conta

**Relato**

“Ao excluir a conta, cancele a assinatura e invalide qualquer Checkout pendente. Se a Stripe falhar, mantenha a conta e informe o jogador.”

**Causa**

A exclusão da conta removia o usuário sem consultar a Stripe. Uma assinatura podia continuar renovando e um Checkout já aberto podia concluir a compra.

**Alterações**

| Arquivos | Mudança |
|---|---|
| `api/ei-back/Core/Application/UseCase/User/DeleteUserUseCase.cs` e `api/ei-back/UserInterface/Api/UserController.cs` | A exclusão ocorre em uma transação e depende da confirmação do encerramento na Stripe. |
| `api/ei-back/Infrastructure/Services/StripeCheckoutService.cs` e `api/ei-back/Core/Application/Service/Subscription/IBillingProvider.cs` | Expiração das sessões abertas, seguida do cancelamento imediato das assinaturas. Inclui sessões que fecharam durante a solicitação e permite repetir a operação depois de uma falha. |
| `api/ei-back/Core/Application/UseCase/Subscription/SubscriptionUseCases.cs` e `api/ei-back/Core/Application/Service/Subscription/SubscriptionLifecycleService.cs` | Bloqueio de novas compras e de reativação de benefícios após exclusão. |
| `api/ei-back/Core/Domain/DomainExceptions/AccountBillingClosureException.cs` e `api/ei-back/Infrastructure/Exceptions/AppExceptionHandler.cs` | Falha de confirmação retorna HTTP 503 com um código estável. |
| `web/src/app/pages/settings/settings.component.*` e `web/src/i18n/messages*.xlf` | Aviso sobre encerramento e mensagem localizada de falha com a conta mantida. |

**Tipo**

Defeito de integração entre a exclusão de conta e a cobrança Premium. A regra FR-017 continua aplicável ao cancelamento voluntário pelo portal. Excluir a conta encerra a cobrança imediatamente.

**Verificação**

Os testes simulam a Stripe, inclusive uma compra que termina durante a expiração do Checkout. A suíte da API inclui um teste de rollback e nova tentativa no PostgreSQL descartável. A suíte Angular, o build localizado e o SEO passaram. A mensagem de erro foi conferida a 320 px, 390 px e em desktop com dados simulados. A Stripe da sandbox segue pendente de homologação ponta a ponta.


Resultado final. 292 testes da API passaram sem casos ignorados no PostgreSQL descartável. Os 370 testes Angular também passaram.
