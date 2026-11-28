# Round 88l handover (working notes, kept current; the stage is the source of truth)

All work is in the stage `C:\Users\remco\TowerDefenseWorkers\stage`. Nothing was copied back yet unless a line below says
so (`stage.sh back` refuses while Remco plays; he was in Play Mode from the start of the round).

## Done
- **Shard Ridge second line (task 1).** `LevelSpecs.Crystal` C1_03 `SecondLine`: pocket (23..26, 8..9) = 8 cells, block
  (33..35, 7..9) = 9 cells south of the stretch plaza -> base (2 of them are emergency spots), 2 emergency spots north.
  19 cells against the smallest kill zone 39 = 49 %. `RoadGenerator.PickSecondLine` counts a cell once.
- **Second-line cells are level data** (`LevelDefinition.SecondLineCells`, written by `ProjectGenerator.Templates`, in
  the bake hash) and the painter draws them as foundation plates (`TerrainPainter.ShadePlate`; look in
  `VisualTheme.FoundationColor/Blend/Glow`). Stills `Logs/r88l/*.png`: lit cyan frames, readable in the whole-map view.
- **Shard Ridge Psycho (task 2).** Trace: the last Brood Mother crosses the three gates in ~100 s behind her brood with
  her health untouched, then ~100 Skitters swamp the base. Changes: no Psycho-only Brood Mother in wave 6 (level
  data), `BalanceRules.SplitFrontBoss` { 1, 1, 1, 0.85 } (a split map's boss per difficulty; formula only, the floor
  stays; in the input hash; `WaveFormulaTests` read it). Result x1 seeds 1-2 (`pressure_r88l_b_records.txt`):
  Easy sensible 2/2 (700, 700), strategy3 2/2; Medium all 2/2 (685/671 sensible); Hard sensible 1/2 (692), strategy4
  1/2 (700); Psycho strategy1 1/2 (800), strategy2 1/2 (800), sensible 0/2. Easy to Hard identical to round 88k.
  `skilled_picks.txt` Psycho line updated. Tried and dropped: `SplitFrontWalkers` per difficulty (Psycho 0.52: 1 win of
  12; 0.5: 0 of 12).
- **Tools:** `r88l_batch.sh` (bot batch on 2 clones), `r88l_search.sh` (plan search + the hang handled), `r88l_look.sh`
  (restart, rebake, stills), `r88l_paths.cs` (roads/gates/nests of every level).
- **Tests:** `Round88lTests` (7), `Round88iTests`/`Round88jTests` adapted (forward levels are no longer Shard Ridge
  alone), `WaveFormulaTests` (the boss share).

## In progress / next
- Fault Line (C1_04): forward spec written (bend front + south track, authored rifts via `ForwardDefenceSpec.Nests`,
  `ApproachFlats = "Stone"`), relayout done (attempt 0), plans searched, first batch `pressure_r88l_fl_a`.
