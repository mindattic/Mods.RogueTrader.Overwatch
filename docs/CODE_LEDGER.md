# Code ledger: Mods.RogueTrader.Overwatch

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger Mods.RogueTrader.Overwatch`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 16 of 16 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `.github/brochure.json` | RTO-T150 | assigned | vendor |
| `.github/workflows/docs.yml` | RTO-T150 | assigned | vendor: Agency brochure workflow (RTO-T136 parented only in MAT-T356, R73) |
| `.github/workflows/publish.yml` | RTO-T113 | assigned | byte-identical to Mods.RogueTrader.Brevity's; Shared has no workflow helper (R35, reported) |
| `.publish-state.json` | RTO-T116 | assigned |  |
| `mod/Blueprints/CommonMobFact.jbp_patch` | RTO-T4 | assigned | game-mod content (R69): enemy weapon grant |
| `mod/Blueprints/Hustle_Ability.jbp` | RTO-T109 | assigned | game-mod content (R69) |
| `mod/Blueprints/Overwatched_Buff.jbp` | RTO-T54 | assigned | game-mod content (R69) |
| `mod/Blueprints/OverwatchShots_Buff.jbp` | RTO-T13 | assigned | game-mod content (R69); RTO-T13 seated under F1.2 |
| `mod/Blueprints/Overwatch_Ability.jbp` | RTO-T141 | assigned | game-mod content (R69) |
| `mod/Blueprints/Overwatch_Feature.jbp` | RTO-T4 | assigned | game-mod content (R69) |
| `mod/Blueprints/Overwatch_PartyFeature.jbp` | RTO-T146 | assigned | game-mod content (R69) |
| `mod/Blueprints/ReflexShot_Ability.jbp` | RTO-T111 | assigned | game-mod content (R69) |
| `mod/Blueprints/Suppressed_Buff.jbp` | RTO-T142 | assigned | game-mod content (R69) |
| `mod/Blueprints/Suppression_Ability.jbp` | RTO-T142 | assigned | game-mod content (R69) |
| `mod/Bundles/.keep` | RTO-T104 | assigned | build |
| `mod/Localization/` | RTO-T149 | assigned | game-mod content (R69); seven files stale, fix RTO-T164 |
| `mod/OwlcatModificationManifest.json` | RTO-T150 | assigned | package metadata |
| `mod/OwlcatModificationSettings.json` | RTO-T150 | assigned | package metadata |
| `nexus.json` | RTO-T115 | assigned |  |
| `src/RogueTrader.Overwatch/Abilities.cs` | RTO-T157 | assigned | debt: shared rules plus cone-only and party-copy patches; credit to RTO-T111 wrong on reading |
| `src/RogueTrader.Overwatch/AbilityOutline.cs` | RTO-T162 | assigned | debt: line material repeated with SuppressionLine; the cone outline is RTO-T56 (seated under F1.2) |
| `src/RogueTrader.Overwatch/ActionBar.cs` | RTO-T146 | assigned | row-2 placement and removed-stays-removed; credit to RTO-T111 wrong |
| `src/RogueTrader.Overwatch/DamageInterrupt.cs` | RTO-T67 | assigned | the story's text is this file; credit to RTO-T111 wrong |
| `src/RogueTrader.Overwatch/EnemyAi.cs` | RTO-T159 | assigned | debt: F2.2's AI plus F1.3's pinned rule; GUID copies go in RTO-T158 |
| `src/RogueTrader.Overwatch/HitChancePreview.cs` | RTO-T80 | assigned | overtip preview, now seated under F1.2; credit to RTO-T111 wrong |
| `src/RogueTrader.Overwatch/Hustle.cs` | RTO-T109 | assigned | Hustle only; fix RTO-T163 follows |
| `src/RogueTrader.Overwatch/Icons.cs` | RTO-T158 | assigned | debt: GUID copies; the behaviour is built story RTO-T155 |
| `src/RogueTrader.Overwatch/Main.cs` | RTO-T156 | assigned | debt: the entry (built membrane RTO-T153) plus F2.1's PartyGrant (:33-79); returns to T153 once the debt lands (R68) |
| `src/RogueTrader.Overwatch/OverwatchCone.cs` | RTO-T158 | assigned | debt: a GUID copy at :25; the behaviour is F1.2 (RTO-T141); credit to RTO-T94 wrong |
| `src/RogueTrader.Overwatch/OverwatchDebuff.cs` | RTO-T54 | assigned | snap-shot penalty and the Overwatched debuff; fix RTO-T165 follows |
| `src/RogueTrader.Overwatch/ReflexShot.cs` | RTO-T160 | assigned | debt: carries Suppression's SetRawHitChance; otherwise RTO-T111 (credit stood); fix RTO-T166 follows |
| `src/RogueTrader.Overwatch/RogueTrader.Overwatch.csproj` | RTO-T150 | assigned | build: install, icon list, Shared import |
| `src/RogueTrader.Overwatch/Suppression.cs` | RTO-T160 | assigned | debt: clears F1.2's state; credit to RTO-T111 wrong |
| `src/RogueTrader.Overwatch/SuppressionLine.cs` | RTO-T162 | assigned | debt: line material repeated; the tether is RTO-T65 (seated under F1.3) |
| `src/RogueTrader.Overwatch/VisualsDriver.cs` | RTO-T154 | assigned | built membrane of E1 |
| `tools/Enable-Mod.ps1` | RTO-T3 | assigned | credit stood on reading |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `src/RogueTrader.Overwatch/Abilities.cs` | accounted | RTO-T157 | assigned |  |
| `src/RogueTrader.Overwatch/AbilityOutline.cs` | accounted | RTO-T162 | assigned |  |
| `src/RogueTrader.Overwatch/ActionBar.cs` | accounted | RTO-T146 | assigned |  |
| `src/RogueTrader.Overwatch/DamageInterrupt.cs` | accounted | RTO-T67 | assigned |  |
| `src/RogueTrader.Overwatch/EnemyAi.cs` | accounted | RTO-T159 | assigned |  |
| `src/RogueTrader.Overwatch/HitChancePreview.cs` | accounted | RTO-T80 | assigned |  |
| `src/RogueTrader.Overwatch/Hustle.cs` | accounted | RTO-T109 | assigned |  |
| `src/RogueTrader.Overwatch/Icons.cs` | accounted | RTO-T158 | assigned |  |
| `src/RogueTrader.Overwatch/Main.cs` | accounted | RTO-T156 | assigned |  |
| `src/RogueTrader.Overwatch/OverwatchCone.cs` | accounted | RTO-T158 | assigned |  |
| `src/RogueTrader.Overwatch/OverwatchDebuff.cs` | accounted | RTO-T54 | assigned |  |
| `src/RogueTrader.Overwatch/ReflexShot.cs` | accounted | RTO-T160 | assigned |  |
| `src/RogueTrader.Overwatch/Suppression.cs` | accounted | RTO-T160 | assigned |  |
| `src/RogueTrader.Overwatch/SuppressionLine.cs` | accounted | RTO-T162 | assigned |  |
| `src/RogueTrader.Overwatch/VisualsDriver.cs` | accounted | RTO-T154 | assigned |  |
| `tools/Enable-Mod.ps1` | accounted | RTO-T3 | assigned |  |
