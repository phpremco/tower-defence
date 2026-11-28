<!-- Round S5 M4b: this text belongs at the end of Docs/STATUS.md (after the S5 M4 section). The agent may not write Docs/. -->

## Round S5 M4b: the curator's rulings on M4 applied as far as the data bends (2026-11-28)

Not committed. **All of M4 and M4b is in the stage and was NOT copied back**: four test methods are still red
(section 5), and the looks and the causeway of the rulings were not started (context limit). Levels 1-10 are
byte-identical (wave and level assets, MD5, except `Level_C1_08.asset` as in M4) and the guard equals M3 and M4 run for run.

### 1. Rules stand, data bends: what moved in the specs (`LevelSpecs.Crystal.11_14.cs`)

| Level | Change | Test it answers |
| --- | --- | --- |
| 11 Basalt Gate | The plate procession is three Bulwarks out of the rift in the bare lead-in on waves 16 and 21 (two as written on Hard and Psycho); the lone Bulwark of wave 10 is a teaser behind its wave. | `WaveGrammarTests` |
| 11 | No written flight routes (a map of one road). The middle run lies on row 8 (was 12) and the second line east of it, so the drawn south route passes the fifth gate, as written and mirrored. That gate's zone is 13 cells (was 33). | `Round88nTests`, `RoundATests` |
| 12 Ironback Pass | `FrontGround` 69 / 26 as built. The Bulwark on the quiet track during the squall is gone (the track is a main road; the map has no surprise point). | `Round88mTests`, `WaveGrammarTests` |
| 13 Longshot Mesa | A rift west of the first column (2,11): the plug and the two-leg wave come out of it. The first gate pair stands a cell further from the turn. | `WaveGrammarTests`, `RoundATests` |
| 14 Hollow Strata | Second line: a block of six north of the last stretch and the pair south of it. | `Round88lTests` |
| Bosses | The Crystal Warlord (12, 13) and the Hive Queen (14) throw the level bosses' volley (`ShardVolley`, `BarbVolley`, 8 x3 every 3 s within 5 cells; names added to `en.data.txt` by hand). | `Round88bThreatTests` |
| Generator | A level's `ExpectedUpgradeBonus` is never under the level before it on its continent (the Railgun diluted 13). The Railgun's loading tip is gone from `LoadingTipTexts`: it hung on a level-start line, which the loading screen never shows (19 listed, 18 shown; the list is now 18). | `CampaignTests`, `Round65Tests` |
| Arg file | `r88e_start_money_arg.txt` holds levels 11-14 (300/360/470/1130, 280/340/420/1030, 320/390/470/1160, 320/380/470/1170). | `Round88hTests` |

Pinned lists updated with a dated comment, as ruled: `RoundCTests` (Ironback carries an event), `RoundC2Tests`
(every level from 11 on writes a walker share), `Round88nTests` (the count of maps of fronts), `WaveGrammarTests`
(the creature list of the fixture, the levels that write their own surprise).

### 2. FLAGGED: test edits beyond the pinned lists (the curator must confirm or overrule)

No data makes these pass; each carries a `FLAGGED, S5 M4b` comment.

- **A map of three fronts and the two-front lean rules.** `Round88mTests` and `Round88nTests` ask that the heavy
  front takes more than half a wave, that a map has the ground of two fronts and two flight routes over two fronts.
  Hollow Strata has three fronts and the engine (specs v2) leans it by a third plus the lean. The two-front tests now
  skip a map with `ExtraRoads`; `RoundM4bTests` (new, 2 tests) reads the lean on three fronts: more than the even
  third, the stored wave names the road, no flight routes and no leaning raid. `TheStoredWaves...` reads the heavy
  road as `roads[lane]` (the same road on a map of two).
- **`RoundATests`** skips a map of three fronts as it skips islands and terraces: `LayoutFlip` mirrors two roads.
- **`WaveGrammarTests`**: "its surprise is the level's event" holds on a map of one road. Ironback Pass (event, no
  nest, two fronts) can pass neither branch on Easy otherwise: with the default flank it has a surprise, without it
  it has no lean.

### 3. The sprayer (ruling 2)

`BalanceRules.FilmUpgradeShare` 0.25: the film's rate takes a quarter of the permanent damage upgrade's bonus,
factor = 1 + 0.25 x (multiplier - 1). The game reads it from the sprayer's asset (`TowerDefinition.FilmUpgradeShare`,
written by the generator; a test holds asset and rule equal); the role matrix, the ledger and the leak model use the
same factor (`Condition.UpgradeFactor`, `ConditionRule.UpgradeFactor`); it is in the calibration's input hash.
0.25 meets both targets, no search was needed. Per 100 coins, sprayer over the other gun:

| Fight | Level 1 | Level 3 | Level 3, every upgrade, late waves |
| --- | --- | --- | --- |
| 3 Lichenhides, over the Gun Turret (1.15 asked) | 1.499 | 1.159 | 1.167 |
| 12 Skitters, over the Laser (under 0.6) | 0.41 | 0.21 | 0.33 (was 0.44) |
| 5 Oozers, over the Tesla (under 0.6) | 0.48 | 0.35 | **0.59** (was 0.73) |

The dated known outlier is gone from `RailgunDuelAssetTests` (all three moments green). The Regrowing margin stays
1.15, level 1 held at 1.45.

