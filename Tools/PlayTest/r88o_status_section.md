<!-- Round 88o: this text belongs at the end of Docs/STATUS.md (after the round 88n section). The agent may not write
     Docs/. r88o_level_guide_section.md holds the guide rules. The wave-grammar and commands subsections are at the end
     of this file. -->

## Round 88o: walkers commit to a strike, poses, the split maps re-measured (2026-11-26, night)

Not committed. All work in the stage; copied back at 01:51 with the open editor stopped (it compiled clean after it:
0 errors, the known CS0618), and once more at the end for the picks and these documents (see "Checks").

### 1. A walker has one target at a time (the rest of Remco's attack rule)

- **Before** (`Enemy.TryAttackStructure`, removed): a walker with attack damage hit the nearest structure in its reach
  every attack interval while it walked at full speed, a gate or the base from its own range as well.
- **After** (`Enemy.IsStrikingGun`, one code path for flyers and walkers): a walker with a gun in its reach stops,
  braces (`Enemy.Braced`, the wind-up: half its interval), lands its blow, recovers on the spot (the other half) and
  then **walks on for its rest** (`EnemyDefinition.StrikeRest`) before it may brace again, at the same gun or the
  next. While it stands it hits nothing else and gets no nearer the base. It never fires in passing; a gate or the
  base is bitten only once it holds the creature up. A flyer is unchanged (its blows are a budget for its flight).
- **Data per kind** (`ProjectGenerator.WalkerStrikes`, written by `ApplyRound88o.cs`): Cragback, Shardback, Stinger,
  Bulwark one blow per stop at their attack damage, rest 5 s; the walking bosses that hurt guns (Acid Empress, Crystal
  Warlord, Pack Alpha, Slime Monarch) one blow per stop, rest 4 s. A stop takes the blows times the attack interval
  (1.6 to 2 s). A walker with attack damage that nobody listed strikes once per stop and rests 2.5 stops, so no
  creature can fire in passing by an oversight.
- **The base has its own tempo for walkers too**: `EnemyDefinition.BaseSiegeInterval` is read for every creature at
  the base (`Enemy.SiegeTempo`); no walker sets one yet, so the numbers are the attack interval as before.
- **Model.** `BalanceLedger.FightSpeedOf`: a walker that stops is slower under the guns, in-range speed = speed /
  (1 + `BalanceRules.GroundStrikeCover` 0.5 x stop / rest) (Cragback 0.6 -> 0.51, Shardback 0.75 -> 0.63, Stinger
  0.9 -> 0.75, Bulwark 0.7 -> 0.60); the rule is in the input hash. The wave solver does not read it (no wave moved).
  The bots play the game's own rule.
