reagent-effect-guidebook-deal-stamina-damage =
    { $chance ->
        [1] { $deltasign ->
                [1] Causa
                *[-1] Cura
            }
        *[other]
            { $deltasign ->
                [1] causar
                *[-1] curar
            }
    } { $amount } de dano de estamina { $immediate ->
                    [true] imediato
                    *[false] ao longo do tempo
                  }

reagent-effect-guidebook-stealth-entities = Camufla as criaturas vivas próximas.

reagent-effect-guidebook-change-faction = Muda a facção da criatura para {$faction}.

reagent-effect-guidebook-mutate-plants-nearby = Muta aleatoriamente as plantas próximas.

reagent-effect-guidebook-dnascramble = Embaralha o DNA da pessoa.

reagent-effect-guidebook-change-species = Transforma o alvo em {$species}.

reagent-effect-guidebook-change-species-random = Transforma o alvo em uma espécie totalmente aleatória.

reagent-effect-guidebook-sex-change = Troca o gênero da pessoa

reagent-effect-guidebook-immunity-modifier =
    { $chance ->
        [1] Modifica
        *[other] modificar
    } a taxa de ganho de imunidade em {NATURALFIXED($gainrate, 5)} e a força em {NATURALFIXED($strength, 5)} por pelo menos {NATURALFIXED($time, 3)} {MANY("segundo", $time)}

reagent-effect-guidebook-disease-progress-change =
    { $chance ->
        [1] Modifica
        *[other] modificar
    } o progresso das doenças do tipo {$type} em {NATURALFIXED($amount, 5)}

reagent-effect-guidebook-disease-mutate = Muta as doenças em {NATURALFIXED($amount, 4)}
