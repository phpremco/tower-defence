<!-- Round 88k: this text belongs at the end of Docs/STATUS.md (after the round 88j section, which is still in
     Tools/PlayTest/r88j_status_section.md). The agent may not write Docs/. The parts for LEVEL_GUIDE, WAVE_GRAMMAR and
     COMMANDS are at the bottom. -->

## Round 88k: why Shard Ridge's last wave took the base, even fronts, a softer split map (2026-11-25)

Not committed. All work in the stage, copied back with `stage.sh back` (open editor stopped). The save was never touched.
No other level was rebuilt; only `Waves_C1_03.asset`, `Level_C1_03.asset` (scalar) and its two terrain pictures moved.

### What the measurements said

Delivered state of round 88j, x1, seeds 1 and 2 (`pressure_r88k_a_records.txt`): Easy sensible 2/2 (base whole), skilled
0/2 (w16); Medium both rungs 0/2 (w16); Hard sensible 2/2 (652, 700), skilled 0/2 (w16); Psycho 0/4 (w11 to w15).

**Why wave 16 took the base.** A trace line every ten seconds while a boss walks (`ProbeTrace.SampleBoss`, new) showed
three different things behind "lost in wave 16":

1. **The skilled rung's guns did not stand at the main gate group.** The search ranked spots on road in reach alone, so
   the main front's guns went into the bend at (31..33, 17) (three passes, no gate) and the gate group at x 8..20 had
   none. The Brood Mother reached gate 1 with armour left, stood there unshot ("shots" did not move for 160 s), her brood
   gathered at the gate (54 Skitters), and the three gates and the base went at once. A bot artefact, not the level.
2. **Behind a broken front nothing shoots.** The approach is closed ground and the base has no gun of its own without the
   permanent base weapon upgrade, and a base is besieged like a gate. A dozen Skitters and two Cragbacks that got
   through one front took 690 base health in 75 s while every gun stood idle at the gates (Medium, sensible rung; the bot's
   own emergency gun, `GuardBesiegedBase`, had no coins). So any wave a front cannot stop is the level: results are
   all or nothing, and seeds flip. This is the design of rounds 88i and 88j, not a bug.
3. **The heavies came in a lump on one front.** Clusters of a troop took turns on the two roads, clusters differ in size
   and a kind is filled more than once (tanks, then escort): Hard wave 16 sent 7 of 9 Cragbacks down the south track
   (two gates, no hero), Medium wave 13 three of three. A flank surprise adds to the south track on purpose (waves 7,
   9, 13).

Not the cause: start money (Medium at 300 and 340: 1 of 4, `pressure_r88k_m300/m340`), the level scalar alone (0.70:
sensible Medium 1/2, Hard 1/2, `pressure_r88k_s70`). On Hard and Psycho the creatures' health is not it either: at x0.8
the sensible rung still loses wave 16 on both seeds (`pressure_r88k_d`); there it is gates and bosses.

### What changed

1. **A front's ranking starts at its gate** (`LevelGeometry.QueueFirst`, split maps only): a spot that guards a front's
   queue ranks before every spot that does not. The plan search and the skilled rung now build at the gate groups.
2. **Every front meets its share of every kind** (`WaveComposer`: `FillContext.Dealt`, `ScatterAll`, `Shares`, `Deal`;
   scripts with `SplitFronts` only): loose bodies are dealt body by body to the road that has had the fewest of the
   kind, packs are dealt whole and first, and a tank-escort wave fills its escort before its tanks so the tanks go to the
   front the plated pack did not take. Hard wave 16: Cragbacks 2/7 -> 5/4; Psycho 7/4 -> 5/6; Medium wave 13 0/3 -> 1/2.
   Every other level's waves are byte for byte the same (checked after every solve).
3. **A walker of a split map walks in at 0.6** (`BalanceRules.SplitFrontWalkers`, in the input hash; round 88j used the
   model's `FrontEfficiency` 0.7 for it, which stays 0.7 for the model). Raids and bosses keep their size (the last boss
   still grows with the level).
4. **Level scalar 0.76 -> 0.70** (`wave_tuning.txt`, the floor).
5. **Crack glow of cleared ground is theme data** (`VisualTheme.ClearedCrackGlow` 0.85, was 1.6 in code): task 3 below.
6. Tried and taken out again: one gun in four in a second line (`LevelGeometry.SecondLine`, woven into both rankings).
   The paper model counts a second-line gun in full for both fronts, so the search stood nearly everything there and the
   fronts fell in wave 5 on Easy; the sensible rung lost Easy 0/2. See open items.

Start money is unchanged: Easy 192, Medium 240 (the shared rule), Hard 400 (pin), Psycho 920 (pin).

### Where it stands (x1 and x0.9, seeds 1 and 2; `pressure_r88k_e_records.txt`, read with `r88k_table.py`)

