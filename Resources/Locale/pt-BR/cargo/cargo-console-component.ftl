## UI
cargo-console-menu-title = Console de solicitação de carga
cargo-console-menu-account-name-label = Nome da conta:{" "}
cargo-console-menu-account-name-none-text = Nada
cargo-console-menu-shuttle-name-label = Nome da shuttle:{" "}
cargo-console-menu-shuttle-name-none-text = Nada
cargo-console-menu-points-label = Spesos:{" "}
cargo-console-menu-points-amount = ${$amount}
cargo-console-menu-shuttle-status-label = Status da Shuttle:{" "}
cargo-console-menu-shuttle-status-away-text = Ausente
cargo-console-menu-order-capacity-label = Capacidade do pedido:{" "}
cargo-console-menu-call-shuttle-button = Ativar telepad
cargo-console-menu-permissions-button = Permissões
cargo-console-menu-categories-label = Categorias:{" "}
cargo-console-menu-search-bar-placeholder = Pesquisar
cargo-console-menu-requests-label = Solicitações
cargo-console-menu-orders-label = Pedidos
cargo-console-menu-order-reason-description = Motivo: {$reason}
cargo-console-menu-populate-categories-all-text = Todo
cargo-console-menu-populate-orders-cargo-order-row-product-name-text = {$productName} (x{$orderAmount}) por {$orderRequester}
cargo-console-menu-cargo-order-row-approve-button = Aprovar
cargo-console-menu-cargo-order-row-cancel-button = Cancelar

# Orders
cargo-console-order-not-allowed = Acesso não permitido
cargo-console-station-not-found = Nenhuma estação disponível
cargo-console-invalid-product = ID do produto inválido
cargo-console-too-many = Muitos pedidos aprovados
cargo-console-snip-snip = Pedido reduzido à capacidade
cargo-console-insufficient-funds = Fundos insuficientes (require {$cost})
cargo-console-unfulfilled = Não há espaço para cumprir o pedido
cargo-console-trade-station = Enviado para {$destination}
cargo-console-unlock-approved-order-broadcast = [bold]{$productName} x{$orderAmount}[/bold], que custa [bold]{$cost}[/bold], foi aprovado por [bold]{$approver}[/bold]

cargo-console-paper-print-name = Pedido #{$orderNumber}
cargo-console-paper-print-text =
    Pedido #{$orderNumber}
    Item: {$itemName}
    Quantidade: {$orderQuantity}
    Pedido por: {$requester}
    Motivo: {$reason}
    Aprovado por: {$approver}

# Cargo shuttle console
cargo-shuttle-console-menu-title = Console da shuttle de carga
cargo-shuttle-console-station-unknown = Desconhecido
cargo-shuttle-console-shuttle-not-found = Não encontrado
cargo-shuttle-console-organics = Formas de vida orgânicas detectadas na shuttle
cargo-no-shuttle = Nenhuma shuttle encontrada!

cargo-notification = {$amount} de {$order} foi comprada por {$person} por um preço de {$price}

cargo-console-menu-flavor-left = Peça ainda mais caixas de pizza que o normal!
cargo-console-menu-flavor-right = v2.1
cargo-console-menu-account-name-format = [bold][color={$color}]{$name}[/color][/bold] [font="Monospace"]\[{$code}\][/font]
cargo-console-menu-order-row-title = {$productName} (x{$orderAmount} por {$orderPrice}$)
cargo-console-menu-order-row-product-description = Motivo: {$orderReason}
cargo-console-menu-order-row-button-approve = Aprovar
cargo-console-menu-order-row-button-cancel = Cancelar
cargo-console-menu-order-row-alerts-reason-absent = O motivo não foi informado
cargo-console-menu-order-row-alerts-requester-unknown = Desconhecido
cargo-console-menu-tab-title-orders = Pedidos
cargo-console-menu-tab-title-funds = Transferências
cargo-console-menu-account-action-transfer-limit = Limite de transferência:
cargo-console-menu-account-action-transfer-limit-amount = ${$amount}
cargo-console-menu-account-action-transfer-limit-unlimited-notifier = [color=gold](Ilimitado)[/color]
cargo-console-menu-account-action-select = [bold]Ação da conta:[/bold]
cargo-console-menu-account-action-amount = [bold]Valor:[/bold] $
cargo-console-menu-account-action-button = Transferir
cargo-console-menu-toggle-account-lock-button = Alternar limite de transferência
cargo-console-menu-account-action-option-withdraw = Sacar dinheiro
cargo-console-menu-account-action-option-transfer = Transferir fundos para {$code}
cargo-console-fund-withdraw-broadcast = [bold]{$name} sacou {$amount} spesos de {$name1} \[{$code1}\]
cargo-console-fund-transfer-broadcast = [bold]{$name} transferiu {$amount} spesos de {$name1} \[{$code1}\] para {$name2} \[{$code2}\][/bold]
cargo-console-fund-transfer-user-unknown = Desconhecido
cargo-console-cooldown-count = Não é possível pedir mais de um {$product} por vez.
cargo-console-cooldown-active = Não é possível fazer pedidos de {$product} pelos próximos {$timeCount} {$timeUnits}.
cargo-console-paper-reason-default = Nenhum
cargo-console-paper-approver-default = Próprio
cargo-funding-alloc-console-menu-title = Console de alocação de fundos
cargo-funding-alloc-console-label-account = [bold]Conta[/bold]
cargo-funding-alloc-console-label-code = [bold] Código [/bold]
cargo-funding-alloc-console-label-balance = [bold] Saldo [/bold]
cargo-funding-alloc-console-label-cut = [bold] Divisão da receita (%) [/bold]
cargo-funding-alloc-console-label-primary-cut = Parte da Logística nos fundos de fontes que não são cofres (%):
cargo-funding-alloc-console-label-lockbox-cut = Parte da Logística nos fundos das vendas de cofres (%):
cargo-funding-alloc-console-label-help-non-adjustible = A Logística recebe {$percent}% dos lucros das vendas que não são de cofres. O restante é dividido conforme abaixo:
cargo-funding-alloc-console-label-help-adjustible = Os fundos restantes de fontes que não são cofres são distribuídos conforme abaixo:
cargo-funding-alloc-console-button-save = Salvar alterações
cargo-funding-alloc-console-label-save-fail = [bold]Divisões de receita inválidas![/bold] [color=red]({$pos ->
    [1] +
    *[-1] -
}{$val}%)[/color]
cargo-acquisition-slip-body = [head=3]Detalhes do bem[/head]
    {"[bold]Produto:[/bold]"} {$product}
    {"[bold]Descrição:[/bold]"} {$description}
    {"[bold]Custo unitário:[/bold"}] ${$unit}
    {"[bold]Quantidade:[/bold]"} {$amount}
    {"[bold]Custo:[/bold]"} ${$cost}

    {"[head=3]Detalhes da compra[/head]"}
    {"[bold]Solicitante:[/bold]"} {$orderer}
    {"[bold]Motivo:[/bold]"} {$reason}
