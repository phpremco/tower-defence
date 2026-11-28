# Round 88s handover (2026-11-27, night)

Read `r88s_status_section.md` (levers, the table of every cell, open items), then `r88s_level_guide_section.md`.
The round was finished, not cut short.

- **State.** Stage and project in step after the copy back at the end of the round. Nothing committed. The stage's
  editor and the worker clones are stopped.
- **Every cell, final data** (start money in brackets; scalars Landing Site 0.76, Glass Meadows 0.95, Shard Ridge
  0.85, Fault Line 1.04, Quartz Flats 0.93, Crysium Vein 0.79; `SplitFrontWalkers` Hard 0.73):
  - Landing Site: Easy (160) right; Medium (200) right by Remco, hard for bots; Hard (200) too hard for bots,
    untouched; Psycho (600) right.
  - Glass Meadows: Easy (176) right; Medium (220) right, easy side; Hard (220) right; Psycho (660) right.
  - Shard Ridge: Easy (192), Medium (240) right; Hard (350) right, a tick tougher; Psycho (920) right.
  - Fault Line: Easy (208), Medium (290) right; Hard (420) right; Psycho (740) right, easy for one plan.
  - Quartz Flats: Easy (224) right; Medium (280) right, easy side; **Hard (240) still too easy**; Psycho (520) right.
  - Crysium Vein: Easy (240), Medium (360) right; Hard (370) right, easy side; Psycho (800) right.
- **Not written to Docs/**: `r88s_status_section.md`, `r88s_level_guide_section.md` (88n to 88r's sections are
  still to be applied too).
- **First thing to learn**: Remco's play of Shard Ridge Hard (350), Quartz Flats Hard (240), Landing Site Hard (200).
- **Levers**: `BalanceRules.SplitFrontWalkers` (per difficulty, maps of fronts only), `wave_tuning.txt` +
  `stage.sh run ApplyWaves.cs ApplyWaves.Run`, `r88e_start_money_arg.txt` + `start_money_pins.txt` +
  `stage.sh run Round88eStartMoney.cs Round88eStartMoney.Set`. Quartz Flats Hard answers to none of them.
- **Measure**: `R88S_WORKERS=5 bash Tools/PlayTest/r88s_batch.sh <name> "C1_05" "2" "0.9,1,1.12"`, then
  `python -I Tools/PlayTest/r88s_summary.py Tools/PlayTest/pressure_<name>_records.txt`. A plan search
  (`r88l_search.sh <node> <key>`) takes four to five minutes a level and drops kept plans: run `r88s_keep_plan.sh`
  again after it (old plans: `TowerDefenseWorkers/r88s_plans_before`).
- **Known red**: the stale grace gate in `CombatRulesTests`.
- **Backups outside the project**: `TowerDefenseWorkers/r88s_before` (waves, levels, profiles, scalars, start sums,
  pins before the round), `r88s_plans_before`, `r88s_skilled_picks_before.txt`.
- **Obsolete in the project**: see "Files" in the status section.
