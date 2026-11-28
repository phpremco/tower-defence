<!-- Round 88j: this text belongs at the end of Docs/STATUS.md. The agent could not write Docs/ itself (the edits were
     refused), so it is kept here; Docs/LEVEL_GUIDE.md likewise takes Tools/PlayTest/r88j_level_guide_section.md. -->

## Round 88j: defence in depth on Shard Ridge, a gate holds a boss, the model holds two fronts (2026-11-24/25) – HANDOVER

Not committed. Remco played round 88i's Shard Ridge: "not doable; I can't build in that whole strip; once they are through
the gates I can do nothing; gate-wise it feels better; that energy ball breaks all gates in no time". All work in the stage,
copied back with `stage.sh back` (open editor stopped). Remco's save was never touched. **Shard Ridge is NOT yet at a doable
verdict on Medium and Psycho; tasks 4 (final tuning) and 6 (other levels) are open. Read "Where it stands" first.**

### What was built

1. **A second line** (`ForwardDefenceSpec.SecondLine`, `RoadLayout.SecondLine`, `RoadGenerator.PickSecondLine`): a pocket of
   ten build cells (22..26, 8..9) south of the last leg, just before the plaza where the roads meet, out of reach of the
   gates' leg, plus the four spots before the base. 14 cells against kill zones of 57 (long road, three gates) and 39 (south
   track, two gates): 36 % of the smaller. Scattered rock never lands on a second-line cell. Forward gates, late merge
   (91 %), approach share (18 %, 19 cells) and the cleared ground are as in round 88i. The relayout drew attempt 2: the
   plateau now lies at (28..32, 16..18), ore at (33,4) (27,5) (19,6). 324 build cells, 132 cleared.
2. **Cleared ground reads as closed** (`TerrainPainter.ShadeCleared`, `VisualTheme.ClearedTint` / `ClearedDarkening` /
   `ClearedCracks`): dark cracked ground with the theme's glow in the cracks and a lit rim where it meets build ground; a
   level with cleared cells draws its build pads plainly. No round rock patches on cleared cells any more. Other levels'
   bakes are unchanged until they are baked again (they have no cleared cells; the pad constants they use did not move).
3. **A gate takes half a level boss's bite** (`BalanceRules.BossGateShare` 0.5; `Enemy` gate bite share set by
   `EnemySpawner` for `EscortRule.Binds` bosses; the model: `WaveLoad` boss gate strike, `Leak` gate fights; in the input
   hash). Why the Core Wisp broke the group: its own bite was 33 a second on Hard (a 500 gate in 15 s, 11 s on Psycho),
   three gates six cells apart are 45 s plus 13 s of walking, and its brood are Wisps, the hardest biters per health in the
   game (11.7 a second each; Skitter 2.7, Cragback 8.9). Every level boss alone against a three-gate group on Hard, before
   and after: Core Wisp 58 -> 103 s, Brood Mother 65 -> 108 s, Pack Alpha 43 -> 77 s, Roller King 43 -> 73 s, Slime Monarch
   61 -> 95 s, Acid Empress 45 -> 70 s, Crystal Warlord 47 -> 71 s (gates x 500 / bite, plus 12 cells of walk; paper, not
   played). Continent bosses keep their own gate powers. The Wisp's own bite was left alone (its identity: "low health,
   high damage, stopped by gates").
4. **The model, the search and the bots hold more than one front** (`LevelGeometry.Fronts` / `SetFronts` / `FrontScore` /
   `FrontWeights` / woven `Rank`; `BalanceLedger.Geometry` writes the fronts; `FrontLedger` the worst front's pressure;
   `Leak.ResolveFronts` and `SiegeState.FrontGate` / `FrontRest` the siege per front; `RouteKill` the leak per front;
   `StrategyExecutor` pressure per front and a candidate spot per front; `PlanEvaluator` line pressure and repairs; play
   bot: `RankFronts`, the first gates of every front mended, fallback on the own road, the sensible rung's
   `OpenEveryFront`). A map is split when no gate stands on the shared stretch and every road has a gate of its own;
   only Shard Ridge is. **Single-front check:** the search on Fault Line (two roads, one defence gate), old code against new:
   Easy, Medium and Hard lines identical; Psycho 3* base 799 margin 0.86 -> 3* base 800 margin 0.94 and the naive plan
   holds, which is the boss's halved bite on gates (structure multiplier 1.4 there). Not isolated with the share at 1.
   Known simplifications: a second-line gun counts in full for each front's walk in the route model; the spotless ledger
   (the play bot's pooled pressure, `Ledger.PressureOf`) still uses the 0.7 rule and does not know fronts; the hero and the
   gate gun stand on the first front only; front shares are equal (the waves split half and half).
5. **Waves for two fronts.** `WaveScriptSpec.SplitFronts` (C1_03): every wave comes down both roads (was: most waves one
   road, in turns, so each front had to hold whole waves alone). `WaveSolver.Solve`: on a split map the two-front rule
   (`FrontEfficiency` 0.7) comes off the walkers; raids and bosses keep the formula (a boss at 0.7 broke
   `WaveFormulaTests.TheLastBoss_GrowsWithTheLevel`, so it was taken back). Only `Waves_C1_03.asset` changed.
6. **Start money:** Shard Ridge Medium 140 -> the shared rule's **240** (two fronts need two openings; at 140 every paper
   plan left a front open on wave 1). Easy 192, Hard 400 (pin), Psycho 920 (pin) unchanged.