| Difficulty | sensible x1 | skilled = the pick, x1 | at x0.9 | wave of loss |
| --- | --- | --- | --- | --- |
| Easy | 2/2, base 700 / 700 | strategy 3: 2/2, 700 / 700 | both 2/2 | - |
| Medium | **2/2**, base 685 / 671 | strategy 3: 2/2, 692 / 667 (all three strategies 2/2) | both 2/2 | - |
| Hard | 1/2, base 692; lost w16 | strategy 4: 1/2, base 700; lost w16 | sensible 1/2, strategy 4 2/2 | 16 |
| Psycho | 0/2 (w15, w16) | **0/2 on all five strategies** (w11 to w16) | 0/12 | mostly 16 |

- Medium meets its bar. Hard is a step up: each rung wins one seed of two (the bar was "the skilled bot wins"; it wins
  one seed, both at x0.9). **Psycho does not meet its bar: no bot run won.** Seen in a trace: the Core Wisp of wave 10
  (2650 bar, 884 armour) walks through the three gates in about 25 s with its Wisp brood, is never killed by a defence
  of light guns and one Cannon, and reaches the base during wave 16. The bots do not mass anti-armour; a player told by
  Voss to bring Cannons may do better, but nothing measured shows Psycho can be won.
- `skilled_picks.txt`: Shard Ridge's four lines are a real picks batch now (two seeds, x0.9 and x1): Easy strategy 3,
  Medium strategy 3, Hard strategy 4, Psycho strategy 1 (a rung, not a winner).
- **Calibration not re-stamped** (`r88b_restamp.sh` fits on a clone, solves every level and rewrites the reports: not
  run this round). The input hash moved (`SplitFrontWalkers`, the waves, the scalar); it has been stale in fact since 88f.

### Task 3: the cleared ground

Stills in the stage (game camera, looked at zoomed in): `Logs/r88k/map.png`, `approach.png`, `gates_long_road.png`,
`gates_south.png`. The cleared ground is now near-black scree with a faint violet web of cracks instead of the lit
circuit board; the pocket west of the plaza and the four spots before the base are smooth ground inside it, each with its
pale outline, and they are what the eye finds first. At 0.45 the cracks vanished and cleared ground read like plain
build ground, so 0.85 it is. The value is the field's default: no theme asset was rewritten.
Pitfall: a new `VisualTheme` field keeps the value of its first compile in the loaded theme until the stage's editor
is restarted (a bake in between silently used 0.45); and never `Resources.UnloadAsset` a theme in the stage, the level
then fails to load in Play Mode ("no context" in the stills).

### Checks