- **Worst case, a pack of six (a boss alone) walked past guns with nothing shooting back** (`Round88oTests`; before =
  the same test on round 88n's code):

| Kind | One gun a cell beside the road: damage (blows) | A kill zone of five guns: total (worst gun) | Seconds to the base: no gun / one gun / kill zone |
| --- | --- | --- | --- |
| Cragback | 63 (42) -> **18 (12)** | 144 (45) -> **54 (18)** | 62.7 -> 64.3 / 67.8 / 74.8 |
| Shardback | 168 (42) -> **72 (18)** | 336 (120) -> **120 (48)** | 49.9 -> 51.5 / 57.0 / 60.7 |
| Stinger | 108 (36) -> **36 (12)** | 198 (72) -> **72 (36)** | 41.6 -> 42.9 / 46.8 / 50.7 |
| Bulwark | 216 (24) -> **54 (6)** | 540 (108) -> **216 (54)** | 54.9 -> 55.1 / 56.7 / 61.3 |
| Acid Empress | 196 (14) -> **56 (4)** | 420 (140) -> **112 (42)** | 60.8 -> 64.3 / 68.1 / 71.9 |
| Crystal Warlord | 180 (6) -> **60 (2)** | 570 (150) -> **210 (60)** | 76.0 -> 77.2 / 79.9 / 86.7 |
| Pack Alpha | 48 (4) -> **12 (1)** | 108 (36) -> **24 (12)** | 22.1 -> 22.3 / 23.2 / 24.0 |
| Slime Monarch | 200 (10) -> **80 (4)** | 460 (140) -> **180 (60)** | 84.5 -> 85.8 / 92.0 / 99.8 |

  Before, the arrival was the same with or without guns (the first number). The "no gun" arrival is 1.2 to 3.5 s later
  than before because a walker used to hit the base from its attack range while still walking up to it. A plain gun
  has 100 health: a whole pack of any ordinary kind now leaves it standing (a pack of Shardbacks or Bulwarks wrecked
  it before).

### 2. Poses (view only)

- New `EnemyBraceView` (one per creature that hurts guns, built by `EnemyView.BuildEffects`): on `Enemy.Braced` a
  charge in the creature's accent colour builds between it and its target over the wind-up (a bright core in a soft
  shell), swells into a flash when the blow lands and is gone; its `Level` (0 to 1, eased back over 0.45 s) poses the
  body in `EnemyView.PoseBrace`: a walker sinks 22 % and spreads 20 %, a flyer rears its nose 24 degrees, swells 16 %
  and climbs a little. Weapons and jaws are held raised for the whole wind-up. A braced blow skips most of the old
  rear-back, so the strike animation, the bolt and the sparks follow the damage instead of trailing it.
- No logic reads the view; the logic's events are `Braced(target, seconds)`, `Attacked`, `IsStriking`.
- **Stills** (stage, 1920x1080, zoom 2.6, cropped and enlarged; `Logs/r88o/brace_sheet.png`): a Skyray and a
  Shardback 0.12 to 0.17 s before the blow. What is there: a teal bubble with a white-hot core hangs between the
  creature and the gun, clearly readable at this zoom and it points at the target; the Shardback faces its gun.
  What is weak: the charge is a plain sphere with a visible edge (placeholder look, not a designed effect); the
  body poses are subtle - the Shardback's sink and the Skyray's nose-up cannot be told from the rest pose in a still
  at gameplay zoom, only the charge and the standing still read. First version was a grey-white ball (pale accent);
  the charge now takes the accent at full saturation. Not judged in motion.

### 3. The Core Wisp's gate count on Shard Ridge Hard

`ProbeTrace` now prints `gates standing/total` on every boss line. Seven traces (sensible seeds 1-3, strategies 1, 2,
4, 5): in six the Core Wisp died at the first gate of the group (0.50-0.51 of the road, 70-85 s after it came out)
with **all five gates standing**. In one (sensible, seed 1) the defence had already collapsed: the Wisp stood at 79
health for 50 s while the guns shot the creatures nearer the base, and three gates fell to it, its brood and two more
waves' streams. Within "at most about one gate of three" wherever the group is held; `BossGateShare` 0.5 and
`EscortGateShare` 0.4 were **not changed**.

### 4. The split maps (bots, x1, seeds 1-3; wins/seeds, base left of each win, wave of each loss)

Changes this round, in order:
1. the walker rule (cycle `r88o_a`, old plans);
2. `WaveGrammarRules.RaidGround` 1 / 0.7 / 0.75 / 1: a leaning raid rides that share of a full ground wave (Fault Line
   Medium wave 15: 2226 -> 1401 health, it was the heaviest ground wave of the level; Shard Ridge Hard wave 14: 3277
   -> 1234, wave 15: 3374 -> 3039), never less than a plain raid's thin stream;
