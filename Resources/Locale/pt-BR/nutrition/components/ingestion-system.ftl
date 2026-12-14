### Interaction Messages

# System

## When trying to ingest without the required utensil... but you gotta hold it
ingestion-you-need-to-hold-utensil = Você precisa estar segurando {ARTIGO-UM($utensil)} {$utensil} para comer isso!

ingestion-try-use-is-empty = {CAPITALIZE(ARTIGO-O($entity))} {$entity} está {MAKEGENERO("vazio", $entity)}!
ingestion-try-use-wrong-utensil = Você não consegue {$verb} {ARTIGO-O($food)} {$food} com {ARTIGO-UM($utensil)} {$utensil}.

ingestion-remove-mask = Você precisa tirar {ARTIGO-O($entity)} {$entity} primeiro.

## Failed Ingestion

ingestion-you-cannot-ingest-any-more = Você não consegue {$verb} mais nada!
ingestion-other-cannot-ingest-any-more = {CAPITALIZE(PRONOME-ELE($target))} não consegue {$verb} mais nada!

ingestion-cant-digest = Você não consegue digerir {ARTIGO-O($entity)} {$entity}!
ingestion-cant-digest-other = {CAPITALIZE(PRONOME-ELE($target))} não consegue digerir {ARTIGO-O($entity)} {$entity}!

## Action Verbs, not to be confused with Verbs

ingestion-verb-food = Comer
ingestion-verb-drink = Beber

# Edible Component

edible-nom = Nhom. {$flavors}
edible-nom-other = Nhom.
edible-slurp = Slurp. {$flavors}
edible-slurp-other = Slurp.
edible-swallow = Você engole {ARTIGO-O($food)} {$food}
edible-gulp = Glup. {$flavors}
edible-gulp-other = Glup.

edible-has-used-storage = Você não pode {$verb} {ARTIGO-O($food)} {$food} com um item guardado dentro.

## Nouns

edible-noun-edible = comestível
edible-noun-food = comida
edible-noun-drink = bebida
edible-noun-pill = pílula

## Verbs

edible-verb-edible = ingerir
edible-verb-food = comer
edible-verb-drink = beber
edible-verb-pill = engolir

## Force feeding

edible-force-feed = {CAPITALIZE($user)} está tentando te fazer {$verb} algo!
edible-force-feed-success = {CAPITALIZE($user)} forçou você a {$verb} algo! {$flavors}
edible-force-feed-success-user = Você alimentou {$target}
