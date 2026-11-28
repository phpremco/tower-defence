# Round S5 C handover (2026-11-27)

Read `rC_status_section.md` (what changed, every measured cell, what is open) and `rC_level_guide_section.md`
(terraces, events in a spec, the family table in a searched plan). **The round was cut short by context, after row C
was built and before levels 9 and 10 were balanced. Row D was not started.**

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the worker clones are stopped. Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145).
- **Levels 9 and 10 are built, green and playable, and NOT on their bars.** Sparkfield as shipped (scalar 0.8, start
  250 / 320 / 250 / 520) is won whole by the sensible bot on every difficulty. Thousand Steps as shipped (scalar
  1.25, no Wisp) **was not played by any bot**: at 1.25 with Wisps everything was won whole, at 1.5 without them
  Medium was lost by every bot and plan (waves 16 to 18) while Hard and Psycho stayed whole.
- **The finding to start from**: on both maps Medium is much harder for the bots than Hard and Psycho, and a level
  has one scalar. Set the scalar for Medium, then bring Hard and Psycho up per difficulty (start money far lower,
  `EarlyBossShare`, raids). The health-multiple probe is the quick map of a level:
  `R88S_CELLS="C1_09:1:sensible ..." bash Tools/PlayTest/r88s_batch.sh <name> "" "" "0.8,0.9,1.12,1.25,1.4"`.
- **Every data step**: `ApplyWaves.cs` (or `ApplyRoundC.cs` after a spec change), `r88b_restamp.sh <label>` (delete
  the `r88b_<label>.log`), `rPreA_search.sh "8,9" "0,1,2,3"`, then the batch with `R88S_WORKERS=5` exported.
- **Task 0**: Whistling Narrows Medium is at **245**, not the 220 asked (220 and 235 each lose one seed whole; 245
  wins all whole). Glass Meadows Hard is on its bar through the search's new fourth plan (3/3, base whole).
- **The plan search changed, generally**: strategies written from now on read the family table
  (`StrategySpec.ReadsFamilies`), and a cell where nothing holds on paper gets a fourth plan without the best one's
  favourite gun. Old plan files play as they did. The wave ledger does not read families.
- **Known red**: none. Ignored with a dated reason: the grace gate in `CombatRulesTests` (Pre-A).
- **Never** start the EditMode class `PlanSearchTests` by name outside a search script.
- **Stills** (`TowerDefenseWorkers\stage\Logs\rC\`, not in the project) are of an earlier state: retake
  (`OUT=Logs/rC bash Tools/PlayTest/r88_shots.sh c109 8 1 "shot:play|keep 1 hud" ...`, node 9 for level 10).
- **Not written to Docs/**: `rC_status_section.md`, `rC_level_guide_section.md` (and 88n to B before them).
- **Backups outside the project**: `TowerDefenseWorkers/rC_plans_before`, `rC_skilled_picks_before.txt`,
  `rC_plans_summary_before.txt`.