7. **Checks and guidelines:** `LayoutChecks.CheckForward` (kill zone at least 20 cells, second line 25 to 50 % of the
   smallest zone, base ring 4, no second-line cell in a gate's kill zone), `Round88jTests` (8), the guide text in
   `Tools/PlayTest/r88j_level_guide_section.md`.

### Where it stands (bots; x1, seeds 1 and 2; `pressure_r88j_a_records.txt`, `pressure_r88j_b_records.txt`)

| Batch | State | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- | --- |
| a | split waves, walkers full size, Medium 140, sensible not front-aware | strategy 1 won 2/2 (base whole); sensible lost w5 | all lost w13-16; sensible w5 | strategy lost w16; sensible w8 | lost w13-16; sensible w11 |
| b | walkers x0.7, **bosses x0.7 too**, Medium 240, sensible opens every front | **sensible won 2/2, base whole**; strategies lost w14-16 | all lost at w16 (sensible: 92 / 274 / 312 base damage on waves 14 / 15 / 16) | **sensible won 2/2, base whole**; strategies lost w16 | sensible lost w12, w14; strategies w16 |

- **The data delivered is batch b's with the bosses back at full size: it was not measured.** Expect the last wave to be
  harder than batch b shows.
- Every strategy run holds the base whole up to wave 15 and loses all of it in wave 16 (the Brood Mother's wave, down
  both roads). The sensible rung kills her on Easy and Hard. Not looked into: whether the strategies lack guns against
  plating at the gates, or whether her wave on the south track walks past two gates with no hero.
- `skilled_picks.txt`: the four Shard Ridge lines name strategy 1 of the new search with "0/2" (valid files, not a picks
  batch). `Plans/Level_C1_03_*`: the new search's (Easy 5, Medium 3, Hard 5, Psycho 5); the `.txt` descriptions were
  written with bosses at 0.7.

### Next steps, in order

1. Measure the delivered state (same batch as b: units in COMMANDS, "Round 88j"). If Medium still falls on wave 16: look at
   one trace of the last wave (`PR_KEEPTRACE=1`), then use the levers in this order: the level's scalar
   (`wave_tuning.txt` C1_03 0.76, floor 0.7), `BossGateShare`, the Brood Mother's road (a boss on a split map walks the
   main road only by default: check `BossSpec.Routes`), start money (Medium 240 is the shared rule; Psycho 920 and Hard 400
   are pins).
2. A picks batch for Shard Ridge once a strategy wins, then re-stamp (`r88b_restamp.sh r88j`: the input hash moved with
   the rules, the map and the start money; calibration is stale in fact since round 88f).
3. Task 6, the other levels against the guide (paper audit from the maps, nothing rebuilt):
   - **Landing Site (C1_01):** one road; a gate at 13 % (decoy), two gates on the last leg 15 and 8 cells before the base:
     one block between the last two legs dominates, no second line needed because the block is the last line. Rebuild:
     gates to 45-65 % in a group, approach closed with a pocket. Remco calls this level fine as it plays: ask first.
   - **Glass Meadows (C1_02):** gate at about 10 % (decoy), one mid-road, two in the last 15 %. Same verdict.
   - **Fault Line (C1_04):** the north road has an early gate, the south road none, three gates on the shared last leg:
     the block at the junction dominates (the round 88h complaint in another shape). The best candidate for the next rebuild.
   - **Quartz Flats (C1_05):** gates at about 15 %, 40 %, 80 %, 93 %: two near the base, one decoy.
   - **Crysium Vein (C1_06):** a gate at 12 % of the north road, one mid-road, three on the shared last leg. As Fault Line.
4. `Docs/`: apply `r88j_level_guide_section.md` and this section; `Docs/LEVEL_GUIDE.md` lost the bullets of its
   "Forward defence (experimental)" section in a half-applied edit (the heading and the first paragraph are left).

### Checks