### 4. Balance (ruling 4): sensible bot, x1, records `pressure_rM4b_smoke_records.txt`, `_hard_records.txt`

Scalars (`wave_tuning.txt`): Basalt Gate 1.45 -> **1.2**, Hollow Strata 2.05 -> **1.6**; Ironback Pass 1.8 and
Longshot Mesa 1.7 unchanged. One step each, no finer rung was played.

| Level | Medium seeds 1 / 2 / 3 (base of 800) | Medium | Hard seed 1 (base of 900) | Hard |
| --- | --- | --- | --- | --- |
| 11 Basalt Gate (1.2) | won 800 / 800 / 800 | right, perhaps a step easy | won 900 | right |
| 12 Ironback Pass (1.8) | won 800 / 735 / 800 | right | lost on wave 16 of 30 | too hard |
| 13 Longshot Mesa (1.7) | won 800 / 800 / 800 | right, perhaps a step easy | lost on wave 17 of 28 | too hard |
| 14 Hollow Strata (1.6) | won 800 / 800 / 800 | right, perhaps a step easy | lost on wave 19 of 34 | too hard |

Every Medium run ends with the base untouched or nearly, as the calibrated guard levels do; whether 1.2 and 1.6 are
a step too low was not measured (1.3 and 1.8 are the rungs between). Hard is lost in the middle of 12, 13 and 14,
each time one to three waves before or on the early boss (Roller King 17, Core Wisp 12, Pack Alpha 20): look at
`DraftEarlyBoss` (0.9 on Hard) and the Bulwarks' first waves before the walkers. Psycho was not played.

Guard (x1, seeds 1-3, sensible; `pressure_rM4b_guard_records.txt`): Shard Ridge Medium 700 700 700, Hard lost / 668 /
668, Prism Causeway Medium 782 800 782, Sparkfield Hard 900 900 900: run for run M3's and M4's.

### 5. Still red (EditMode, 107 classes one by one, `TowerDefenseWorkers/rM4b/tests_all.out`)

104 classes green (`TowerParityTests` 51 known skips, `Round66Tests` and `CombatRulesTests` 1 skip each); **3 classes
red with 4 tests**:

- **`WaveFormulaTests` x2, the boss ladder.** A level's last boss is the larger of its formula bar and its floor (the
  toughest regular creature it sent, times the difficulty's factor). With Bulwarks the floor binds and follows the
  walkers, and Medium's walkers are 1.5 times Hard's per body.
  - Medium above Hard: Ironback 5337 (floor) > 5219, Longshot Mesa 8040 (floor) > 6076 (floor).
  - Last boss under the level before: Psycho, Thousand Steps 13873 > Basalt Gate 9437; Longshot Mesa above Hollow
    Strata on every difficulty (4115 / 8040 / 6076 / 15684 against 3340 / 4771 / 5822 / 8924).
  - Longshot Mesa's floors are the outlier (its Medium waves walk in at up to x4.9; `rM4b_wave_dump.cs "C1_13 1"`).
    Levers: its scalar (1.7; about 1.1 would bring Medium under Hollow Strata's), Hard's walker share on 12 and 13
    (`IronbackWalkers`, `MesaWalkers`, now 1), Psycho's on 11. They are the ladder's levers too, and Hard is lost on
    12 to 14 as it is: this needs the ladder with a few regenerate-and-play rounds, not a guess.
- **`Round88mTests.TheStoredWaves...` and `Round88nTests.ThePreviewsRows...`, Ironback Pass.** On a wave that leans
  on the track (the small front: ground 26 of 69, so the lean there is 53.8 %) a lone Bulwark is about half the
  wave's threat. The wave is dealt by threat, where armour counts above health; the preview's row is health plus
  armour. So the track gets the Bulwark and little else, and its row is shorter than the long road's (Medium wave
  10: 220 against 264; the raid of wave 24: 560 against 706) though it is marked heavy. A quarter more bodies moved
  the failure to other waves, three gates do not fit on the track, two on the long road leave the lean too small.
  It is a real inconsistency on screen, not a wrong number. Choices for the curator: a troop bound to one road
  (`TroopSpec`, an engine lever: Bulwarks on the long road only makes every case hold by arithmetic), the preview's
  bar read in threat, or a wider slack for plated waves.

Stage compiles without errors and without warnings (console read after a forced recompile of the changed
assemblies: 0 warnings; the one console error was the Pipeline's own "command not found" for a wrong CLI call).
Calibration re-stamped (inputs d5241613, current).

### 6. Not done

- **Ruling 5, the looks**: nothing. Basalt Gate's road tint, the sinkhole's rim, the landmark lights
  (`LandmarkBuilder.AddLight`), Longshot Mesa's rose, the `c111`-`c114` stills, the play stills and the contact sheet.
  Mind that Basalt Gate's map changed (the middle run moved to row 8) and Longshot Mesa has a rift now: the M4 stills
  of both are stale.
- **Ruling 6, the causeway**: not tried; level 8 is in M4's state.
- Hard and Psycho of 11-14, and a finer Medium rung.
- From M4, still open: `Dlg_L14_Boss`, the Lichenhide's Codex row, the HUD's road countdown still, COMMANDS.md.
  `Dlg_L12_Whiteout` may still speak of plate on the quiet track: read the lines against the changed wave 20.

Remco's save: MD5 79247f8af6604d72dbb86397d34306a4 at the start and at the end.
