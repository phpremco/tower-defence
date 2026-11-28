<!-- Round 88l: this text belongs at the end of Docs/STATUS.md (after the round 88k section, which is still in
     Tools/PlayTest/r88k_status_section.md). The agent may not write Docs/. The replacement of LEVEL_GUIDE's forward-defence
     section is Tools/PlayTest/r88l_level_guide_section.md; the lines for COMMANDS are at the bottom. -->

## Round 88l: a real second line on Shard Ridge, Psycho there, forward defence on four more levels (2026-11-25)

Not committed. Remco played round 88k's Shard Ridge on Hard: "This was pretty good. When all gates fall you can't do much
anymore there, because from the plaza they go straight right, and you need one of the four spots for air defence
anyway; if a lot more comes you can't do much. Otherwise good." All work in the stage. Remco's save was never touched.
Landing Site (C1_01) was not touched. The numbers of every table below are bot runs at health x1 on seeds 1 and 2
(`Tools/PlayTest/pressure_r88l_*_records.txt`, read with `r88k_table.py`); no ladder of multiples was played, so the
level ladder (`level_ladder.py`) and the picks' break-evens were NOT re-read and the calibration is NOT re-stamped.

### 1. Shard Ridge: the second line

- The pocket west of the plaza is eight cells (23..26, 8..9) and a **block of nine cells (33..35, 7..9) lies south of the
  stretch from the plaza to the base**, with the two spots north of the road: eleven second-line cells reach that
  stretch (were four), so two can be sky guns and nine ground guns remain. South of the road on purpose: a gun north of
  it would also reach the middle leg before its gates (the old block between the legs).
- 19 second-line cells against the smallest kill zone of 39 (the south track's): **49 %, inside the guideline** (25 to
  50 %). The relayout drew attempt 2 again: plateau, nest, air routes and gates did not move; the ore is at (32,4)
  (27,5) (19,6).
- **Second-line ground reads as build ground.** The cells are level data now (`LevelDefinition.SecondLineCells`) and
  the painter draws each as a foundation plate with a lit frame (`TerrainPainter.ShadePlate`, `VisualTheme.
  FoundationColor` / `FoundationBlend` / `FoundationGlow`). Stills `Logs/r88l/approach.png` and `map.png` (stage, game
  camera, looked at zoomed in): the pocket is a 4 x 2 grid and the block a 3 x 3 grid of cyan-lit frames, the two
  north spots a lit pair; they are the brightest ground marks on the map and read from the whole-map view. The faces of
  the plates stay dark (the ground shader darkens the albedo): the frames carry the reading. First try (albedo only)
  was invisible in the game though plain in the baked picture.
- No base gun was added.

### 2. Shard Ridge: re-check and Psycho

| Difficulty | start | sensible | skilled (the pick) | others |
| --- | --- | --- | --- | --- |
| Easy | 192 | 2/2, base 700 / 700 | strategy 3: 2/2, 700 / 700 | - |
| Medium | 240 | 2/2, 685 / 671 | strategy 3: 2/2, 692 / 667 | strategies 1 and 2 also 2/2 |
| Hard | 400 (pin) | 1/2, 692; lost w16 | strategy 4: 1/2, 700; lost w16 | - |
| Psycho | 920 (pin) | 0/2 (w15, w16) | **strategy 1: 1/2, base 800; lost w16** | strategy 2 also 1/2 (800) |

- Easy to Hard are run for run what round 88k measured: the bots do not build in the second line (they put one
  emergency gun at the base when walkers already bite it and the purse allows), so no bot number shows what the new
  block is worth. Medium and Hard are where they were.
- **Why Psycho was lost** (trace, "boss +Ns" lines): the base is whole until the last wave. The last Brood Mother (2455
  health + 1228 armour) walks through the three gates in about 100 s with her health untouched: the guns aim at the
  creature nearest its goal (round 88f), her brood runs ahead of her, and a defence of 250 to 400 damage a second only
  just keeps up with the brood. About 100 Skitters then swamp the base. The bots earn 1250 coins in 15 waves on Psycho
  (start 920), spend 550 to 820 of it on gate repairs, and lose 4 to 7 guns to wear. It is a cliff: with every creature
  at x0.9 strategies 1 and 2 win both seeds with the base whole, at x1 none.
