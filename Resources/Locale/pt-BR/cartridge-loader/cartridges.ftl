device-pda-slot-component-slot-name-cartridge = Cartridge

default-program-name = Programa
notekeeper-program-name = Bloco de notas
news-read-program-name = Boletim da estação

crew-manifest-program-name = Manifesto da tripulação
crew-manifest-cartridge-loading = Carregando ...

net-probe-program-name = NetProbe
net-probe-scan = Escaneado {$device}!
net-probe-label-name = Nome
net-probe-label-address = Endereço
net-probe-label-frequency = Frequência
net-probe-label-network = Rede

log-probe-program-name = LogProbe
log-probe-scan = Registros baixados de {$device}!
log-probe-label-time = Hora
log-probe-label-accessor = Acessado por
log-probe-label-number = #

nano-task-program-name = NanoTask
log-probe-print-button = Imprimir registros
log-probe-printout-device = Dispositivo escaneado: {$name}
log-probe-printout-header = Últimos registros:
log-probe-printout-entry = #{$number} / {$time} / {$accessor}
astro-nav-program-name = AstroNav
med-tek-program-name = MedTek
nano-task-ui-heading-high-priority-tasks =
    { $amount ->
        [0] Nenhuma tarefa de prioridade alta
        [one] 1 tarefa de prioridade alta
       *[other] {$amount} tarefas de prioridade alta
    }
nano-task-ui-heading-medium-priority-tasks =
    { $amount ->
        [0] Nenhuma tarefa de prioridade média
        [one] 1 tarefa de prioridade média
       *[other] {$amount} tarefas de prioridade média
    }
nano-task-ui-heading-low-priority-tasks =
    { $amount ->
        [0] Nenhuma tarefa de prioridade baixa
        [one] 1 tarefa de prioridade baixa
       *[other] {$amount} tarefas de prioridade baixa
    }
nano-task-ui-done = Concluir
nano-task-ui-revert-done = Desfazer
nano-task-ui-priority-low = Baixa
nano-task-ui-priority-medium = Média
nano-task-ui-priority-high = Alta
nano-task-ui-cancel = Cancelar
nano-task-ui-print = Imprimir
nano-task-ui-delete = Excluir
nano-task-ui-save = Salvar
nano-task-ui-new-task = Nova tarefa
nano-task-ui-description-label = Descrição:
nano-task-ui-description-placeholder = Pegar algo importante
nano-task-ui-requester-label = Solicitante:
nano-task-ui-requester-placeholder = João Nanotrasen
nano-task-ui-item-title = Editar tarefa
nano-task-printed-description = [bold]Descrição[/bold]: {$description}
nano-task-printed-requester = [bold]Solicitante[/bold]: {$requester}
nano-task-printed-high-priority = [bold]Prioridade[/bold]: [color=red]Alta[/color]
nano-task-printed-medium-priority = [bold]Prioridade[/bold]: Média
nano-task-printed-low-priority = [bold]Prioridade[/bold]: Baixa
wanted-list-program-name = Lista de procurados
wanted-list-label-no-records = Tudo tranquilo, caubói
wanted-list-search-placeholder = Pesquisar por nome e status
wanted-list-age-label = [color=darkgray]Idade:[/color] [color=white]{$age}[/color]
wanted-list-job-label = [color=darkgray]Cargo:[/color] [color=white]{$job}[/color]
wanted-list-species-label = [color=darkgray]Espécie:[/color] [color=white]{$species}[/color]
wanted-list-gender-label = [color=darkgray]Gênero:[/color] [color=white]{$gender}[/color]
wanted-list-reason-label = [color=darkgray]Motivo:[/color] [color=white]{$reason}[/color]
wanted-list-unknown-reason-label = motivo desconhecido
wanted-list-initiator-label = [color=darkgray]Autor:[/color] [color=white]{$initiator}[/color]
wanted-list-unknown-initiator-label = autor desconhecido
wanted-list-status-label = [color=darkgray]status:[/color] {$status ->
        [suspected] [color=yellow]suspeito[/color]
        [wanted] [color=red]procurado[/color]
        [detained] [color=#b18644]detido[/color]
        [paroled] [color=green]sob condicional[/color]
        [discharged] [color=green]liberado[/color]
        [search] [color=#33cccc]revista[/color]
        [perma] [color=#343434]perma[/color]
        [dangerous] [color=red]perigoso[/color]
        [demote] [color=red]rebaixar[/color]
        *[other] nenhum
    }
wanted-list-history-table-time-col = Hora
wanted-list-history-table-reason-col = Crime
wanted-list-history-table-initiator-col = Autor
