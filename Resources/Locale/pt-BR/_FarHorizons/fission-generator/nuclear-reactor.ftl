### Popups
reactor-smoke-start = {CAPITALIZE(ARTIGO-O($owner))} {$owner} começa a soltar fumaça!
reactor-smoke-stop = {CAPITALIZE(ARTIGO-O($owner))} {$owner} para de soltar fumaça.
reactor-fire-start = {CAPITALIZE(ARTIGO-O($owner))} {$owner} começa a pegar fogo!
reactor-fire-stop = {CAPITALIZE(ARTIGO-O($owner))} {$owner} para de queimar.
reactor-unanchor-warning = Você não pode desancorar o reator nuclear enquanto ele não estiver vazio ou estiver acima de 80C!
reactor-anchor-warning = Posição de ancoragem inválida.
### Mensagens
reactor-smoke-start-message = ALERTA: {ARTIGO-O($owner)} {$owner} atingiu uma temperatura perigosa: {$temperature}K. Intervenha imediatamente para evitar o derretimento.
reactor-smoke-stop-message = {CAPITALIZE(ARTIGO-O($owner))} {$owner} esfriou abaixo da temperatura perigosa. Tenha um bom dia.
reactor-fire-start-message = ALERTA: {ARTIGO-O($owner)} {$owner} atingiu temperatura CRÍTICA: {$temperature}K. DERRETIMENTO IMINENTE.
reactor-fire-stop-message = {CAPITALIZE(ARTIGO-O($owner))} {$owner} esfriou abaixo da temperatura crítica. Derretimento evitado.
reactor-temperature-dangerous-message = {CAPITALIZE(ARTIGO-O($owner))} {$owner} está em temperatura perigosa: {$temperature}K.
reactor-temperature-critical-message = {CAPITALIZE(ARTIGO-O($owner))} {$owner} está em temperatura crítica: {$temperature}K.
reactor-temperature-cooling-message = {CAPITALIZE(ARTIGO-O($owner))} {$owner} está esfriando: {$temperature}K.
reactor-melting-announcement = Um reator nuclear a bordo da estação está começando a derreter. Recomenda-se evacuar a área ao redor.
reactor-melting-announcement-sender = Emergência Nuclear
reactor-meltdown-announcement = Um reator nuclear a bordo da estação sofreu uma sobrecarga catastrófica. Detritos radioativos, precipitação nuclear e incêndios de refrigerante são prováveis. Recomenda-se fortemente a evacuação imediata da área ao redor.
reactor-meltdown-announcement-sender = Derretimento Nuclear
### Interface
comp-nuclear-reactor-ui-locked = Travado
comp-nuclear-reactor-ui-insert-button = Inserir
comp-nuclear-reactor-ui-remove-button = Remover
comp-nuclear-reactor-ui-eject-button = Ejetar
comp-nuclear-reactor-ui-view-change = Mudar Visão
comp-nuclear-reactor-ui-view-temp = Visão de Temperatura
comp-nuclear-reactor-ui-view-neutron = Visão de Nêutrons
comp-nuclear-reactor-ui-view-target = Visão de Alvo
comp-nuclear-reactor-ui-status-panel = Estado do Reator
comp-nuclear-reactor-ui-reactor-temp = Temperatura
comp-nuclear-reactor-ui-reactor-rads = Radiação
comp-nuclear-reactor-ui-reactor-therm = Potência Térmica
comp-nuclear-reactor-ui-reactor-control = Barras de Controle
comp-nuclear-reactor-ui-therm-format = { POWERWATTS($power) }
comp-nuclear-reactor-ui-footer-left = Perigo: radiação alta.
comp-nuclear-reactor-ui-footer-right = 0.7 REV 1