- **What changed:** (a) Shard Ridge has no Psycho-only Brood Mother in wave 6 any more (level data; three bosses on a
  map where a breach is the level; with her 0 of 12 at x0.9 in round 88k, without her 9 of 12); (b) **a split map's
  boss walks in with `BalanceRules.SplitFrontBoss` per difficulty: 1, 1, 1, 0.85** (the formula bar only; the floor
  "tougher than every walker before it" stays; in the input hash). Only Psycho moves; Easy to Hard keep their bars.
- Tried and taken out: a Psycho number of its own for the walkers (`SplitFrontWalkers` 0.52: 1 win of 12; 0.5: 0 of 12).
  The walkers are not what breaks Psycho.
- `skilled_picks.txt`: Psycho strategy 1, 1/2 (a one-multiple reading, see the comment there).

### 3. The other levels (forward defence; Landing Site untouched)

Layout numbers (`r88l_numbers.cs`: gates as shares of their own road, kill zone = build cells within 4 cells of the
group's gates, second line = pocket + block + spots):

| Level | roads | gates | kill zone | second line | merge |
| --- | --- | --- | --- | --- | --- |
| Shard Ridge C1_03 | 108 + 48 | 52 / 57 / 63 %; 38 / 50 % | 53; 38 | 19 (49 % of the smaller zone by the checks' count) | 91 %, 10 cells before the base |
| Fault Line C1_04 | 104 + 47 | 51 / 57 / 73 %; 36 / 49 % | 60; 33 | 15 (44 %) | 91 %, 9 cells |
| Crysium Vein C1_06 | 114 + 50 | 50 / 55 / 61 %; 36 / 48 % | 61; 38 | 19 (49 %) | 91 %, 10 cells |
| Quartz Flats C1_05 | 113 | 44 / 50 / 61 / 66 % | 77 | 19 (25 %) | one road |
| Glass Meadows C1_02 | 95 | 36 / 56 / 62 / 71 % | 105 | 19 (18 %; see `SecondLineEnough`) | one road |

- **Fault Line.** Gates were at 10 % (a decoy) and three on the last leg before the base. Now the north road's front is
  **the bend**: two gates on the middle leg and one just past the turn on the last leg, the ground inside the bend sees
  all three; the south track has two gates of its own and joins nine cells before the base. The last leg moved two
  rows north (so the track's gates keep open ground on their north side; the first leg stays on row 19 because the
  ruin gate of the arena that borrows this map stands north of it). The three rifts are authored
  (`ForwardDefenceSpec.Nests`): one east of the first turn, two between the middle and the last leg where they always
  lay, now inside the closed ground; the closed ground south of the last leg is rift (`ApproachFlats = "Stone"`).
  Waves: `SplitFronts`; the scalar stays 1.04. Start money: Hard 240 -> 520, Psycho 720 -> 920 (two fronts, two
  openings, and Hard's first raid comes in wave 3; neither was a pin).
- **Crysium Vein.** The fork joined at 70 % and three gates stood on the shared last leg, one at 12 %. Now the south
  track runs on and joins at the plaza ten cells before the base; three gates on the middle leg, two on the track;
  the last leg moved two rows north. `ApproachFlats = "Water"`. Waves: `SplitFronts`; the scalar stays 0.79 (0.72 and
  0.75 were tried, see "Two seeds flip"). Start money: Medium 180 -> 360, Hard 250 -> 420, Psycho 610 -> 800.
- **Quartz Flats** (one road). Gates were at 13 %, 50 %, 87 %, 94 %. Now two on the third column and two on the fourth
  (44 to 66 %), the ground between those columns is the kill zone. The rifts are authored so their numbers keep their
  meaning: the front rift west of the first column, the rear rift between the gate columns behind the first gate.
  Scalar 0.9 -> 0.82. Start money: Medium 280 stays (Remco's pin, from the old map: see open items), Psycho 660 -> 740.
- **Glass Meadows** (one road). Gates were at 11 %, 45 %, 82 %, 91 %. Now one on the second column, two on the third
  and one just past its turn (36 to 71 %); the block between the second and third column is the kill zone and holds
  the meadow's rift behind the first gate. Start money: Medium and Hard 130 -> the shared rule's 220, Psycho 660 -> 800 (the curator's own pin of 2026-11-24,
  re-dated in `start_money_pins.txt`).
- **A one-road map's second line.** Its one gate group has a kill zone of 77 to 105 build cells; a quarter of that
  would be a second front. `LayoutChecks.SecondLineEnough` = 16: a second line of sixteen cells is enough whatever the
  zone (the upper bound, half of the smallest zone, stays).
- The arena copies that borrow these maps were rebuilt with them (Arena_Bog, Arena_Ruins, Arena_Ice, Arena_Lava);
  all validate, their boss fights were not re-run.

### Where the four levels stand (x1, seeds 1 and 2; wins/seeds, base left of each win, wave of each loss)

| Level | scalar | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- | --- |
| Glass Meadows | 0.88 | rule: sensible 2/2 (700, 700); strategy 2 2/2 | 220: **sensible 2/2 (700, 700)**; strategies 0/6 (w12) | 220: sensible 2/2 (700, 700); **strategies 1 and 2 1/2 (700)** | 800: **strategy 3 2/2 (800, 800)**; sensible 0/2 (w12, w11) |
| Fault Line | 1.04 | 208: sensible 2/2 (107, 204); strategy 3 2/2 (700, 700) | 260: **sensible 2/2 (551, 547)**; strategy 1 2/2 (223, 507) | 520: **strategies 1 and 3 2/2** (800 / 718; 800 / 800); sensible 0/2 (w11) | 920: **strategy 4 1/2 (800)**; sensible 0/2 (w13, w15) |
| Quartz Flats | 0.82 | 224: every rung 2/2, base whole (measured at 0.9) | 280 (pin): **sensible 2/2 (700, 700)**; strategy 2 2/2 | 240: sensible 2/2 (568, 282); **strategy 4 1/2 (508)** | 740: **strategy 2 2/2 (673, 533)**, strategies 1 and 4 1/2; sensible 0/2 (w14) |
| Crysium Vein | 0.79 | rule: sensible 2/2 (700, 700); strategy 1 2/2 | 360: **sensible 2/2 (700, 700)**; strategy 3 2/2 | 420: **strategy 3 2/2 (800, 800)**; sensible 0/2 (w17, w16) | 800: **strategy 2 2/2 (886, 883)**; sensible 0/2 (w16, w15) |

- Every bar is met on every level as measured: Medium sensible 2/2, Hard skilled at least 1/2, Psycho skilled at
  least 1/2. Records: Glass Meadows `_gm_a` (Easy), `_gm_b` (Medium, Hard), `_gm_c` (Psycho); Fault Line `_fl_d` (Easy,
  Medium, Psycho), `_fl_g` (Hard); Quartz Flats `_qf_a` (Easy, at scalar 0.9), `_qf_b` (Medium, Hard), `_qf_d` (Psycho);
  Crysium Vein `_cv_a` (Easy), `_cv_h` (Medium), `_cv_b` (Hard, Psycho; measured with Medium still at 300, which those
  cells do not read).
- **Two seeds flip: read these tables as "can be won", not as a ladder.** Outcomes are decided in the last waves, all
  or nothing. Fault Line with EASIER waves (scalar 0.96) lost Medium on the sensible rung on both seeds (w16) and all
  of Psycho, where 1.04 holds Medium 2/2. Crysium Vein at scalar 0.72 held Medium with the sensible rung but won no
  Psycho run at 720, 800 or 900 start money (0 of 24), and Hard once each at 380 and 460 and never at 420; at 0.79
  Hard and Psycho are 2/2. A likely reason, not shown: the adaptive strategies buy to the pressure they see, so softer
  walkers leave them a thinner defence for the boss waves, which the scalar does not move. Until that is looked into,
  do not use a level's scalar against a boss-wave loss; start money moved every cell it was tried on.
- **Start money as it stands** (Medium / Hard / Psycho): Landing Site 200 / 200 / 600; Glass Meadows 220 / 220 / 800;
  Shard Ridge 240 / 400 / 920; Fault Line 260 / 520 / 920; Quartz Flats 280 / 240 / 740; Crysium Vein 360 / 420 / 800.
  Easy is the shared rule's sum but for the pins (Landing Site 160, Shard Ridge 192, Fault Line 208). Not monotone on
  Hard and Psycho: the one-road Quartz Flats needs far less than the two-front maps beside it. `level_ladder.py` was
  not run (it needs three seeds on six multiples a cell).
- Easy on Fault Line is won by the sensible rung with a dented base (107 and 204 of 700; the strategies keep it
  whole): its raids and bats reach the base whatever the gates do. Its Easy start money (208) is the curator's pin.


### Rules that changed (all in the stage; general unless said)

- `BalanceRules.SplitFrontBoss` { 1, 1, 1, 0.85 } and `WaveSolver.BossMultiple(..., share)`: split maps only.
- `LayoutChecks.SecondLineEnough` 16 (lower bound of the second line: the smaller of a quarter of the zone and 16).
- `ForwardDefenceSpec.Nests` (authored nests, may lie in closed ground), `ForwardDefenceSpec.ApproachFlats` (the liquid
  of the closed ground south of the base's road; "Sand" as before on Shard Ridge).
- `RoadGenerator.PickSecondLine`: a cell under two rectangles or under an emergency spot counts once.
- `LevelDefinition.SecondLineCells` + the foundation plates (`TerrainPainter`, `VisualTheme`); in the bake hash only
  for a level that has such cells.
- Level data: the specs of C1_02 to C1_06 (`LevelSpecs.Crystal`), `wave_tuning.txt` (C1_05 0.82, C1_06 0.72),
  `r88e_start_money_arg.txt` and the level assets' start money, Shard Ridge's boss list.
- No bot change (bot stamp 4 as before; the data stamp moved).

### Checks

- Compile clean in the stage (the known CS0618 warning in `BalanceProbeTests`).
- Validator: all ten level assets 0 errors (`dump_map.cs`), the four arena copies included. Fault Line was laid out a
  third time for that: with its first leg on row 20 the ruin gate of Arena_Ruins had no ground north of the road
  (`Round65Tests`, `Round88aTests` failed on it); the leg is back on row 19.
- EditMode on the stage's editor (`r88i_tests.sh`): the 49 level and map classes **432 of 433** (1 skipped, in `Round66Tests`); `Round88jTests` 8, `Round88kTests` 3, `Round88lTests` 7, `WaveFormulaTests` 11, `RearNestTests`, `LeakModelTests`, `RouteKillTests`, `Round88bWaveTests` 4 and `CombatRulesTests` together **76 of 77**: the one failure is `CombatRulesTests.NoRowWithoutTheCounter_OutlastsItsWindow_AsPlayed`, the stale grace gate known red since round 88d.
- New `Round88lTests` (7): every forward spec passes the layout checks and Landing Site has none; the second line
  covers the stretch to the base with room for sky guns; Shard Ridge's block does not reach the road before the gates;
  a cell under a rectangle and a spot counts once; the written levels carry their second line as build ground and the
  theme marks it; a split map's boss walks in with its difficulty's share and its floor stays; authored nests come
  first. Changed: `Round88iTests` and `Round88jTests` (forward levels are no longer Shard Ridge alone),
  `WaveFormulaTests` (the boss share; the last boss of a split map is read as the boss of a whole defence),
  `Round88bWaveTests` (the split factor on Fault Line's rush between raids). `start_money_pins.txt`: the Glass Meadows
  Psycho line (the curator's) is 800 now, so `Round88hTests` holds.
- Stills (stage, game camera, looked at zoomed in), `Logs/r88l/`: Shard Ridge `map`, `approach`; Fault Line `fl_map`,
  `fl_stretch`; Crysium Vein `cv_stretch`; Quartz Flats `qf_stretch`; Glass Meadows `gm_stretch` (the `*_map` stills of
  the last three and `fl_bend` were taken and not looked at). On each the second line is a grid of cyan-lit frames (a
  3 x 3 block on the stretch, a pocket of 2 x 2 or 2 x 4, a lit pair across the road) in dark closed ground. Fault
  Line's whole map shows the two gates on the middle leg, the one past the bend and the two on the south track, and
  its rifts glow orange between the middle and the last leg; a rock cluster of its rift flats stands right against
  the pocket's south-east corner: it does not cover a plate but crowds it.
- The full suite and every PlayMode test were not run.

### Open items, in order

1. **Nothing was copied back: Remco was in Play Mode for the whole round.** Run `bash Tools/PlayTest/stage.sh back` from
   the stage once the open editor is stopped (it refuses otherwise), let the open editor import, and check its console.
2. **A picks batch on the ladder of multiples and a re-stamp** (`skilled_picks.py`, `r88b_restamp.sh`): the picks of
   five levels are one-multiple readings, the input hash moved (rules, five maps, start money, scalars), the level
   ladder and the closed loop were not read. The calibration has been stale in fact since round 88f.
3. **More seeds before any fine tuning.** Two seeds flip (see above). Hard on Fault Line (520: two strategies 2/2 whole,
   the sensible rung 0/2) and Psycho on Quartz Flats (740) are the cells most likely a step too soft or too hard.
4. **The bots do not play the second line**, so no number here says what the new blocks are worth; only Remco's play
   does. A bot that falls back (sells or builds behind a broken front) is the next bot change, in a batch of its own.
5. **Quartz Flats Medium 280 is Remco's pin from the old map** ("ok, kinda hard"). It was kept and the sensible rung
   holds it 2/2 with the base whole on the new map at scalar 0.82: likely softer than what he pinned. Ask him after he
   has played it.
6. **Arena copies** (Arena_Bog, Arena_Ruins, Arena_Ice, Arena_Lava) carry the new maps; the continent boss fights and
   their PlayMode tests were not re-run.
7. **Glass Meadows Medium, skilled rung 0/2** (all three strategies lose the last wave, the Brood Mother) while the
   sensible rung holds with the base whole: the searched strategies of that cell lose where the simpler bot wins.
8. `Docs/`: apply this section, `r88l_level_guide_section.md`, and the still pending 88j / 88k sections.

### Files

- New code: `Tests/EditMode/Round88lTests.cs`.
- Changed code: `Balance/` BalanceRules (`SplitFrontBoss`), InputHash, WaveSolver (`BossMultiple` share);
  `Balance/Layout/` ForwardDefenceSpec (`Nests`, `ApproachFlats`), LayoutChecks (`SecondLineEnough`), RoadGenerator
  (authored nests, flats kind, second-line cells once); `Editor/` LevelSpecs.Crystal (C1_02 to C1_06),
  ProjectGenerator.Templates (`_secondLineCells`), ProjectGenerator.Terrain (bake hash); `Levels/` LevelDefinition
  (`SecondLineCells`), TerrainPainter (`ShadePlate`), VisualTheme (foundation look); tests Round88iTests,
  Round88jTests, Round88bWaveTests, WaveFormulaTests.
- Changed data: `Level_C1_02` to `Level_C1_06` (maps, start money, second-line cells), their terrain pictures,
  `Waves_C1_02` to `Waves_C1_06`, the arena copies `Arena_Bog`, `Arena_Ruins`, `Arena_Ice`, `Arena_Lava` and their
  pictures. `TerrainPainter.cs` changed: the next full generator run bakes every level's ground again.
- Tools: `wave_tuning.txt`, `r88e_start_money_arg.txt`, `start_money_pins.txt`, `skilled_picks.txt`, `Plans/Level_C1_02_*`,
  `_04_*`, `_05_*`, `_06_*` (new searches), `plans_summary.txt`; new `r88l_batch.sh`, `r88l_search.sh`, `r88l_stills.sh`,
  `r88l_look.sh`, `r88l_picks.py`, `r88l_numbers.cs`, `r88l_paths.cs`, `r88l_handover.md`, `r88l_status_section.md`,
  `r88l_level_guide_section.md`, `pressure_r88l_*` (records and reports).
- **Obsolete in the project after the copy back, not deleted (the copy back never deletes):** every
  `Tools/PlayTest/Plans/Level_C1_02_*`, `Level_C1_04_*`, `Level_C1_05_*`, `Level_C1_06_*` strategy file that the stage
  no longer has (the old maps' strategies; compare the two `Plans` folders), plus the ones listed in rounds 88j and
  88k. Intermediate records of this round, not cited above: `pressure_r88l_a`, `_x1` to `_x5`, `_trace`, `_trace2`,
  `_fl_a`, `_fl_b`, `_fl_c`, `_fl_e`, `_fl_f`, `_cv_c` to `_cv_g`, `_qf_c`.

### For Remco to play

1. **Shard Ridge on Hard again** (400): does the block south of the plaza-to-base stretch give a breach a chance,
   and can he see at a glance where the second line is?
2. **Fault Line on Medium** (260), the first of the newly rebuilt levels: the bend on the north road, two gates on the
   south track, rifts between the roads. Then Fault Line on Hard (520).
3. Then Crysium Vein Medium (360), Quartz Flats Medium (280, his pin) and Glass Meadows Medium (220); Psycho on Shard
   Ridge (920) last.

---

## For Docs/COMMANDS.md: "Round 88l: one level's bot batch on two clones, the plan search without the hang, stills at any view"

- **A level's bot batch while Remco plays (two clones, BelowNormal):** from the stage,
  `bash Tools/PlayTest/r88l_batch.sh <node> <LevelKey> <name> [multiples] [difficulties] [policies]`, e.g.
  `r88l_batch.sh 3 C1_04 r88l_fl_d` (every searched strategy of the level and the sensible rung, seeds 1 and 2, x1) or
  `r88l_batch.sh 2 C1_03 r88l_x 1 3 "strategy1 sensible"`. Records `pressure_<name>_records.txt`, the table is printed.
  `PR_KEEPTRACE=1 R88L_SEEDS=1` with one policy a clone keeps the traces (`../w1/Logs/probe_trace.txt`).
- **The plan search of one node with the hang handled:** `bash Tools/PlayTest/r88l_search.sh <node> <LevelKey>` (deletes
  the level's old plans, waits for `plans_summary.txt`, stops the stage's editor and the test client, starts the editor
  again with graphics). About five minutes; clones may run meanwhile.
- **Stills at any view:** `OUT=Logs/r88l VIEWS="fl_map:20:11:1 fl_stretch:32:9:2.2" bash Tools/PlayTest/r88l_stills.sh
  <node> 2` (name:cellx:celly:zoom). Works with two clones running.
- **A ground look after a painter or theme change:** `bash Tools/PlayTest/r88l_look.sh C1_03 2` (restarts the stage's
  editor so a changed `VisualTheme` default is read, bakes that level's ground, takes round 88i's stills).
- **Numbers of the rules for every level:** `stage.sh cmd eval_file --file Tools/PlayTest/r88l_numbers.cs` (gates as
  shares, kill zones, junction, second line) and `r88l_paths.cs` (roads as corner cells, gates, nests).
- **Compile before a batch.** The clones sync the stage as it is: a test file that does not compile gives "result
  missing, 0 runs" in ten seconds.
- **The waves-as-text script prints the level named in `r88i_probe_arg.txt`**: set it back after probing another level.
