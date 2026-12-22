# Assinatura Premium e Sparks

**002-premium-sparks · Criado em 19/12/2026 · Regras de lançamento definidas em 20/12/2026**

## Resumo

O EI Dungeon terá um único plano pago no lançamento. O Premium custará **R$ 39,90 por mês no Brasil** e **US$ 7,99 por mês nos demais países**. Em todos os países, a assinatura garante **750 Sparks mensais**, válidos por um mês sem acúmulo, e prioridade na fila de recargas gratuitas de 24 horas.

Antes do clique em **Assinar Premium**, o EI Dungeon exibe o preço conforme o país do IP. O backend consulta a API IPinfo Lite, mantém o resultado temporariamente em cache e usa dólar se o país for desconhecido ou a consulta falhar. O Checkout hospedado pela Stripe recebe o mesmo preço da oferta. As renovações mantêm a moeda contratada.

Em caso de déficit, suspendemos novas concessões gratuitas para todos, inclusive assinantes. A franquia paga continua disponível. Quando a cobertura volta, a restrição do Premium é removida automaticamente, respeitando as regras próprias do Free.

## Jornada de compra e gerenciamento

**Prioridade mobile-first.** Projetar primeiro para celular todas as telas, inclusive administração, diálogos e estados de erro. Validar a 320 e 390 px de largura, depois em tablet e desktop. Registrar capturas de tela e conferir toque, teclado virtual, legibilidade e acesso às ações. Usar inglês em identificadores, comentários e rotas, mantendo os prefixos de idioma e as traduções do jogador.

O visitante pode conhecer o plano pela página inicial ou por um link direto. No jogo, o painel de Sparks, o saldo esgotado, a lista de espera e as configurações permitem assinar diretamente. As duas apresentações usam a mesma oferta regional.

| Etapa | Proposta para a tela | Próxima ação |
|---|---|---|
| 1. Página inicial | Manter **Solicitar Sparks grátis** como ação principal. Mostrar após os recursos do jogo o benefício do Premium, um único preço mensal conforme a região e as condições de renovação e cancelamento. | **Ver o plano Premium** abre `/premium` no idioma atual. |
| 2. `/premium` | “750 Sparks por mês para continuar sua aventura”. Mostrar preço, cobrança imediata, renovação e cancelamento. Abaixo, comparar Free e Premium e responder às dúvidas de uso e reembolso. | **Assinar Premium** ou **Jogar grátis**. |
| 3. Oferta no jogo | Usar um bloco compacto com preço e benefícios no painel aberto. | **Assinar Premium** abre o Checkout para quem já entrou. **Ver todos os benefícios** abre a página pública. |
| 4. Painel de Sparks | Dar destaque ao saldo e à validade. Ao esgotar, oferecer a compra junto da recarga ou da fila. Preservar a ação digitada e a ficha em criação. | O jogador escolhe como continuar. Consultar a oferta não altera sua posição na fila. |
| 5. Identificação | Manter intenção, preço e origem ao entrar com Google ou e-mail, criar conta e verificar o e-mail. | Seguir ao Checkout após o login. Se o preço mudar, pedir nova confirmação. |
| 6. Retorno da Stripe | Uma tela em `/premium/return` mostra processamento, ativação, desistência ou falha conforme o estado confirmado pelo servidor. | Retomar a aventura ou criação sem enviar o rascunho. Em caso de falha confirmada, permitir nova tentativa. |
| 7. Minha assinatura | Em Configurações, exibir estado, preço contratado, saldo e data de renovação ou término. | Gerenciar no portal, desfazer cancelamento, regularizar, assinar novamente ou pedir reembolso pelo Guild Mail. |
| 8. Cobrança pendente | Aviso discreto na Home e detalhes nas configurações enquanto o jogador usa o Free. | **Regularizar pagamento** abre o portal. O aviso sai após recuperação ou encerramento. |
| 9. Administração | Separar Free Sparks, Premium Sparks e análise de chamados financeiros no menu atual. | Controlar distribuição e cobertura, consultar a cobrança relevante e executar ações financeiras na Stripe. |

