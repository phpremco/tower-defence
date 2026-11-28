# Round S5 C3 handover (2026-11-27)

Read `rC3_status_section.md` (the table per cell, the levers, every step) and `rC3_level_guide_section.md`.
**Finished: both long levels are on their bars except the two points under "Open".**

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the clones are stopped. Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145).
- **Shipped**: Sparkfield scalar 1.5, walkers 1/1/1.3/1.6, Core Wisp (14) 1.12 Hard, 1.5 Psycho. Thousand Steps
  scalar 2.1, walkers 1/1/2.3/2.6, Roller King (18) 2.0 Hard, 1.85 Psycho. Start money unchanged.
  (`wave_tuning.txt`, `LevelSpecs.Crystal.07_10.cs`.)
- **Final table** (sensible bot / best plan, seeds won of 3): Sparkfield E 3 / 3, M 3 (99-100 %) / 3, H 2 / 2,
  P 1 / 3; Thousand Steps E 3 / 3, M 3 (97-99 %) / 3, H 2 / 3 (plans whole), P 0 / 3 (plans 88-97 %).
- **Open**: Thousand Steps Hard is whole for every searched plan (start money 370 is the untried lever);
  Sparkfield Hard sits on a cliff (walkers 1.25 whole / 1.35 lost).
- **Run length** Medium x1: Sparkfield 9.3 min, Thousand Steps 18.7 min (bot game time, no early calls).
- **Tools**: `skip_wave.cs` works again (stills via `r88_shots.sh` `skip:<n>`); `rC3_strikes.cs` prints the lightning
  clocks. The step script used all round: `TowerDefenseWorkers/rC3/step.sh <name> "<nodes>" "<diffs>" "<keys>"
  "<batch diffs>"` (compile, `ApplyRoundC`, search, batch, table); start it with `nohup` and wait on "== done".
- **Known red**: none. Never start `PlanSearchTests` by name outside a search script.
- **Backups outside the project**: `TowerDefenseWorkers/rC3_plans_before`, `rC3_skilled_picks_before.txt`,
  `rC3_plans_summary_before.txt`; every step's records and outputs in `TowerDefenseWorkers/rC3/`.
- **Not written to Docs/**: the two section files (and 88n to C2 before them).
- **Next**: C4 (levels 7 and 8 to 24 / 28 waves and rebalance: expect the scalar near x1.8), then row D.
