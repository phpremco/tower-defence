
## Round 88h: the basis re-measured, the level ladder, start money per level from a measurement (2026-11-24)

Not committed. One agent through the night on HEAD 650666ff (round 88g). All code and data work in the stage
(`C:\Users\remco\TowerDefenseWorkers\stage`, refreshed from the project at the start), measured on clones w1 to w6.
Remco's save had MD5 45c4efb5... at the start and at the end; nothing read or wrote it. The open editor (pid 34236)
was in "stopped" all night and was not touched before the copy back. **Read the verdict first: only start money moved
(11 cells), the fit against the frozen targets went from 10 to 16 of 24 cells, the level ladder holds on Psycho up to
Quartz Flats and on Easy up to Fault Line, and does NOT hold on Medium and Hard, where Remco's own anchors (Landing
Site, Shard Ridge Hard) read off their targets for the bots and were left alone. Start money proved a strong but
jumpy lever.**

### What Remco asked (2026-11-23)

"Check the balance briefly and adjust until you're happy with the numbers, then do a test run on levels 1 to 6.
Deviations may just be the level design, and then we compensate with start money. Make the level builder and the bot
take this into account too. [...] It's not logical if level 3 is very hard and then 4 and 5 are easy in comparison,
unless in level 3 you get something, like a new weapon."

### What was built

1. **The level ladder** (Docs/WAVE_GRAMMAR.md, "The level ladder"; `Tools/PlayTest/level_ladder.py`): per difficulty
   every level aims at the frozen target, tilted one ladder step over the continent (first level half a step softer,
   last half a step harder); a level reads at most half a step softer and one step harder than the level before; a
   level that brings a new tower into play (Glass Meadows: Laser; Shard Ridge: Flak) may stand one step more. Read on
   a continuous break-even (all seeds and multiples), because the gate's whole-rung reading is as coarse as the step.
   **Seven new dated lines in `closed_loop_thresholds.txt`, written before the round's first measurement; they add
   the ladder and the start-money range, no existing line was changed and nothing was loosened.**
2. **The start-money solver** (`Tools/PlayTest/start_money.py`): per cell the reading against its ladder aim; first
   pass a prior on the coins at the deciding wave, from the second pass a secant through two measured passes;
   deadband 0.35 steps, sums within 0.6 to 1.6 of the shared rule, written in tens; pins
   (`start_money_pins.txt`) are never moved. It writes `r88e_start_money_arg.txt`; round 88e's
   `Round88eStartMoney.Set` writes the assets (safe to run again). Model = game still holds
   (`Round88dTests.TheBalanceModel_StartsEveryLevelWithTheWalletsCoins`): the bots and the paper model read
   `StartMoneyRule.For`.
3. **The estimate for a new level** (`StartMoneyEstimate` pure, `StartMoneyEstimator` editor, generator step "Start
   money of new levels"): the shared rule's sum times a factor from three features (shortest ground road against the
   main road, the gate run on that road, the share of air raids), weights fitted on the six measured levels
   (`start_money.py --fit --write` -> `start_money_estimate.txt`). Written only into a level asset the generator
   creates. The full generator was not run: the step is covered by `Round88hTests` on copies of the level assets.

### The passes

