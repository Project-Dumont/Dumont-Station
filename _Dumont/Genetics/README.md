# Genética Híbrida Dumont (Wega + Trauma)

Mecânica de genética do **Dumont-Station**: o catálogo e a UI vêm do Wega
(Corvax), e as mutações/efeitos vêm do Trauma. Os dois sistemas foram fundidos
em um único catálogo data-driven (`structuralEnzymes`), com regras de
instabilidade compartilhadas.

## Estrutura

| Caminho | Conteúdo |
|---|---|
| `Content.Shared/_Dumont/Genetics/` | Núcleo compartilhado: `StructuralEnzymesPrototype` (gene unificado), `GeneticSequence` (bases/puzzles), `GeneticsInstabilityRules` (limiares), `UniqueIdentifiersData`, `AppearanceGene`, componentes, eventos e UI shared. |
| `Content.Server/_Dumont/Genetics/` | `DnaModifierSystem` (+ parciais `.Traits`, `.Map`, `.Clone`), console e sequenciamento, analisador portátil, injetor, `EnsureMarkingSystem`, sistemas por gene em `Systems/{Basic,Minor,Intermediate,Disease,Trauma}` e comandos admin. |
| `Content.Client/_Dumont/Genetics/` | `DnaModifierWindow` (abas, puzzle, sliders RGB), controladores de UI, `MegacephalySystem`, overlays de doença. |
| `Resources/Prototypes/_Dumont/Genetics/` | Catálogo de genes: `basic.yml`, `minor.yml`, `intermediate.yml`, `diseases.yml`, `trauma.yml`, `recipes.yml`, `sequencing.yml`, além dos efeitos visuais em `effects.yml`. |
| `Resources/Prototypes/_Dumont/Actions/genetics.yml` | Ações ligadas a genes (telecinese, morph, etc.). |
| `Resources/Locale/{en-US,pt-BR,ru-RU}/_dumont/genetics/` | Strings dos genes, sequenciamento e UI. |
| `docs/` | Catálogo de efeitos e tabela de instabilidade. |

## Regra de instabilidade (fonte: `GeneticsInstabilityRules.cs`)

| Total | Estágio | Efeito por tick (10 s) |
|---|---|---|
| ≤ 25 | 0 — limpo | nada |
| 26–35 | 1 | 5% de chance: 2,5 de calor |
| 36–65 | 2 | 25% de chance: 2,5 calor + 10 blunt + 2 estrutural + grito |
| 66–99 | 3 | 50% de chance: 5 calor + 50 blunt + 4 estrutural + grito |
| ≥ 100 | meltdown | colapso total |

## Decisão de organização: namespaces C#

Os **namespaces C# foram mantidos** (`Content.Shared.Genetics`,
`Content.Server.Genetics.*`, `Content.Client._Dumont.Genetics.Ui`) mesmo com a
mudança de pasta. Motivo: `Content.Shared.Genetics` é referenciado por 18
sistemas fora da genética (Forensics, PDA, Bloodstream, ID cards, efeitos de
reagente etc.). Renomear o namespace exigiria tocar esses sistemas, violando a
regra de manter mudanças estritamente dentro da genética.

A localização física não afeta a compilação: os `.csproj` usam glob padrão
(`**/*.cs`), e os protótipos YAML são carregados recursivamente de
`Resources/Prototypes/`.

## Build e teste

```powershell
Get-Process -Name "Content.Server","Content.Client" -ErrorAction SilentlyContinue | Stop-Process -Force
dotnet build -c Release --no-incremental
```

Mudanças de código exigem **rebuild + restart de servidor e client**. Mudanças
só de YAML/FTL exigem apenas **restart de servidor e client**.

## Instabilidade Espacial (efeito de teleporte)

O gene `MutationSpatialInstability` **não usa** o `ChaoticJumpSystem` global
(compartilhado com Tesla e anomalias). Ele tem sistema próprio,
`SpatialInstabilityGenSystem` (`Content.Server/_Dumont/Genetics/Systems/Disease/`),
que salta como o original mas spawna em **ambas as pontas** o pulso ciano da
anomalia de bluespace (`DumontSpatialInstabilityEffect`) e o estouro de
teleporte (`DumontSpatialInstabilityBurst`), além dos sons
`teleport_departure.ogg` / `teleport_arrival.ogg`. Ajustes ficam no YAML do gene
(`jumpMinInterval`, `jumpMaxInterval`, `rangeMin`, `rangeMax`) e os visuais em
`Resources/Prototypes/_Dumont/Genetics/effects.yml`.