### Bloco Premium na página inicial

> **Continue sua aventura com 750 Sparks por mês**\
> Receba 750 Sparks garantidos todo mês e tenha prioridade na fila de recargas gratuitas quando disponíveis.\
> **R$ 39,90 por mês**\
> Renovação mensal automática. Cancele quando quiser.\
> **Ver o plano Premium**

A landing consulta a mesma oferta de `/premium` depois que a página abre no navegador. Ela mostra **R$ 39,90** no Brasil e **US$ 7,99** nos demais países ou quando o backend não consegue identificar o país pelo IPinfo Lite. Se a consulta à própria oferta falhar, o link para o plano continua disponível e o bloco fica sem preço.

## O que muda

| Área | Mudança | Impacto |
|---|---|---|
| Jogador | Franquia por período individual, sem acúmulo | Mesmo consumo por ação nos dois perfis |
| Contratação | Login antes do Checkout, cartão de crédito, cobrança imediata e renovação automática sem avaliação gratuita | Identificação na fatura escolhida para validação na Stripe: `WILDFORGES EI DUNGEON` |
| Configurações | Acesso ao Stripe Customer Portal com o login do jogo | Cancelamento reversível até o fim do período pago, com benefícios até essa data |
| Reembolsos | Em até 7 dias corridos, devolução integral na primeira contratação sem justificativa, qualquer que seja o consumo. Na renovação automática, a nova franquia precisa estar intacta. | A administração analisa o chamado no Guild Mail e executa a devolução no painel da Stripe. |
| Devolução confirmada | O reembolso integral da mensalidade vigente encerra a assinatura, a prioridade e as cobranças futuras. Revoga o saldo daquela franquia e atualiza a capacidade. | Preserva o jogo e os Sparks gratuitos válidos, sem gerar dívida. Devolver uma cobrança duplicada preserva a assinatura legítima. |
| Contestação bancária | Suspender os benefícios e Sparks da cobrança contestada, interromper renovações e avisar a administração por e-mail. Preservar a conta Free. | A administração decide no painel da Stripe. Vitória restitui os benefícios devidos. Aceite ou derrota encerra a assinatura afetada. |
| E-mails | A Stripe envia comprovantes de pagamento, renovação e reembolso. O jogo comunica alterações da assinatura e responde pelo Guild Mail. | Na falha, avisar imediatamente e nos dias 7 e 12 se ainda pendente. Sem lembretes de renovação ou vencimento do cartão. |
| Renovação recusada | Smart Retries com até 8 novas tentativas em 14 dias | Condições do Free até recuperar. Pagamento recuperado inicia um mês completo com 750 Sparks e nova data de renovação. Esgotadas as tentativas, a assinatura é cancelada. |
| Administração | Tela Free para distribuição gratuita e nova tela Premium | Capacidade contratada = assinaturas com benefícios vigentes × 750 |
| Cobertura | Projeção mensal = capacidade contratada × fator de demanda | Avisos preventivos e de déficit pelos e-mails administrativos existentes |

## Regras de lançamento definidas por delegação

