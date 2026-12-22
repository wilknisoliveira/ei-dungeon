# Preparação do Premium para produção

Siga a sequência antes de abrir o Checkout para cobranças reais.

1. **Confirmar USD e tributação.** Confirmar com a Stripe a elegibilidade da WildForges para cobrar assinaturas recorrentes em USD. Validar as obrigações tributárias no Brasil e nos mercados atendidos. Configurar o [Free Threshold Monitoring](https://docs.stripe.com/tax/monitoring) conforme a decisão do projeto.
2. **Configurar a Stripe live.** Criar o produto Premium e os preços mensais de R$ 39,90 e US$ 7,99, confirmar cartão e descritor, configurar o Customer Portal e replicar o Smart Retries, a recuperação e os comprovantes aprovados. Criar uma chave restrita live e registrar o webhook HTTPS em `https://api.dungeon.wildforges.com/api/subscription/webhook`. Usar os eventos e a versão documentados no [guia da API](../../../api/README.md#premium-subscriptions).
3. **Preencher os segredos na VPS.** No ambiente de produção, configurar `STRIPE_SECRET_KEY`, `STRIPE_WEBHOOK_SECRET`, `STRIPE_BRL_PRICE_ID`, `STRIPE_USD_PRICE_ID`, `STRIPE_SITE_URL` e `IPINFO_TOKEN`. Usar os IDs da Stripe live e o segredo do webhook de produção. Definir `STRIPE_SITE_URL=https://dungeon.wildforges.com`. Conferir o proxy confiável, a configuração do Google no build e na API e os alertas de cobertura do OpenRouter. Guardar os valores secretos fora do Git.
4. **Publicar.** Integrar a configuração de infraestrutura, publicar as imagens da API e do frontend, fazer o backup do PostgreSQL e executar o deploy com as migrações. Preservar o volume de produção e conferir a saúde da API e do frontend.
5. **Conferir o preço público, a entrega do webhook e a primeira ativação.** Verificar o preço exibido para IP brasileiro e internacional. Confirmar a entrega e aceitação do evento de pagamento no endpoint de produção. Conferir a primeira ativação autorizada e verificar a concessão de uma única franquia de 750 Sparks.

A validação local cobriu uma compra sandbox em USD, o agendamento e a reversão do cancelamento e a seleção de preço pelo IPinfo. Os demais cenários dispensados nesta rodada continuam sem validação ponta a ponta.