- Crysium Vein (C1_06): forward spec written, relayout running.
- Then Quartz Flats (C1_05), Glass Meadows (C1_02) as one-road forward maps; never Landing Site.
- Per level: relayout -> `ApplyRound68` solve -> `r88l_search.sh` -> `r88l_batch.sh` -> scalar in `wave_tuning.txt` /
  start money (`r88e_start_money_arg.txt` + `Round88eStartMoney.Set`) -> stills (`r88i_stills.sh` views are Shard
  Ridge's; pass own views) -> tests.
- Docs: `r88l_status_section.md`, `r88l_level_guide_section.md` (not written yet).
- Copy back with `stage.sh back` once the open editor's Play Mode is stopped.

## State at the second note (all four other levels have a forward map in the stage)
- **Fault Line (C1_04):** relayout attempt 0. Start money Hard 240 -> 400, Psycho 720 -> 920 (two fronts; not pins).
  x1 seeds 1-2: Easy sensible 2/2 (433, 366), strategies 2 and 3 2/2 whole; Medium sensible 2/2 (526, 541), strategies
  2 and 3 2/2; Hard strategy2 1/2 (800), sensible 0/2 (w12, w13); Psycho strategy4 2/2 (671, 769), strategies 1 and 2
  1/2, sensible 0/2 (`pressure_r88l_fl_a` E/M at the old H/P money, `_fl_b` H/P at 400/920; `_fl_c` Psycho at 860: 1 of
  12). Picks not yet written to `skilled_picks.txt`.
- **Crysium Vein (C1_06):** relayout attempt 0. Start money Medium 180 -> shared rule (-1), Hard 250 -> 420, Psycho
  610 -> 800. `_cv_a` (old money, scalar 0.79): Easy sensible 2/2, strategy1 2/2. `_cv_b` (new money, 0.79): Medium
  sensible 0/2 (w18), strategy1 2/2; Hard strategy3 2/2; Psycho strategy2 2/2 (886, 883). Scalar 0.79 -> 0.72 being
  measured for Medium's sensible rung (`_cv_c`); if it stays, re-measure E/H/P.
- **Quartz Flats (C1_05), Glass Meadows (C1_02):** one-road forward maps, relayout attempt 0 both; `LayoutChecks.
  SecondLineEnough` 16 (a one-road map's kill zone is 80-115 cells; a quarter of it would be a second front).
  Quartz plans searched, batch `_qf_a` running; Glass Meadows search running.
- Still to do: picks lines, start money for C1_05/C1_02 if the bars ask, stills of the four levels
  (`r88l_stills.sh` with VIEWS), full test pass (`r88i_tests.sh` default list + Round88jTests Round88kTests
  Round88lTests WaveFormulaTests RearNestTests), docs sections, copy back.
- The arena copies of C1_02/04/05/06 were rebuilt by the relayouts (Arena_Bog/Ruins/Ice/Lava): their boss fights
  were not re-run.

## State at the third note
- Fault Line was laid out once more (first leg back on row 19: the ruin gate of Arena_Ruins needs the rows north of
  it; with the leg on row 20 the arena failed its validator). All ten level assets validate with 0 errors.
- **Two-seed readings flip.** Fault Line at scalar 1.04: Medium sensible 2/2 (551, 547), Psycho strategy 4 1/2; at 0.96
  (easier waves): Medium sensible 0/2 (w16), Psycho 0/12. Crysium at 0.72: Hard 380 -> strategy 1 1/2, Hard 420 -> 0/8.
  Outcomes are decided in the last waves, all or nothing; two seeds cannot tune a cell finely. Ship the measured state
  that meets the bars and say so.
- Settled: Quartz Flats scalar 0.82, Psycho 740 (strategy 2 2/2, strategies 1 and 4 1/2; 660: 0 of 12; 820: 7 of 10);
  Glass Meadows Medium/Hard 220, Psycho 800 (strategy 3 2/2; pin line updated: it was the curator's, not Remco's).
- Running: `_cv_f` (Crysium Hard 460, Psycho 900 at 0.72), then `_fl_f` (Fault Line Hard 460 at scalar 1.04).
- Tests after the fixes: default list 431 of 433 + (`Round88hTests` pins, `Round88bWaveTests` split factor fixed, both
  pass now); `Round88jTests`, `Round88kTests`, `Round88lTests`, `WaveFormulaTests`, `RearNestTests`, `LeakModelTests`,
  `RouteKillTests` pass.

## FINAL STATE (end of the agent's run, 2026-11-25)
- Everything is in the stage and consistent: compile clean, validator 0 errors on all ten level assets, tests as in
  `r88l_status_section.md` ("Checks"). **NOT copied back: the open editor was in Play Mode at every check, the last one
  at the end of the run.** One step is left: `cd C:\Users\remco\TowerDefenseWorkers\stage && bash Tools/PlayTest/stage.sh back`
  once `unity command editor_status` of the open project says playMode "stopped"; then refresh the open editor and
  read its console. Do not run `stage.sh make` before that: it would overwrite the stage with the project.
- Final tuning: scalars C1_04 1.04, C1_05 0.82, C1_06 0.79 (C1_02 0.88, C1_03 0.7 unchanged); start money in
  `r88e_start_money_arg.txt` (C1_02 -/220/220/800, C1_04 208/260/520/920, C1_05 -/280/240/740, C1_06 -/360/420/800);
  picks in `skilled_picks.txt` (one-multiple readings for C1_02/04/05/06).
- The full text for Docs is `r88l_status_section.md` and `r88l_level_guide_section.md` (both in the stage's
  Tools/PlayTest until the copy back).
- The stage's editor was stopped; no worker clone is running.