3. start money: Fault Line Medium 260 -> **290**, Hard 520 -> **400**, Psycho 920 -> **740**; Crysium Vein Hard 420 ->
   **370** (the curator's numbers, dated lines in `start_money_pins.txt`). Shard Ridge's pins are untouched
   (Hard 350, Psycho 920). No level scalar moved.
4. plans searched again (`r88l_search.sh`, all three maps), cycle `r88o_b`; Fault Line Medium again after its start
   money (`r88o_c_fl`, plans of the 260 state).

| Level | Medium | Hard | Psycho |
| --- | --- | --- | --- |
| Shard Ridge | sensible 3/3 (653 628 653). **right** | strategies 3 and 4 3/3 (596-668 of 700), 2 and 5 2/3; sensible 0/3, all in wave 16. **right by the bot bar** (see below) | strategies 3 and 5 3/3 (273-743); others 0/3. **right** (88n: one strategy 2/3) |
| Fault Line | sensible 3/3 (495 536 479), both strategies 3/3. **right** (88n: 0/3; with the rules alone 2/3) | strategy 5 2/3 (776 784 of 800; w16); strategies 1-4 fall in wave 4 (plans with too thin an opening at 400); sensible 0/3 (w16). **right, on thin evidence**: one strategy carries it | strategy 2 3/3 (744-772 of 800); 4 and 5 1/3; sensible 0/3. **right** (88n: all five 3/3 near whole) |
| Crysium Vein | sensible 3/3 (678 671 682). **right** | strategy 2 3/3 (775 800 776); 1, 3, 4 2/3; sensible 0/3 (w16-18). **right, on the easy side when won** (88n: four strategies 3/3) | strategies 2 and 3 3/3 (99-821), 4 2/3; sensible 0/3. **right** |

Easy is unchanged on all three (sensible 3/3 each). **right**.

- **Shard Ridge Hard and the human target.** The skilled strategies win it (not with the base whole), which is the
  bot bar. The sensible bot went from 2/3 (88n) to 0/3 and loses every seed in wave 16 the same way: it kills the
  Brood Mother at the first gate with 430 of 700 base left, and then her Skitters, which got through one fallen gate,
  bite the base down a few at a time; it has no ground gun at the base (two Rockets) and never builds one. A person
  answers that with one gun. So the bots do not show the cell hard for a person, but they do not prove "one or two
  tries" either: **Remco has to play it.** The lighter raid ground on Hard did not change the sensible reading.
- **Fault Line Hard**: four of the five searched plans die in wave 4 at 400 start money. That is the search's doing
  (it kept plans that the bot cannot open with), not a wave-4 problem: the fifth plan and the sensible bot pass it.
- With the walker rule alone (cycle `r88o_a`, old plans): Shard Ridge Medium 3/3 (649 617 595), Hard sensible 0/3,
  strategies 2, 4, 5 3/3, Psycho strategy 5 3/3; Fault Line Medium sensible 2/3, Hard strategies 1 and 3 whole,
  Psycho all five 3/3 at 777-800; Crysium Vein Medium 3/3, Hard four strategies 3/3 (728-800), Psycho strategy 2 3/3.

### 5. Stills (stage, looked at zoomed in; `Logs/r88o/`, not in the project)

- `rows_sheet.png` (720p, top of the screen): Fault Line wave 15 on Medium reads "x11" with a wing "x2" over a
  yellow "x24" with a wing "x3"; its boss wave "x17" wing "x1" over "x17". Crysium Vein wave 14: yellow "x23" wing
  "x4" over "x12" wing "x2", with the "MAIN PUSH" tag at the heavy entrance; its boss wave "x20" wing "x1" over
  "x19". All counts are legible at 720p. **Flaw:** on Fault Line's boss wave the first chip's two labels run into
  each other ("BOSS" and "brood" overlap into "BOS&brood"); Crysium Vein's shows "BOSS" alone. Creature pictures do
  not render in stage stills (as before).
- `maps_sheet.png` (whole-map zoom, Landing Site, Glass Meadows, Fault Line, Quartz Flats, Crysium Vein): on every
  one the closed ground beside the road carries dark rock with pink splinters, most densely on Fault Line and
  Crysium Vein; no piece stands on a road or a build plate. The picture is dark overall: the road and the cyan plate
  frames are the brightest ground, the rubble reads as texture, not as single rocks, at this zoom.

### Checks

- Compile clean in the stage and in the open editor after the copy back (0 errors, the known CS0618).
- Validator: 0 errors on all ten level assets.
- EditMode on the stage's editor (targeted classes; the full suite holds the plan search): the round's classes
  **216 of 216** (Round88oTests 7, Round88nTests 9, Round88nFlyerTests 3, Round88m/l/k/j/h, WaveGrammar, WaveFormula,
  Round88bWave, EnemyBehaviour, EscortRule, LeakModel, RouteKill, Round88d/c/g/f, Round88bThreat); the 59 classes that
  read level assets, layouts or the catalog plus Round88i/e **468 of 470** (one skip; **one failure:
  `ContinentFinaleTests.BossHealthShare_GivesEveryContinentBossMediumsShareOfTheCap`**, "Shattered Easy: the boss asks
  more of Easy's cap than of Medium's (1.17x)". It fails the same with `GroundStrikeCover` 0, so the walkers' model
  hook is not the cause; it was not checked against round 88n's code). `CombatRulesTests` keeps its stale grace gate
  (20 of 21).
- Three older tests were moved to the rule: `EnemyBehaviourTests.StructureDamage_ScalesWithTheDifficultyMultiplier`
  (steps through the wind-up), `Round88bThreatTests` (a gate takes nothing from afar; the bite lands after the
  wind-up), `Round88nTests` (a raid's ground is "fuller than a thin stream" where `RaidGround` is under one).
- No PlayMode test was run. Calibration stale (rules, enemy data, three maps' waves, four start sums).

### Open items

1. **Remco plays Shard Ridge on Hard (350)**: the bots cannot settle the human target.
2. Fault Line Hard rests on one winning strategy; if Remco or a later search reads it hard, 400 -> 440.
3. The Fault Line boss wave's first preview chip overlaps its two labels at 720p.
4. `ContinentFinaleTests` failure above: find the round that broke it.
5. The poses are a first version: the charge is a placeholder sphere and the body poses are too subtle to read in a
   still; motion not judged. Sound: nothing plays on `Braced` yet.
6. The sensible bot never answers a trickle at its base with a ground gun (the Shard Ridge Hard loss).
7. Picks: see "Picks" below. Calibration stale.

### Picks

A picks batch of the three maps on a short ladder (x0.9 / 1 / 1.12, seeds 1-3, every strategy of this round's search
and the sensible rung; `pressure_r88o_picks_{sr,fl,cv}_records.txt`, about 75 minutes on two clones).
`skilled_picks.txt` has the twelve new lines (the other levels' lines untouched; a new pick file is a new bot stamp).

| Level | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- |
| Shard Ridge | strategy 5, 3 3 3 | strategy 3, 3 3 1 (1.06) | strategy 4, 3 3 3 | strategy 3, 3 3 3 |
| Fault Line | strategy 3, 3 3 3 | strategy 1, 3 3 3 | strategy 5, 2 2 2 | strategy 2, 3 3 2 |
| Crysium Vein | strategy 1, 3 3 3 | strategy 1, 1 1 0 (<0.85) | strategy 2, 3 3 3 | strategy 3, 3 3 3 |

(seeds won at x0.9, x1, x1.12; the break-even where the ladder reaches it.) Read with care: **the skilled pick holds
x1.12 on Hard and Psycho of all three maps**, so for a skilled bot these cells have room; they pass the bars as
written (won, never with the base whole on every seed) but none of them is tight. The sensible rung on the same
ladder: Medium 3/3 on every multiple on all three maps; Hard 1/3 (Shard Ridge, Fault Line) and 2/3 (Crysium Vein) at
x0.9 and 0/3 from x1 up. Crysium Vein Medium's searched strategies are weak (the sensible rung is its reference).
The level ladder (`level_ladder.py`) was not read: it wants the full six-multiple ladder for every level.

### Files

New: `Scripts/Enemies/EnemyBraceView.cs`, `Tests/EditMode/Round88oTests.cs`, `Tools/PlayTest/Scripts/ApplyRound88o.cs`,
`Tools/PlayTest/r88o_brace.cs`, `r88o_brace_stills.sh`, `r88o_*_section.md`, `pressure_r88o_*`.
Changed code: `Enemies/` Enemy, EnemyDefinition, EnemyView; `Balance/` BalanceRules, InputHash, WaveComposer,
WaveGrammarRules; `Levels/` BalanceLedger; `Editor/` ProjectGenerator.Bestiary (`WalkerStrikes`, `ApplyStrikes`);
tests EnemyBehaviourTests, Round88bThreatTests, Round88nTests, PlayMode/ProbeTrace.
Changed data: every enemy asset (the new `_strikeRest` line; values on the eight walkers above), `Waves_C1_03/04/06`,
`Level_C1_04` and `Level_C1_06` (start money), `Tools/PlayTest/Plans/Level_C1_03_*`, `_04_*`, `_06_*` (searched
again), `plans_summary.txt`, `r88e_start_money_arg.txt`, `start_money_pins.txt`, `skilled_picks.txt`,
`Scripts/ApplyRound88n.cs` (calls `ApplyStrikes`).

### For Remco to play

1. **Shard Ridge on Hard (start money 350)**: do Cragbacks and Shardbacks now stop, glow and hit a gun once instead
   of shredding guns in passing, and is the level winnable in one or two tries with a sensible build? Put one ground
   gun at the base for the last wave's Skitters.
2. Fault Line on Medium (290), then on Hard (400).
3. Crysium Vein on Hard (370).

---

## For Docs/WAVE_GRAMMAR.md (round 88o)

- **`RaidGround`** (`WaveGrammarRules`, per difficulty, 1 / 0.7 / 0.75 / 1): the share of a full ground wave a leaning
  raid rides. `WaveComposer.RaidGroundShare` = max(thin stream 0.4, min(1, `SplitFrontWalkers` / `AirFactor`) x
  `RaidGround`): Medium 0.47, Hard 0.58, Psycho 0.67 of the front's budget. Troops walk in whole, so a single raid may
  move far more or less than the share (Shard Ridge Hard wave 14 lost 62 %, wave 15 10 %).
- Of round 88n, still to be written there: `RaidLean`, `SwarmLean`, the deal by threat.
- The wave solver does not read a walker's stops (`EnemyStats.FightSpeed`); the purchase model does.

## For Docs/COMMANDS.md (round 88o)

- `bash Tools/PlayTest/stage.sh run ApplyRound88o.cs ApplyRound88o.Run`: the blows on guns of every enemy asset
  (flyers and walkers) without the full generator; safe to run again. `ApplyRound88n.cs` calls the same writer.
- `OUT=Logs/r88o SHOTS="skyray:Skyray:3:0.45:2.6 shardback:Shardback:0:0.3:2.6" bash Tools/PlayTest/r88o_brace_stills.sh
  2 2`: a creature mid-wind-up at a silent probe gun (`r88o_brace.cs`: "EnemyId path share zoom [wind-up share]"),
  one still before and one after the blow; the stage's editor with graphics (`TD_STAGE_GRAPHICS=1`).
- The trace's boss lines carry `gates standing/total` (a wrecked gate leaves the registry, so the total drops with it).
- A level's start money for one difficulty: edit `r88e_start_money_arg.txt`, add the dated pin to
  `start_money_pins.txt`, `stage.sh run Round88eStartMoney.cs Round88eStartMoney.Set`.
- Picks on a short ladder: `R88L_SEEDS="1 2 3" bash Tools/PlayTest/r88l_batch.sh <node> <key> <name> "0.9,1,1.12"`,
  then `python -I Tools/PlayTest/skilled_picks.py <records...>`.