- Compile clean in the stage (the known CS0618 warning in `BalanceProbeTests`). Validator: `Level_C1_03` 0 errors.
- EditMode on the stage's editor: Round88jTests 8, Round88iTests 8, Round88hTests 8, Round88dTests 6, Round88gTests 23,
  WaveFormulaTests 11, WaveGrammarTests 34, LayoutTests 47, LevelTests 9, WorldContentTests 13, RouteKillTests 9,
  LeakModelTests 7, Round88bWaveTests 4, Round83Tests 6, Continent1ContentTests 11, BalanceLedgerTests 2: **206 of 206**.
  Changed tests: `Round88iTests` (the approach's open cells are the emergency spots and the pocket), `WaveFormulaTests`
  (a stored ground wave of a split map carries the front factor). The full suite was not run.
- Stills (stage, game camera, zoomed in): `Logs/r88j/map.png`, `approach.png`, `gates_long_road.png`, `gates_south.png`
  (in the stage copy). The cleared ground is a web of lit cracks round the last stretch; the pocket west of the plaza and
  the four spots before the base are smooth dark ground inside it, each with a pale outline. Busy but unmistakable; the
  crack glow (`ClearedCrackGlow` 1.6) could come down a little.

### Files

- New: `Balance/FrontLedger.cs`, `Tests/EditMode/Round88jTests.cs`, `Tools/PlayTest/r88j_zones.cs`,
  `r88j_level_guide_section.md`, `r88j_status_section.md`, `plans_summary_r88j.txt`, `pressure_r88j_a*`, `pressure_r88j_b*`.
- Changed code: `Balance/` BalanceRules, InputHash, Leak, LevelGeometry, PlanEvaluator, RouteKill, StrategyExecutor,
  WaveGrammar, WaveLoad, WaveScript, WaveSolver; `Balance/Layout/` ForwardDefenceSpec, LayoutChecks, RoadGenerator,
  RoadLayout; `Editor/` LevelSpecs.Crystal, ProjectGenerator.Templates; `Enemies/Enemy`; `Levels/` BalanceLedger,
  EnemySpawner, TerrainPainter, VisualTheme; tests BalanceProbeTests, Round88iTests, WaveFormulaTests.
- Changed data: `Level_C1_03.asset`, `Waves_C1_03.asset`, the two terrain pictures of C1_03; `Level_C1_01/02/04/05/06`
  only gained the empty `_clearedCells` line. Tools: `skilled_picks.txt`, `r88e_start_money_arg.txt`, `Plans/Level_C1_03_*`.
- **Obsolete in the project, not deleted (the stage cannot delete):** `Tools/PlayTest/Plans/Level_C1_03_2_strategy7.json`,
  `Level_C1_03_3_strategy7.json` (round 88i's hand strategies, old map), and from before this round
  `Level_C1_02_0_strategy6`, `Level_C1_02_2_strategy3/4`, `Level_C1_02_3_strategy3/4/5/6`, `Level_C1_06_0_strategy5/6`.

### Commands of the round (for Docs/COMMANDS.md)

- Map again: `bash Tools/PlayTest/r88i_relayout.sh C1_03`; numbers: `r88i_probe.cs`, `r88i_roads.cs`, `r88j_zones.cs`
  (all read `r88i_probe_arg.txt`); stills: `OUT=Logs/r88j bash Tools/PlayTest/r88i_stills.sh 2 2`.
- Waves of one rule change: `stage.sh run ApplyRound68.cs ApplyRound68.Run` (solves every level; compare
  `Assets/_Project/Data/Waves` with the project to see which moved).
- Search one level: `echo "levels=2" > Tools/PlayTest/probe_arg.txt`, `stage.sh cmd run_tests --mode EditMode --filter
  PlanSearchTests --timeout 900` (4 minutes; rewrites `Plans/Level_C1_03_*` and `plans_summary.txt`), then delete
  `probe_arg.txt`.
- The bot batch (3 clones, about 30 minutes): `PR_RECORDS=Tools/PlayTest/pressure_<name>_records.txt PR_MULTIPLES="1"
  PR_UNITS="2:<difficulty>:<strategy1|sensible|...>:<seed>,..." PR_WORKERS=3 bash Tools/PlayTest/pressure.sh "2" "0,1,2,3"`;
  read with `grep "^prun" <records> | awk -F'|' '{print $3"|"$4"|"$5"|"$7"|"$8"|"$10}'` (difficulty, rung, seed, outcome,
  wave, base left); field 21 is the base damage per wave.
- An old-code baseline: `TD_STAGE='C:\Users\remco\TowerDefenseWorkers\stageB' bash Tools/PlayTest/stage.sh make` from the
  project, start it the same way; **stop it by its process id**: `stage.sh stop` matches `stageB` as well as `stage`.