- Compile clean in the stage (the known CS0618 in `BalanceProbeTests`). Validator: all six levels 0 errors (`dump_map.cs`).
- EditMode on the stage's editor, 20 classes: **252 of 253**. New `Round88kTests` (3: a front's ranking starts at its
  gate; every front meets its share of every kind; the crack glow is the theme's). Changed `WaveFormulaTests` (a split
  map's stored wave carries `SplitFrontWalkers`). The one failure is `CombatRulesTests.NoRowWithoutTheCounter_
  OutlastsItsWindow_AsPlayed`, the stale grace gate known red since round 88d (it reads records of other levels).
  The full suite was not run.

### Open items, in order

1. **Psycho.** Levers not yet used: `BossGateShare` (0.5; the Core Wisp's brood of Wisps is what takes the gates, the
   share only slows the boss itself), the Psycho-only Brood Mother of wave 6 (three bosses on a map where one breach
   ends the level), the escort worth on Psycho (0.75), start money (920 is Remco's pin). Read a trace first
   (`PR_KEEPTRACE=1`, the "boss +Ns" lines).
2. **A breach is the level.** Proposal for Remco, not built: on a forward-defence map the base carries one gun of its
   own from the start (the base turret the level already names, at weapon level 1), or the base takes a creature's
   bite once instead of being besieged. Either turns "one leak = lost" into a setback, which is what he asked for in
   round 88i. A second line the bots use needs the route model to stop counting a second-line gun for both fronts.
3. **Flank surprises on a split map** still put their creatures on the south track alone (waves 7, 9, 13): the front
   with two gates and no hero gets two thirds of those waves. In turns per front, or none on a split map?
4. The plan search hangs the stage's editor after it has written its plans (started with graphics): wait for
   `plans_summary.txt`, then `stage.sh stop` and stop the `unity.exe command run_tests` client by its command line.
5. Re-stamp the calibration once Psycho is settled; other levels' picks and records are round 88h's.

### Files

- New: `Tests/EditMode/Round88kTests.cs`, `Tools/PlayTest/Scripts/RebakeTerrain.cs`, `Tools/PlayTest/r88k_wave.cs`,
  `r88k_waves.sh`, `r88k_groups.cs`, `r88k_theme.cs`, `r88k_table.py`, `r88k_status_section.md`,
  `pressure_r88k_{a,b,c,d,e,s70,m300,m340}` (records and reports).
- Changed code: `Balance/` BalanceRules, InputHash, LevelGeometry, WaveComposer, WaveSolver; `Editor/`
  BalanceStages.Round22f (`RebakeTerrain`), ProjectGenerator.Templates (`RebakeLevelTerrain`); `Levels/` TerrainPainter,
  VisualTheme; tests ProbeTrace (the boss lines), WaveFormulaTests.
- Changed data: `Waves_C1_03.asset`, `Level_C1_03.asset` (scalar 0.7), `Level_C1_03_albedo.png` / `_emission.png`.
  Tools: `wave_tuning.txt`, `skilled_picks.txt`, `Plans/Level_C1_03_*`, `plans_summary.txt`, the solve's reports.
- `TerrainPainter.cs` changed, so the next full generator run bakes every level's ground again (same pictures).
- Obsolete, not deleted: as listed in round 88j (`Plans/Level_C1_03_2_strategy7.json`, `_3_strategy7.json`, the
  `Level_C1_02_*` and `Level_C1_06_0_*` leftovers); of this round `pressure_r88k_b`, `_c`, `_s70`, `_m300`, `_m340`
  (intermediate states; `_a`, `_d`, `_e` are the ones the text cites).

### For Remco to play

Shard Ridge on **Medium** first (should be clearly doable now: build at both gate groups, a Cannon on each front for
the Cragbacks), then **Hard** (400). Psycho last, and expect it to be too much: tell us where it breaks.

---

## For Docs/LEVEL_GUIDE.md ("Forward defence and defence in depth"), add under "The waves on such a map"

- **Every front meets its share of every kind (round 88k).** On a script with `SplitFronts` the composer deals each
  kind over the roads by bodies, not by clusters in turns: packs whole and first, loose bodies to the road that has
  had the fewest, the escort of a tank wave before its tanks. A front holds half the guns; seven of nine Cragbacks on
  one front is that front's end. A flank surprise is still one road's.
- **A walker walks in at `SplitFrontWalkers` (0.6, round 88k)**, a number of its own; the model's `FrontEfficiency`
  (0.7) is how the ledger counts a gun on another front and is not the wave's size.

and under "The model, the search and the bots":

- **A front's ranking starts at its gate (round 88k,** `LevelGeometry.QueueFirst`**).** Road in reach alone put the
  guns in a bend of the approach and left the gate group bare; a boss then stands at the gate unshot and its brood
  gathers there. A gate holds what the guns round it can shoot.
- **A breach is the level, as built.** Behind a broken front nothing shoots unless the player owns the base weapon
  upgrade or builds in the second line; the bots do neither in time. Read every bot loss on such a map as "a front
  broke in this wave", not as "the base was worn down".

## For Docs/WAVE_GRAMMAR.md ("Which roads a wave uses")

On a map of fronts the clusters do not take turns: see the composer's `Deal` (round 88k). `SplitFrontWalkers`
replaces `FrontEfficiency` in the solver's line for a split map.

## For Docs/COMMANDS.md: "Round 88k: a boss wave read from the trace, one level's terrain again, the waves as text"

- **What a boss wave did:** `PR_KEEPTRACE=1 ... pressure.sh`, then in each clone `Logs/probe_trace.txt` has a line
  every ten seconds while a boss lives: `boss +90s BroodMother at 0.50 health 1364+229 ahead 1 behind 0 base 700 guns
  9/9 shots 1490 basehits Skitterx36` (share of the main road, body + armour, creatures ahead of and behind it, base
  health, guns alive, shots since the wave began, who hit the base since the last line). The trace is overwritten by the
  next batch on that clone.
- **A records file as a table:** `python -I Tools/PlayTest/r88k_table.py <records> ...` (per difficulty and rung, per
  multiple: wins/seeds, the wave of each loss, the base left of each win).
- **The waves as text:** `bash Tools/PlayTest/r88k_waves.sh [out.txt]` (per wave and species "main road / other road",
  the level named in `r88i_probe_arg.txt`); raw groups of chosen waves: `r88k_groups.cs` with `r88k_groups_arg.txt`
  ("13,16").
- **One level's terrain pictures again, nothing else:** `echo C1_03 > Tools/PlayTest/relayout_arg.txt`,
  `stage.sh run RebakeTerrain.cs RebakeTerrain.Run` (40 s), then the stills of round 88i with `OUT=Logs/r88k`.
  Take stills with no worker clones running: under load the level does not load in time.
- **The picks of one level by hand:** play every `strategyN` of the level and `sensible` on two seeds at x0.9 and x1
  (`PR_UNITS`, 88 runs, 10 minutes on four clones), `python -I Tools/PlayTest/skilled_picks.py <records>` WITHOUT
  `--write` (it would write a file with this level only), and put the four starred lines into `skilled_picks.txt`.
