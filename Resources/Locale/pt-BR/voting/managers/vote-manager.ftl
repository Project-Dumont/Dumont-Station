# Displayed as initiator of vote when no user creates the vote
ui-vote-initiator-server = O Servidor

## Default.Votes

ui-vote-restart-title = Reiniciar rodada
ui-vote-restart-succeeded = Reinício de rodada aceito.
ui-vote-restart-failed = Reinício de rodada negado (necessário { TOSTRING($ratio, "P0") }).
ui-vote-restart-fail-not-enough-ghost-players = Restart vote failed: Um mínimo de { $ghostPlayerRequirement }% jogadores fantasmas é necessário para iniciar uma votação de reinicialização. Atualmente, não há jogadores fantasmas suficientes.

 $ghostPlayerRequirement ?% ghost players
ui-vote-restart-yes = Sim
ui-vote-restart-no = Não
ui-vote-restart-abstain = Nulo

ui-vote-gamemode-title = Próximo modo de jogo
ui-vote-gamemode-tie = Empate na escolha do modo de jogo! Escolhendo... { $picked }
ui-vote-gamemode-win = { $winner } venceu a escolha do modo de jogo!

ui-vote-map-title = Próximo mapa
ui-vote-map-tie = Empate na escolha de mapa! Escolhendo... { $picked }
ui-vote-map-win = { $winner } venceu a escolha de mapa!
ui-vote-map-notlobby = Votar para mapas só é válido no lobby pré-round!
ui-vote-map-notlobby-time = Votar para mapas só é válido no lobby pré-round com pelo menos { $time } restante!
ui-vote-votekick-unknown-initiator = Um jogador
ui-vote-votekick-unknown-target = Jogador desconhecido
ui-vote-votekick-title = { $initiator } iniciou uma votação para expulsar o jogador: { $targetEntity }. Motivo: { $reason }
ui-vote-votekick-success = A votação para expulsar { $target } foi aprovada. Motivo: { $reason }
ui-vote-votekick-failure = A votação para expulsar { $target } falhou. Motivo: { $reason }
ui-vote-votekick-not-enough-eligible = Não há eleitores aptos suficientes online para iniciar uma votação de expulsão: { $voters }/{ $requirement }
ui-vote-votekick-server-cancelled = A votação para expulsar { $target } foi cancelada pelo servidor.
ui-vote-votekick-yes = Sim
ui-vote-votekick-no = Não
ui-vote-votekick-abstain = Nulo
