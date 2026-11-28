# Round S5 Pre-A handover (2026-11-27)

Read `rPreA_status_section.md` (what changed, the baseline table, proposals, open items). The round was finished,
not cut short.

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the worker clones are stopped. Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145).
- **One thing the copy back cannot do: deletions.** `stage.sh back` copies and never deletes, and the agent may
  not delete in the project. These are gone from the stage and still in the project; delete them there (or the
  next `stage.sh make` puts them back in the stage):
  - `Assets/_Project/Scripts/Enemies/BoltBurst.cs` and `BoltBurst.cs.meta` (nothing refers to it)
  - `Tools/PlayTest/r88o_brace_stills.sh`
  - `Tools/PlayTest/pressure_r88o_tr.txt`, `pressure_r88o_tr_records.txt`
  - `Tools/PlayTest/pressure_r88s_tr1*`, `pressure_r88s_ls230*`, `pressure_r88s_r1*` to `_r5*`, `pressure_r88s_base2*`,
    `pressure_r88s_ladder12*` (each a `.txt` and a `_records.txt`: 18 files)
  - `Tools/PlayTest/Plans_old_r86/`, `Tools/PlayTest/Plans_old_r87/`
  - In `Tools/PlayTest/Plans/`, the Hard and Psycho plans the new search no longer has: every
    `Level_C1_0x_2_*` / `Level_C1_0x_3_*` file in the project that is not in the stage (`stage.sh diff` lists them
    as project-only lines). The two `Plans` folders were equal when the round began (88t had put the stage's back
    from the project), so there were no older stale plan files to find.
- **Budget**: `FinalePlan.CrystalPlainsResearchBudget` 844; planned towers in `LevelSpecs.CrystalPlanned`; then
  `bash Tools/PlayTest/stage.sh run ApplyPreA.cs ApplyPreA.Run`, then PreATests, Round66Tests, ContinentEconomyTests.
- **Search and measure**: `bash Tools/PlayTest/rPreA_search.sh "<nodes>" "<difficulties>"` from the stage, then
  `R88S_WORKERS=5 R88S_CELLS="C1_03:2:strategy12 C1_03:1:sensible" bash Tools/PlayTest/r88s_batch.sh <name>`,
  `python -I Tools/PlayTest/r88s_summary.py Tools/PlayTest/pressure_<name>_records.txt`. 258 runs took 26 minutes.
- **Baseline**: `pressure_rPreA_base_records.txt` (bot 5:a38dc6ce, data e60f398f). The picks file was written after
  it, so the next batch carries another bot hash with the same plans.
- **Off their bar**: Landing Site Medium and Hard (bots), Glass Meadows Hard (no plan wins), Fault Line Hard (plain
  player wins every seed above 80 %), Quartz Flats Hard (plain player wins every seed). Proposals in the status
  section; nothing was retuned.
- **Start energy for S5 levels**: `LevelDefinition._startEnergy` per difficulty; check a level with
  `WaveTiming.FirstDroneWave(level, medium, level.RepairDrone)`. Levels 1 to 6 give wave 5 or 6 at a start of 0.
- **Tower type cap**: inert until a player owns five guns (level 9). `BalanceRules.PlanTowerTypeCap`.
- **Known red**: none. Ignored with a dated reason: the grace gate in `CombatRulesTests`.
- **Never** start the EditMode class `PlanSearchTests` by name outside a search script.
- **Not written to Docs/**: `rPreA_status_section.md` (88n to 88t's sections are still to be applied too).
- **Backups outside the project**: `TowerDefenseWorkers/rPreA_plans_before`, `rPreA_skilled_picks_before.txt`,
  `rPreA_plans_summary_before.txt`.
