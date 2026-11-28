# Round S5 C4 handover (2026-11-27)

Read `rC4_status_section.md` (Remco's three play notes and what changed, the table per cell, levers, steps, the length
rule) and `rC4_level_guide_section.md`. **Finished.**

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the clones are stopped. Remco's save was written by his own play during the round (the curator's
  developer switch); no tool of the round touches it.
- **Shipped**: Whistling Narrows 24 waves, scalar 1.47, walkers 1/1/1.33/1.38, Pack Alpha (12) 0.8/1.25, raids x1.5 on
  Medium and Hard. Prism Causeway 28 waves, scalar 1.85, walkers 1/1/0.85/1.25, Roller King (14) 0.7/1, Hard waves
  13-18 at 0.6 crowd. Sparkfield Hard walkers 1.0, Core Wisp 1.0, waves 19-22 at 0.7 crowd. Thousand Steps Medium 1.08,
  Hard 1.5 with the Roller King on 1.6. New lever `WaveScriptSpec.Crowd` (`CrowdSpec.cs`).
- **Rule**: Hard is set on the sensible bot (3/3 with some base loss), Psycho on the plans.
- **Open**: the Tesla is in `_availableTowers` of levels 7 and 8 and the bots build it; Whistling Narrows Medium whole
  (cliff); Prism Causeway Medium has no winning plan; Sparkfield Hard whole for the bot.
- **Run length** Medium x1: Whistling Narrows 12.4 min, Prism Causeway 12.3 min.
- **Known red**: none. Never start `PlanSearchTests` by name outside a search script.
- **Backups outside the project**: `TowerDefenseWorkers/rC4_plans_before`, `rC4_skilled_picks_before.txt`,
  `rC4_plans_summary_before.txt`; every step's records, outputs and scripts in `TowerDefenseWorkers/rC4/`.
- **Not written to Docs/**: the two section files (and 88n to C3 before them).
- **Next**: row D.