| Tema | Decisão |
|---|---|
| Saldos | Somar os lotes válidos e mostrar origem, saldo e validade de cada um. Consumir o que vence primeiro. Em empate, usar o gratuito. Pedir recarga só ao esgotar todos os lotes e concluir ações em andamento. |
| Fila | Prioridade estrita entre pedidos elegíveis. Primeiro Premium, depois primeira concessão de Sparks e por último recargas Free. Em cada grupo, atender por ordem de entrada. O tempo de espera não muda o grupo. |
| Compra na fila | A concessão paga encerra o pedido pendente. Desistência ou falha preserva a posição. Recargas já entregues mantêm a validade. A fila aceita inscrições durante a suspensão. |
| Cobertura | Demanda inicial de 75% e margem preventiva de 20%, ambas ajustáveis. A previsão mensal usa o volume contratado. Para o saldo a cobrir, aplicar o fator ao saldo de cada lote pago, protegendo integralmente as reservas em andamento. |
| Monitoramento | Consultar o OpenRouter no mesmo intervalo da fila Free (60 minutos), antes da distribuição. Em Premium Sparks, a administração pode usar **Check coverage now** a qualquer momento. |
| Alertas | Abaixo da previsão, suspender novas concessões gratuitas. Entre a previsão e a meta preventiva, alertar. Com obrigações pagas, bloquear novas concessões gratuitas após dois intervalos sem leitura válida (120 minutos) ou se ainda não houver leitura inicial. Avisar nas mudanças de estado e diariamente durante bloqueios. |
| Exceções | Recontratação segue a regra de renovação. Analisar cobranças indevidas, falhas do serviço e direitos aplicáveis pelo Guild Mail. Em disputa vencida, devolver o saldo e o tempo que restavam na suspensão, sem reiniciar a cobrança automaticamente. |
| Datas | Usar o período confirmado pela Stripe. Em meses curtos, usar o último dia disponível e voltar ao dia original no mês seguinte. |

**Exemplo de cobertura.** Com 100 assinaturas, há 75.000 Sparks contratados e previsão mensal de 56.250. Após o consumo de 20.000 Sparks pagos, sem reservas, a previsão restante é 41.250 e a meta com margem é 49.500. Comparar com os créditos disponíveis após descontar compromissos gratuitos e consumo ainda não refletido no saldo do provedor.

## Custos da Stripe

Estimativas pelas tarifas públicas brasileiras em 19/12/2026, antes de impostos e custos do jogo. O Checkout está incluído no Payments. Portal e Smart Retries estão incluídos no Billing.

| Cartão | Payments + Billing | Tarifas estimadas | Após tarifas |
|---|---|---|---|
| Nacional, R$ 39,90 | 3,99% + R$ 0,39 + 0,7% | R$ 2,26 | R$ 37,64 |
| Internacional elegível, US$ 7,99 a R$ 5,50 por dólar | 3,99% + 2% + R$ 0,39 + 0,7% | R$ 3,33 | R$ 40,62 |

