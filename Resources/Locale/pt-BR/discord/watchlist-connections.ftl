discord-watchlist-connection-header =
    { $players ->
        [one] { $players } jogador de uma watchlist conectou
       *[other] { $players } jogadores de uma watchlist conectaram
    } a { $serverName }
discord-watchlist-connection-entry =
    - { $playerName } com a mensagem "{ $message }"{ $expiry ->
        [0] { "" }
       *[other] { " " }(expira <t:{ $expiry }:R>)
    }{ $otherWatchlists ->
        [0] { "" }
        [one] { " " }e mais { $otherWatchlists } watchlist
       *[other] { " " }e mais { $otherWatchlists } watchlists
    }