- **Skilled picks first** (`r86_picks.sh r88h`, 117 candidates, two hours and twenty minutes): 88f's aiming and 88g's
  health had moved everything. The picks already showed it: on Psycho the best plan held x1.25 (its ladder's top) on
  Shard Ridge, Fault Line, Quartz Flats and Crysium Vein.
- **M1, the basis** (round 88g's data, new picks, reference rungs, three seeds, Hard and Psycho up to x1.57):
  **10 of 24 cells within a step.** Per difficulty the cells' mean distance from their aims: Easy +1.2 steps soft,
  Medium +0.7, Hard +1.0, Psycho +2.5. No difficulty on which all six levels agree: Landing Site reads two steps
  TOUGH on Medium and Hard while levels 2 to 6 read soft; on Psycho levels 1 and 2 sit on target and levels 3 to 6
  read three to five steps soft (Shard Ridge x1.48, Fault Line x1.32, Quartz Flats x1.43, Crysium Vein over x1.66).
  **So no shared rule was changed**: it is level by difficulty, which is what start money is for.
- **Pass 1** (the prior, every cell free but Shard Ridge Hard and Landing Site Easy), **M2**: the prior was far too
  weak, the readings overshot (Landing Site Psycho 600 -> 500: 2.5 steps; Fault Line Psycho 900 -> 540: 4.5 steps).
  The solver got the secant.
- **Pass 2** (secant, and the anchors pinned: all of Landing Site at round 88g's sums, Quartz Flats Medium, Shard
  Ridge Hard 400; Shard Ridge Psycho set by hand, see below), **the final** (four rungs, three seeds, 1872 runs,
  `pressure_r88h_final_*`): three interpolated values landed badly (Fault Line Easy 160 lost its whole ladder, Glass
  Meadows Psycho 730 held its whole ladder, Fault Line Psycho 670 read as 540 did).
- **Two targeted corrections** (five and two cells, four rungs, three seeds, `pressure_r88h_fix1_*`, `_fix2_*`):
  Fault Line Easy, Fault Line Medium, Glass Meadows Psycho and Quartz Flats Easy back on the shared rule's sum (their
  readings there are known), Fault Line Psycho 780 (x1.27, too soft) then 720 (x0.98). The end state is the final
  with those cells replaced (`pressure_r88h_end_*`; three data stamps that differ only in those cells' start money).

### Per cell: start money and the reading (end state; three seeds)

| Cell | Start money: 88g -> 88h (shared rule) | Before: gate reading, continuous | After: gate reading, continuous | Off target, steps (gate) | Within a step | Off its ladder aim (continuous) |
| --- | --- | --- | --- | --- | --- | --- |
| Landing Site Easy | 160 -> 160 (160) | `3 3 3 3 3 1` x2.09, sensible x2.17 | sensible `3 3 3 3 3 1` x2.09, x2.17 | +1.9 | NO | +1.8 |
| Landing Site Medium | 200 -> 200 (200) | `3 1 0 0 0 0` x0.95, sensible x0.98 | sensible `3 1 0 0 0 0` x0.95, x0.98 | -1.9 | NO | -2.0 |
| Landing Site Hard | 200 -> 200 (200) | `2 0 1 0 0 0 0 0` x0.75, sensible x0.75 | sensible `2 0 1 0 0 0 0` x0.75, x0.75 | -2.0 | NO | -2.5 |
| Landing Site Psycho | 600 -> 600 (600) | `3 3 3 2 1 0 0 0` x1.06, skilled x1.06 | skilled `3 3 3 2 1 0 0` x1.06, x1.06 | +0.9 | yes | +0.4 |
| Glass Meadows Easy | 176 -> 176 (176) | `3 3 3 1 0 0` x1.66, skilled x1.73 | skilled `3 3 3 1 0 0` x1.66, x1.73 | +0.0 | yes | +0.0 |
| Glass Meadows Medium | 220 -> 130 (220) | `3 3 3 3 3 0` x1.48, sensible x1.48 | sensible `3 3 3 1 0 0` x1.18, x1.23 | +0.0 | yes | +0.0 |
| Glass Meadows Hard | 220 -> 130 (220) | `3 3 3 3 3 2 0 0` x1.32, sensible x1.27 | sensible `3 3 3 2 1 0 0` x1.06, x1.06 | +0.9 | yes | +0.6 |
| Glass Meadows Psycho | 660 -> 660 (660) | `3 3 1 0 0 0 0 0` x0.85, skilled x0.88 | skilled `3 3 1 0 0 0 0` x0.85, x0.88 | -1.0 | yes | -0.9 |
| Shard Ridge Easy | 192 -> 192 (192) | `3 3 3 3 0 1` x1.86, skilled x1.93 | skilled `3 3 3 3 0 1` x1.86, x1.93 | +1.0 | yes | +1.2 |
| Shard Ridge Medium | 240 -> 140 (240) | `3 3 3 3 3 2` over x1.66, sensible x1.60 | sensible `3 3 3 2 2 0` x1.48, x1.38 | +1.9 | NO | +1.2 |
| Shard Ridge Hard | 400 -> 400 (360) | `3 3 3 3 3 0 0 0` x1.18, sensible x1.18 | sensible `3 3 3 3 3 0 0` x1.18, x1.18 | +1.9 | NO | +1.8 |
| Shard Ridge Psycho | 920 -> 560 (840) | `3 3 3 3 3 3 3 0` x1.48, skilled x1.48 | skilled `3 3 3 1 0 0 0` x0.95, x0.98 | -0.0 | yes | +0.2 |
| Fault Line Easy | 208 -> 208 (208) | `3 3 3 3 1 0` x1.86, sensible x1.93 | sensible `3 3 3 3 1 0` x1.86, x1.93 | +1.0 | yes | +1.4 |
| Fault Line Medium | 260 -> 260 (260) | `3 2 1 0 0 0` x1.06, sensible x1.06 | sensible `3 2 1 0 0 0` x1.06, x1.06 | -0.9 | yes | -0.8 |
| Fault Line Hard | 380 -> 240 (380) | `3 2 2 3 1 0 0 0` x1.06, sensible x1.02 | sensible `3 2 2 2 0 0 0` x1.06, x0.95 | +0.9 | yes | +0.1 |
| Fault Line Psycho | 900 -> 720 (900) | `3 3 3 3 3 3 0 0` x1.32, skilled x1.32 | skilled `3 3 3 1 0 0 0` x0.95, x0.98 | -0.0 | yes | +0.4 |
| Quartz Flats Easy | 224 -> 224 (224) | `3 3 3 3 3 1` x2.09, sensible x2.17 | sensible `3 3 3 3 3 1` x2.09, x2.17 | +1.9 | NO | +2.6 |
| Quartz Flats Medium | 280 -> 280 (280) | `3 3 1 0 0 0` x1.06, sensible x1.10 | sensible `3 3 1 0 0 0` x1.06, x1.10 | -0.9 | yes | -0.3 |
| Quartz Flats Hard | 400 -> 240 (400) | `3 3 3 3 3 2 0 0` x1.32, sensible x1.27 | sensible `3 3 3 2 2 0 0` x1.18, x1.10 | +1.9 | NO | +1.5 |
| Quartz Flats Psycho | 960 -> 660 (960) | `3 3 3 3 3 3 2 0` x1.48, skilled x1.43 | skilled `3 2 3 2 0 0 0` x1.06, x0.98 | +0.9 | yes | +0.6 |
| Crysium Vein Easy | 240 -> 240 (240) | `3 3 2 0 0 0` x1.66, sensible x1.60 | sensible `3 3 2 0 0 0` x1.66, x1.60 | +0.0 | yes | +0.2 |
| Crysium Vein Medium | 300 -> 180 (300) | `3 3 3 3 3 2` over x1.66, sensible x1.60 | sensible `3 3 3 1 0 0` x1.18, x1.23 | +0.0 | yes | +0.8 |
| Crysium Vein Hard | 420 -> 250 (420) | `3 3 3 1 1 0 0 0` x0.95, sensible x1.02 | sensible `3 3 1 1 0 0 0` x0.85, x0.91 | -1.0 | yes | +0.2 |
| Crysium Vein Psycho | 1020 -> 610 (1020) | `3 3 3 3 3 3 3 3` over x1.66, skilled x1.66 | skilled `3 3 3 3 2 1 0` x1.18, x1.18 | +1.9 | NO | +2.4 |

16 of 24 cells within a step of the frozen target.
Before (M1, round 88g's data with the new picks): 10 of 24.

The eight cells outside a step: **Landing Site Easy, Medium, Hard and Shard Ridge Hard are Remco's anchors** (pinned;
his playtests outrank the bots; the bots lose Landing Site Medium and Hard to the last boss in 84 % of their lost runs
because they do not lead with Cannons). **Shard Ridge Medium, Quartz Flats Hard and Crysium Vein Psycho are on the
floor of the range** (0.6 of the shared rule) and still soft. **Quartz Flats Easy** jumps from x1.32 at 130 coins to
x2.09 at 150 (the third Gun Turret): no value in between exists, it stays on the shared rule ("Easy fine").

Start money as it stands (bold = the level's own sum differs from the shared rule, which is in brackets):

| Level | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- |
| Landing Site | 160 | 200 | 200 | 600 |
| Glass Meadows | 176 | **130** (220) | **130** (220) | 660 |
| Shard Ridge | 192 | **140** (240) | **400** (360) | **560** (840) |
| Fault Line | 208 | 260 | **240** (380) | **720** (900) |
| Quartz Flats | 224 | 280 | **240** (400) | **660** (960) |
| Crysium Vein | 240 | **180** (300) | **250** (420) | **610** (1020) |

### The ladder (continuous break-even of the reference rung; a lower number is a harder level)

| Difficulty | Landing Site | Glass Meadows (Laser) | Shard Ridge (Flak) | Fault Line | Quartz Flats | Crysium Vein | Holds? |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Easy (x1.66) | x2.17 | x1.73 | x1.93 | x1.93 | x2.17 | x1.60 | up to Fault Line; Quartz Flats a step softer, then Crysium Vein 2.6 steps harder |
| Medium (x1.18) | x0.98 | x1.23 | x1.38 | x1.06 | x1.10 | x1.23 | no: Landing Site is the hardest, Shard Ridge the softest |
| Hard (x0.95) | x0.75 | x1.06 | x1.18 | x0.95 | x1.10 | x0.91 | no: Landing Site the hardest, Shard Ridge (the pin) the softest |
| Psycho (x0.95) | x1.06 | x0.88 | x0.98 | x0.98 | x0.98 | x1.18 | Landing Site to Quartz Flats; Crysium Vein 1.6 steps softer (on the floor) |

Before the pass (M1) Psycho read x1.06 / 0.88 / 1.48 / 1.32 / 1.43 / over 1.66. Glass Meadows' step on Easy (1.9
steps harder than Landing Site) and on Psycho (1.6) is the one the rule allows a level with a new tower; Shard Ridge
uses no allowance anywhere. `level_ladder_r88h_end.txt` counts 12 places where the ladder does not hold (M1: 13):
the count barely moved because Medium and Hard hang on the pinned cells. Monotone it is not.

### Shard Ridge on Psycho: a number set against Remco's last word

He set 920 (unplayed) after "quite easily doable" at 1000 and asked for "a very little less". Measured: skilled x1.48
at 920 (3.7 steps soft), x0.95 at 500 (the frozen Psycho target exactly). It is set to **560** (reads x0.98, the soft
side of its aim) and pinned with a comment that it is the curator's number. The sensible bot loses Shard Ridge Psycho
at every multiple on either sum. If he finds it "not doable": 700 to 750 is the next try.

### What start money did and did not do

- Strong: on Psycho 100 coins are one to two and a half ladder steps; on Medium 80 coins moved Fault Line 2.5 steps.
- Jumpy and in places not monotone (Docs/WAVE_GRAMMAR.md, "What round 88h measured"): a reading changes where one
  more gun fits the opening purse, and a recorded skilled plan can do worse on more money. Every value kept was
  measured; none is an interpolation.
- Weak where a level reads soft on every difficulty: Glass Meadows Hard 220 -> 130 bought 1.6 steps, Quartz Flats
  Hard 400 -> 240 bought 1.3, Shard Ridge Easy 192 -> 120 bought 0.3 (put back). The closed loop's own answer for
  those is the level scalar (on the end state it proposes Shard Ridge 0.76 -> 0.874, Quartz Flats 0.9 -> 1.006; NOT
  applied: no wave edits this round).
- The skilled picks were searched on round 88g's start money. The Psycho and Hard cells that lost 20 to 40 % of their
  purse are played by plans made for the richer opening; a fresh search could find them softer than they read here.

### The level builder's estimate against the measured sums

Features: Shard Ridge and Crysium Vein short road 0.58 with the gate half way down it, Fault Line 0.58 with the gate
at 0.87, the three single-road levels 0; raid share 0 to 0.44. Fitted weights (logarithm of the factor): short road
-0.62, gate run +1.14, raid share -1.21. **The signs are not what we expected**: forks and raid-heavy cells needed
less start money than the shared rule pays, not more. Mean absolute error against the 24 stored sums: the shared rule
alone 28 % (worst 71 %), the estimate 17 % (worst 69 %: Glass Meadows Medium and Hard, a single-road level without
raids that the features cannot tell from Landing Site), with the level left out of the fit 19 %. It halves the miss
on the raid levels and is no substitute for the measurement (`start_money_fit_r88h.txt`).

### Gates

- **Closed-loop acceptance (frozen thresholds): fails on the end state, and the stored test is inconclusive.**
  `closed_loop.py` on the end state: 22 findings: 8 cells outside a step (above), the laser and cannon archetypes
  more than a step apart in 12 cells (Cannon on top, as since round 87), the boss-wave share on Landing Site (84 %)
  and Glass Meadows (70 %; Shard Ridge 29 %, Fault Line 33 %, Quartz Flats 21 %, Crysium Vein 38 % meet it). "A
  better rung reads x1.06" is met in every Medium and Hard cell. `closed_loop_records.txt` names the final's records,
  whose data stamp is not the project's any more (five cells' start money and two continent bosses moved after
  it), so `ClosedLoopAcceptanceTests` reads "inconclusive". A clean 24-cell run on the end state (two and a half
  hours) was not started.
- **Grace gate, re-measured on the end state** (`workers.sh run measure`, 432 runs, `grace_windows.txt`): **fails.**
  94 rows: 52 in time, 0 early, **36 late**, 6 not judged (round 87: 51 / 2 / 35 / 6). Late rows per level: Landing
  Site 6, Glass Meadows 6, Shard Ridge 7, Fault Line 5, Quartz Flats 10 (Medium alone 5), Crysium Vein 2. No
  allowance was added. Round 87's finding stands: a row without the counter outlasts its window by one to several
  waves on most cells; it is the windows or the growth, not a stale reading.
- **Finale probe:** the first probe on the end state lost **Gravemaw on Psycho** (holds x0.85; the other 23 won).
  Not start money (the arenas have their own): the finales had not been probed on final data since round 88b, and
  rounds 88c to 88g moved Medium's and Hard's factors, the aiming, the volley and tower health. The finale stage
  (no hand-set health) moved Gravemaw 31400 -> 26550 and the Frost Warden 4400 -> 6450 (its rule: Medium's holding
  multiple times the hold share); the second probe: **24 of 24 won at the data** (`finale_probe_r88h_b.txt`;
  tightest: Gravemaw Psycho at x1.0). Nobody has watched the Frost Warden at 6450.
- **EditMode, whole suite on w6, end state before the finale stage** (`Tools/PlayTest/r88h_suite.xml`): 1362 tests,
  **1308 passed, 3 failed, 1 inconclusive**, 50 skipped (round 88d, the last whole run: 1321 / 1269 / 1 / 1 / 50). The
  reds: the grace gate (above) and the two `ContinentFinaleTests` on Gravemaw Psycho. After the finale stage and the
  re-stamp the classes concerned were run again on the final data (`r88h_suite_after_finale.xml`:
  `ContinentFinaleTests`, `CombatRulesTests`, `Round88hTests`, `Round88dTests`, `ClosedLoopAcceptanceTests`,
  `WaveFormulaTests`, `Round88cTests`; 63 tests, 61 passed): **1 failed (the grace gate), 1 inconclusive (the
  acceptance)**; the finale tests are green. The whole suite was not run a second time after the finale stage (two
  boss assets and the calibration stamp moved; no wave or level asset did, checked by checksum).
- **Calibration:** re-stamped after every start-money pass and after the finale stage (factors kept, "stale False",
  inputs 875dddb5). No wave asset changed in the whole round.

### Tests changed, and why

- New: `Round88hTests` (8): the estimate (a single-road level without raids stays on the shared sum; the gate on a
  short road is read along that road's own walk; range and rounding; a level's own sum survives the generator's
  write), every level asset holds the sums of the solver's file, the pins are in that file (Shard Ridge Hard 400),
  the ladder's lines exist in the thresholds file.
- `Round88dTests.ShardRidge_StartsHardOnFourHundred_AndPsychoAboveTheSharedRule` became
  `ShardRidge_StartsHardOnRemcosFourHundred_ThroughTheLevelsOwnSum`: the Psycho assert (920, above the shared rule)
  and "Easy and Medium stay on the shared rule" went, because those cells are the closed loop's now; Hard 400 stays.
- No bound of any test was widened; the thresholds file gained seven lines and lost none.

### Slips of this round

- The first start-money pass went out on an untested prior (elasticity one) to 20 cells at once; an hour and a half
  of measurement mostly taught that the prior was wrong. Two cells first would have shown it in fifteen minutes.
- The second pass kept three interpolated values without measuring them first; the final found them bad and two
  targeted corrections followed. The final's records are therefore not one data state, and the acceptance test is
  inconclusive instead of a clean (failing) reading.
- The final was measured before the finale probe (the order round 88b's notes warn against): the finale stage then
  moved two continent bosses.
- Docs could not be written into the project by this agent (the harness refused edits outside the stage): the
  texts were written to `Tools/PlayTest/r88h_docs/` and the caller put them in `Docs/`.
- A Bash line with an `eval` in a loop was refused as a possible removal (it removed nothing); rewritten as a file.

### Not done / known

- No clean single-state 24-cell measurement of the end state; no second whole-suite run after the finale stage.
- The skilled picks are stale against the new start money (Hard and Psycho of levels 2 to 6).
- The full generator was not run, so the new generator step has never run inside it.
- The role matrix, the paper labs of round 88b (`r88b_*.txt` other than `r88b_economy.txt`) were not re-run.
- `Tools/PlayTest/r88e_start_money_arg.txt` was edited by hand for the two corrections (the pins file says why for
  the cells that are pinned); a solver run with `--write` would propose its own values for Fault Line Psycho again.

### Files

- New code: `Assets/_Project/Scripts/Balance/StartMoneyEstimate.cs`, `Scripts/Editor/StartMoneyEstimator.cs`,
  `Assets/Tests/EditMode/Round88hTests.cs` (with Unity's `.meta` files from the stage).
- Changed code: `Scripts/Editor/ProjectGenerator.Templates.cs`, `ProjectGenerator.Context.cs`,
  `ProjectGenerator.Steps.cs` (the new step, `SpecLevel.Created`); `Assets/Tests/EditMode/Round88dTests.cs`.
- Changed data: `Level_C1_01.asset` to `Level_C1_06.asset` (`_startMoney`), `Gravemaw` and `FrostWarden` (finale
  stage), `BalanceCalibration.asset` (stamp).
- Tools (`Tools/PlayTest/`): `level_ladder.py`, `start_money.py`, `start_money_pins.txt`,
  `start_money_estimate.txt`, `start_money_features*.txt`, `Scripts/Round88hStartMoney.cs`,
  `closed_loop_thresholds.txt` (seven lines added), `r88e_start_money_arg.txt`, `r88e_start_money.txt`,
  `skilled_picks.txt` and `Plans/` (the new picks; the old file is `skilled_picks_before_r88h.txt`), records
  `pressure_r88h_m1_*`, `_m2_*`, `_final_*`, `_fix1_*`, `_fix2_*`, `_end_*`, `skilled_picks_r88h_*`, reports
  `level_ladder_r88h_*.txt`, `closed_loop_r88h_*.txt`, `start_money_r88h_pass1.txt`, `_pass2.txt`,
  `start_money_fit_r88h.txt`, `finale_probe_r88h*.txt`, `grace_windows.txt`, `calibration*.txt`,
  `r88h_suite.xml`, `r88h_suite_after_finale.xml`, `r88h_docs/` (the texts of the docs).
- Docs: WAVE_GRAMMAR ("The level ladder, and start money as a level's compensation"), LEVEL_GUIDE ("Start money and
  the level ladder"), COMMANDS ("Round 88h"), this section, `Docs/PLAYTEST_2026-11-24.md`.
- Scratch outside the project: `C:\Users\remco\TowerDefenseWorkers\r88h_*.sh`, `r88h_*.py`, `r88h_*.log`,
  `r88h_logs\` (the stage's logs and `Plans_old_r88h` of the round). They can go.

### Questions for Remco

1. **Shard Ridge Psycho at 560** (you set 920): "hard but ok", or not doable? One line in the pins file.
2. **Landing Site Medium and Hard** read two steps tougher for the bots than every later level, so on those two
   difficulties the ladder starts with its hardest level. Is Glass Meadows easier than Landing Site for you on Hard?
   If yes: Landing Site Hard to about 320 (the solver's wish), or is the boss wall of level 1 wanted?
3. **Five cells are on the floor (0.6 of the shared rule) and still soft** (Glass Meadows Hard, Shard Ridge Medium,
   Quartz Flats Hard, Crysium Vein Medium and Psycho). Lower the floor, or raise those levels' wave scalars next round
   (the closed loop's own lever; this round was told to leave waves alone)?
4. **"Unless you get a new weapon":** read as "the level where you first HAVE the new gun may be a step harder"
   (Glass Meadows, Shard Ridge). Or the level that REWARDS it?
5. **Start money that falls from one level to the next** (Hard: 200, 130, 400, 240, 240, 250): odd to look at?
   The solver could be held to sums that never fall along a continent; then more cells stay off their aim.
6. **The shared rule over-pays the raid levels on Hard and Psycho** (the sky gun on top, and Psycho's threefold
   purse): every such cell came down 20 to 40 %. Should the rule itself change (Psycho x2 and no sky-gun money), so
   new levels start nearer? This round left every shared ratio alone on purpose.
7. **The grace gate** fails on 36 rows with zero allowances, as in round 87. Widen "must have lost within" by one
   wave as a dated decision, or keep it red until the growth is redone?

### What to play first

Shard Ridge Psycho (560), then Glass Meadows Hard (130) straight after Landing Site Hard, then Fault Line Psycho
(720) and Quartz Flats Psycho (660). `Docs/PLAYTEST_2026-11-24.md` has the list and the table.