Reembolsar no cartão não gera tarifa nova. A Stripe retém os custos originais de processamento e câmbio. Uma contestação formal pelo banco custa R$ 55 à WildForges, além do débito do valor contestado. A defesa manual custa mais R$ 55, devolvidos em caso de vitória. A primeira tarifa geralmente permanece. [Payments](https://stripe.com/br/payments/pricing) · [Billing](https://stripe.com/br/billing/pricing) · [Reembolsos](https://stripe.com/br/pricing) · [Contestações](https://docs.stripe.com/disputes/how-disputes-work)

## Escopo

| Incluído | Fora do escopo |
|---|---|
| Monitoramento contínuo, margem e fator ajustáveis | Ciclo administrativo Premium, reset manual e teto fixo de assinantes |

## Visão do trabalho

| Fase | Entrega | Arquivos principais | Depende de |
|---|---|---|---|
| Contratação | Oferta regional e Checkout hospedado | PremiumOfferService.cs, StripeCheckoutService.cs (propostos) | Preço e elegibilidade |
| Jornada | Página pública, oferta compartilhada, login, retorno e gestão | routing.modules.ts, home.component.ts, settings.component.ts | Oferta e estado da assinatura |
| Franquia | Concessão, consumo e fila | SparkGrant.cs, SparkAllocationService.cs | Regras da assinatura |
| Cobertura | Previsão, alertas e suspensão | SparkOperationalPolicy.cs, SparkNotifications.cs | Critérios de cobertura |
| Administração | Gestão separada | AdminSparksController.cs, admin.component.ts | Dados das duas etapas |

## Riscos e premissas

| Ponto | Impacto |
|---|---|
| Consumo acima da previsão | A continuidade depende de repor créditos a tempo. Alertas por si só não garantem saldo. |
| Localização | VPN e viagens podem alterar o país estimado na primeira oferta. A credencial fica no backend e o projeto deve atribuir a fonte ao IPinfo. |
| Antes do lançamento comercial | WildForges opera com CPF no Brasil. Usar o Free Threshold Monitoring e validar as obrigações tributárias brasileiras e internacionais. Confirmar elegibilidade para cobranças recorrentes em USD e testar a retomada sem cobrança duplicada. |
| Base de produção | Não há usuários Premium preexistentes. Preservar saldos, histórico e fila Free. Dispensar a migração de assinaturas antigas. |

## Como validar após a implementação

Na raiz, executar `dotnet test api/ei-back.Tests/ei-back.Tests.csproj -c Release`. Em `web/`, executar `npm test -- --watch=false --browsers=ChromeHeadless`. Percorrer as seis entradas em celular e desktop, nos três idiomas e dois temas. Conferir preço, ações gratuitas, retorno com rascunho, renovação, espera, alerta, déficit e recuperação.

## Detalhes para agentes

[Especificação](agent-artifacts/spec.md) e [tarefas preliminares](agent-artifacts/tasks.md).

[Checklist de produção](production-checklist.md)

## Histórico de alterações

| Data | Alteração |
|---|---|
| 19/12/2026 | Registro inicial das decisões. Escopo em discussão. |
| 19/12/2026 | Incluída a tarefa T014 para referenciar a skill pricing no AGENTS.md. Quantidade de planos em discussão. |
| 19/12/2026 | Definido um único plano pago no lançamento, com 750 Sparks mensais por R$ 39,90 no Brasil ou US$ 7,99 nos demais países. |
| 19/12/2026 | Aprovados Checkout hospedado pela Stripe e IPinfo Lite via API, com preço antes do clique, dólar em caso de falha e moeda preservada nas renovações. |
| 19/12/2026 | Registrados login, cobrança, portal, cancelamento, recuperação, monitoramento fiscal e tarifas da Stripe, incluindo reembolsos e contestações. |
| 19/12/2026 | Centralizadas as solicitações de reembolso no Guild Mail, com análise individual pela administração. |
| 19/12/2026 | Aprovado reembolso integral na primeira contratação para pedidos em até 7 dias corridos, independentemente do consumo de Sparks. |
| 20/12/2026 | Registrados reembolsos de renovações, execução e efeitos das devoluções, cartão de crédito, comunicações, contestações e identificação na fatura. |
| 20/12/2026 | Incluída a tarefa T028 para referenciar a skill cro nos guias da raiz e da web e no perfil do subagente frontend. |
| 20/12/2026 | Registradas a página pública e as ofertas no jogo. Detalhadas as nove etapas, seis entradas, mensagens, estados alternativos e validações nas tarefas T029 a T037. |
| 22/12/2026 | Atualizado o bloco Premium da página inicial com a mensagem aprovada, o preço regional mensal e o link para ver o plano. |
| 20/12/2026 | Definidas regras de saldos, fila, projeção e alertas, exceções de reembolso, disputas e datas. Excluída a migração de contas Premium preexistentes. |
| 20/12/2026 | Substituídas a proporção de recargas e a promoção por tempo de espera pela prioridade estrita definida para a fila. |
| 20/12/2026 | Monitoramento alinhado à fila Free (60 minutos), com consulta manual pela administração e tolerância de dois intervalos sem leitura válida. |
| 20/12/2026 | Definidos inglês para código, comentários e rotas, retorno em `/premium/return` e validação mobile-first obrigatória na T045. |
| 22/12/2026 | Registrada a sequência de ativação em produção e movida a especificação para sync. |
