---
layer: release
status: living
---
# Mods.RogueTrader.Overwatch — Release charter

> The one finish line this repo is working toward. Every open ticket in this repo sits under one of the epics
> below, and every epic is part of the milestone. Work that does not fit is out of scope until this milestone is
> reached (owner, 2026-11-27, MAT-T319).

## 1. What this is
An Owlcat-format mod for Warhammer 40,000: Rogue Trader that gives every gun Reflex Shot, Overwatch, Suppression
and Hustle, for heroes and enemies alike, built on the engine's own overwatch mechanic.

## 2. The milestone: Overwatch 7.0.0 on Nexus {#milestone}
- **Milestone:** MS-55, "Overwatch 7.0.0 on Nexus, working"
- **Published means:** a 7.0.0 file on Nexus Mods mod 677 (uploaded by `.github/workflows/publish.yml` from a
  GitHub release), installable by hand or with Vortex.
- **The natural stopping point:** the four shipped abilities work with every ranged weapon (sniper rifles
  included), the two reported bugs are fixed, Hunker Down (the one ability already designed and iconed) is in,
  and that build is the file players download. After that the mod is complete; new abilities wait.

## 3. Done when (acceptance checks)
1. build — `dotnet build -c Release src/RogueTrader.Overwatch` builds clean on main and writes
   `dist/RogueTrader.Overwatch-7.0.0.zip`.
2. exists — the 7.0.0 file is live on https://www.nexusmods.com/warhammer40kroguetrader/mods/677.
3. signoff — the owner runs `docs/TESTING.md` in game on the 7.0.0 build: all five abilities, sniper rifle
   included, save and load.

## 4. Epics, in priority order
| Priority | Epic (ticket) | What it delivers | Features |
|---|---|---|---|
| 900 | RTO-T125 Ability fixes | The two reported bugs in shipped abilities | RTO-T126 Sniper rifle activation (990), RTO-T127 Cone outline look (980) |
| 800 | RTO-T128 Hunker Down | The fifth ability: skip a turn, Deflection buff, HP regen by cover | RTO-T129 Hunker Down ability (890), RTO-T130 Hunker Down text and docs (880) |
| 700 | RTO-T131 Nexus 7.0.0 release | Version bump, header art, page text, upload | RTO-T132 Release 7.0.0 (790) |

The complete product, built and unbuilt, is in [SPEC.md](SPEC.md); this milestone finishes it.

## 5. Out of scope (not before this milestone)
Permanent rejections (abilities beyond the five, bughunt passes, multiplayer-specific features, rebalancing) are on
SPEC.md's **Never in the product** list. Nothing is deferred: MS-55 is the finished product.

## 6. Current verified state
- Reflex Shot, Overwatch, Suppression and Hustle are implemented (`src/RogueTrader.Overwatch/*.cs`, RTO-T109,
  RTO-T111); 8 UI languages; enemy AI uses them (`EnemyAi.cs`).
- Nexus mod 677 exists (3.0.0 uploaded, `docs/NEXUS_PAGE.md`); `nexus.json` and `publish.yml` are set up
  (RTO-T113, RTO-T115). The repo is at 6.0.0; `.publish-state.json` was seeded as a baseline (RTO-T116).
- The HunkerDown icon is already in `assets/` (RTO-T110).

## 7. Decision record
- 2026-11-27 — charter drafted from README/DESIGN/NEXUS_PAGE/tickets; Legion vote: Approve, 9/9, Plurality quorum, no dissent.
- Triage: 7 open → done 0, duplicate 0, wont-do 1 (RTO-T123 bughunt), kept 6 (RTO-T106, T107, T110 story with T119/T120/T121); 2 new tasks (RTO-T133 Hunker Down localization, RTO-T134 bump and release 7.0.0).
- 2026-11-30 — MAT-T360 consolidation: 17 open → done 0, superseded 0, wont-do 0, kept 17 (RTO-T137 header art
  joined the release); spec: built 39, active 9, next milestones 0 stories (MS-55 is the finished product).
