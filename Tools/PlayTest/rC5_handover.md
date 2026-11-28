# Round S5 C5 handover (2026-11-28)

Read `rC5_status_section.md` (the roster finding, the table per cell, the HUD line) and `rC5_level_guide_section.md`
(the length rule, the roster rule). **Finished.**

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the clones are stopped. Remco's save untouched (MD5 79247f8af6604d72dbb86397d34306a4 throughout).
- **Roster rule**: `Progression.OwnsRewardOf`: no cell owns the weapon its own level rewards, on any difficulty
  (paper player, plan search, counter table, bots). The game already filtered the bar by the save; `_availableTowers`
  holding the whole roster is by design. Only Prism Causeway Hard and Psycho had been played with the Tesla.
- **Shipped data**: Prism Causeway Psycho walkers 1.25 -> **1.1** (`CausewayWalkers`). Nothing else.
- **HUD**: BOSS only on a boss's own wave; an earlier boss still alive reads "Wave n/m  ! <name> still alive"
  (`LevelContext.LingeringBoss`, `hud.wave_boss_alive`). Stills: `TowerDefenseWorkers/rC5/stills/`.
- **Final table** (sensible bot / best plan, seeds won of 3): Narrows E 3/3, M 3/3, H 3 (96-98 %) / 3, P 0 / 3;
  Causeway E 3/3, M 3 (98-100) / 0, H 3 (whole) / 3, P 0 / 3 (89-95 %); Sparkfield E 3/3, M 3/3, H 3 (whole) / 3,
  P 1 / 3; Thousand Steps E 3/3, M 3 (95-100) / 3, H 3 (90-98) / 3, P 0 / 3 (94-97 %).
- **Open**: Prism Causeway Hard whole for the sensible bot (next lever: its thinned stretch 0.6 -> 0.7); the own-level
  research and perk of the Hard and Psycho player (round 22f) left as they were.
- **Project files to delete** (the stage no longer has them; the copy back deletes nothing):
  `Tools/PlayTest/Plans/Level_C1_01_2_strategy21.json`.
- **Known red**: none. Never start `PlanSearchTests` by name outside a search script.
- **Backups outside the project**: `TowerDefenseWorkers/rC5_plans_before`, `rC5_skilled_picks_before.txt`,
  `rC5_skilled_picks_project_before.txt`, `rC5_plans_summary_before.txt`; every step's records, plans, outputs and
  scripts in `TowerDefenseWorkers/rC5/` (`sb.sh`, `apply.sh`, `tests.sh`, `wg.sh` for a wave's groups, `boss_scale.cs`).
- **Not written to Docs/**: the two section files (and 88n to C4 before them).
- **Next**: row D.
