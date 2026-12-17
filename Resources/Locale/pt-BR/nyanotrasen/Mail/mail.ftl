mail-recipient-mismatch = O nome ou o cargo do destinatário não confere.
mail-invalid-access = O nome e o cargo do destinatário conferem, mas o acesso não é o esperado.
mail-locked = A trava antiviolação não foi removida. Passe o ID do destinatário.
mail-desc-far = Uma encomenda. Desta distância não dá para ver para quem ela é.
mail-desc-close = Uma encomenda endereçada a { CAPITALIZE($name) }, { $job }.
mail-desc-fragile = Tem uma [color=red]etiqueta vermelha de frágil[/color].
mail-desc-priority = A [color=yellow]fita amarela de prioridade[/color] da trava antiviolação está ativa. É melhor entregar a tempo!
mail-desc-priority-inactive = A [color=#886600]fita amarela de prioridade[/color] da trava antiviolação está inativa.
mail-unlocked = Sistema antiviolação destravado.
mail-unlocked-by-emag = Sistema antiviolação *BZZT*.
mail-unlocked-reward = Sistema antiviolação destravado. { $bounty } spesos foram adicionados à conta da logística.
mail-penalty-lock = TRAVA ANTIVIOLAÇÃO QUEBRADA. CONTA BANCÁRIA DA LOGÍSTICA PENALIZADA EM { $credits } SPESOS.
mail-penalty-fragile = INTEGRIDADE COMPROMETIDA. CONTA BANCÁRIA DA LOGÍSTICA PENALIZADA EM { $credits } SPESOS.
mail-penalty-expired = ENTREGA ATRASADA. CONTA BANCÁRIA DA LOGÍSTICA PENALIZADA EM { $credits } SPESOS.
mail-item-name-addressed = encomenda ({ $recipient })
command-mailto-description = Coloca uma encomenda na fila para ser entregue a uma entidade. Exemplo de uso: `mailto 1234 5678 false false`. O conteúdo do contêiner alvo será transferido para uma encomenda de verdade.
command-mailto-help = Uso: { $command } <recipient entityUid> <container entityUid> [is-fragile: true or false] [is-priority: true or false] [is-large: true or false, optional]
command-mailto-no-mailreceiver = A entidade destinatária não tem { $requiredComponent }.
command-mailto-no-blankmail = O protótipo { $blankMail } não existe. Algo está muito errado. Contate um programador.
command-mailto-bogus-mail = { $blankMail } não tinha { $requiredMailComponent }. Algo está muito errado. Contate um programador.
command-mailto-invalid-container = A entidade contêiner alvo não tem um contêiner { $requiredContainer }.
command-mailto-unable-to-receive = Não foi possível configurar a entidade destinatária para receber correspondência. Talvez falte o ID.
command-mailto-no-teleporter-found = Não foi possível associar a entidade destinatária a nenhum teleportador de correio de estação. O destinatário pode estar fora da estação.
command-mailto-success = Sucesso! A encomenda foi colocada na fila para o próximo teleporte em { $timeToTeleport } segundos.
command-mailnow = Força todos os teleportadores de correio a entregarem outra leva de correspondência o quanto antes. Isso não ignora o limite de correspondência não entregue.
command-mailnow-help = Uso: { $command }
command-mailnow-success = Sucesso! Todos os teleportadores de correio vão entregar outra leva de correspondência em breve.
