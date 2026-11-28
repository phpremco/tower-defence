<!-- Round S5 C: this text belongs at the end of Docs/STATUS.md (after the S5 B section). The agent may not write
     Docs/. The level-guide text is in rC_level_guide_section.md. -->

## Round S5 C: Sparkfield and Thousand Steps, terraces, the family table in a searched plan (2026-11-27)

Not committed. All work in the stage, copied back once at the end. Defined by `Tools/PlayTest/S5_spec.md` (section 2,
3.9, row "C" of section 4 and the balance half of row "D") and the curator's two tweaks for the round.

### 0. The curator's two tweaks

**Whistling Narrows Medium, start money.** Sensible bot, x1, seeds 1 to 3 (`pressure_rC_t0a`, `_t0a235`, `_s1`):

| Start | Sensible | Note |
| --- | --- | --- |
| 250 (round B) | 3/3, base whole | too easy for the plain player |
| 220 (asked) | 2/3 (100 %, 100 %, w15) | loses seed 3 in the Roller King's wave, whole base in one wave |
| 235 (the fallback) | 2/3 (100 %, w15, 100 %) | loses seed 2 the same way |
| **245** | 3/3, base whole | kept: the lowest sum measured that wins every seed |

The cell has no sum that "wins every seed and loses some base": the last wave is held whole or lost whole, and the
cliff lies between 235 and 245. Kept at **245** (pin dated, "NOT Remco's number"). A lever that would give the asked
feel is not coins but the Roller King's wave on Medium (it decides the level in one wave); not touched.

**Glass Meadows Hard, the plans' guns.** The search can name the Laser: no gun is excluded, the cap does not apply
(four guns owned), the Laser has its spots, and a strategy may favour it for a threat. Two things kept it out anyway,
both general:

1. **The paper did not know the family table.** A beam on an energy body (x1.5, round 87) existed in the game only;
   the pure balance model, which judges a plan on paper and prices every gun the bot buys, read a Laser against the
   Core Wisp like any gun. Fixed generally: the model carries families (`EnemyStats.Family`,
   `TowerStats.FamilyFactors`, `WaveLoad.StreamFamilyLift` / `BossFamilyLift`), read where a plan says so
   (`StrategySpec.ReadsFamilies`, true for every strategy a search writes from now on). **The wave ledger does not
   read it**: no stored wave, no input hash and no older plan moved (the waves of levels 1 to 8 have the MD5 they
   had). The re-search of the cell then wrote **the same three plans**: one boss wave of a bonus does not change a
   ranking in which nothing holds on paper.
2. **Where nothing holds on paper the search wrote its three best-ranked strategies, which were the same plan three
   times** (mass Gun Turrets, two Cannons). The paper cannot rank guns on a cell it calls lost. Fixed generally: in
   that case the search also writes the best strategy **without its favourite gun** (`StrategySearch.WithoutFavourite`,
   `TowerTypeCap.Without`: the gun its paper build order built most is taken out of its gun set, unless a role the
   level asks for would be left without a gun).

Re-searched (that cell only) and played, x1, seeds 1 to 3 (`pressure_rC_b1_records.txt`); the cell's data is untouched:

| Plan | Guns it built | Result |
| --- | --- | --- |
| strategy1 to 3 | 3 to 6 Gun Turrets, 2 Cannons | 0/3 each (all fall in wave 12), as in round B |
| **strategy4** (without the Gun Turret) | 6 to 7 Cannons, 1 Laser | **3/3, base whole** |
| sensible (round B) | Gun Turrets and Cannons | 2/3, base whole |

Glass Meadows Hard is **on its bar** now: a skilled plan wins every seed, the plain player two of three. What wins it
is mostly the Cannons in the Gun Turrets' place (wave 11's rush of 170 is a splash fight) with one Laser for the Core
Wisp. A hand-made variant before the fix (`pressure_rC_t0b_laser`: strategy1 limited to Cannon and Laser) won 2/3
with the base whole; the same strategy with only a higher weight for the Laser against bosses lost every seed.
`skilled_picks.txt` names strategy4 for the cell.

### 1. Generator, validator, checks

- **Terraces** (`ForwardDefenceSpec.Terraces`, `RoadLayout.Terraces`, `RoadGenerator.RaiseTerraces`,
  `LayoutChecks.CheckTerraces`; details in the level-guide section): authored strips of high ground between the legs
  of a zigzag, two cells deep, kept whole through the terrain erosion (`WriteTerrain`'s authored cells; the dice are
  still thrown, so no other map's terrain moved). Checks: at least 6 raised cells a terrace, each overlooks two legs
  at a high gun's reach, every gate group has a terrace in that reach.
- **`LayoutFlip`** mirrors the terrace cells. `RoundATests`' flip proof leaves terrace maps out as it leaves island
  maps out (Thousand Steps' first gate stands on the first cell of the gate window; mirrored it is a cell early).
  Sparkfield's second pair was moved two cells from its bend so the map **is** mirror-fair.
- **`Tools/LayoutLab` builds again**: round B's `LevelEvent` in the specs had broken it; `EngineStubs.cs` stands in
  for the two engine types.
- **Scripts know two-digit levels**: `r88s_batch.sh` (node of `C1_10`, the closing table up to level 10),
  `rPreA_search.sh` (the plan files of node 9).
- `WaveGrammarTests`: a level without a nest whose surprise is an event writes no wave surprise.
  `RoundBTests.NoBuiltLevel_CarriesAnEventYet` is gone; `RoundCTests.OnlySparkfieldAndThousandSteps_CarryAnEvent`
  replaces it.

### 2. Level 9, Sparkfield (`C1_09`)

- 40 x 22, base in the north-east. One road of 104 cells from the south-west over two tight hairpins (five and four
  rows of ground inside them). Gates: two on the middle leg just past the first hairpin (40 % and 46 %), one before
  the second hairpin and one after it (58 % and 74 %); the pairs lie twelve cells apart: two groups, zones 36 / 64.
  Second line: a pocket north of the last leg and one south of it. No nest, a little high ground in the west.
- 16 waves. Skitter packs of 12 a third of a second apart, Prowler packs of 6, Wisps from wave 4, Cragbacks from
  wave 6, Skyray raids. Bosses: Brood Mother (final), Core Wisp at wave 9 on Hard and Psycho.
- **Lightning** from wave 9: one marked cell a wave, in turn, at (29,7), (11,12), (23,7), (12,7): build cells inside
  the two hairpins and beside both pairs. Reward: **Wide Slash** (`Perk_WideSlash`). `Dlg_L09_Start` is the script's
  line. The Tesla is on sale (reward of level 8).
- Look: tint `Storm` (indigo ground, pale yellow light from high up, yellow veins and plateau outlines, drifting
  sparks). Stills `Logs/rC/c109_*`.

### 3. Level 10, Thousand Steps (`C1_10`)

- 44 x 24, base east. One road of 125 cells down three steps (legs at rows 21, 12 and 5, six rows of ground between).
  **Three gate groups, 2 + 2 + 1**: two on the east stair from the top step to the middle one (35 % and 41 %), two
  in the middle of the middle step (50 % and 54 %), one on the bottom step past the west stair (74 %); zones
  52 / 57 / 33. Three terraces: two between the top and the middle leg (12 x 2 and 10 x 2 cells), one between the
  middle and the bottom leg (8 x 2); 60 raised cells, every one high ground in the level. A rift in the west corner of
  the top step (Shalebats).
- 20 waves. Skitter packs of 8 and loose runners, Prowler packs of 6, Rollers, Cragbacks three to a pack, Wisps,
  Shalebats, Skyray raids. Bosses: Brood Mother (final), Roller King at wave 11 on Hard and Psycho.
- **Surge**: waves 14 to 16 run without a countdown. `Dlg_L10_Start` is a proposal (marked in the code).
- Look: tint `Terrace` (slate-blue ground, cold white light, cyan in the plateau outlines: the terraces read as lit
  rails). The terrace tops wear the continent's raised-ground texture (violet), not slate. Stills `Logs/rC/c110_*`.
- **Deviation from the spec**: "a gate group on each terrace" is a group on each step *down*: a forward gate may
  not stand before 35 % of the walk and the top leg is the first 30 %.

Both levels: start energy 50 on every difficulty; the first repair drone is affordable in wave 4 (Sparkfield) and
wave 3 (Thousand Steps) on Medium (`RoundCTests`, `rPreA_first_drone_wave.txt`).

### 4. Balance of levels 9 and 10: NOT on their bars

Bot 5, x1, seeds 1 to 3, the sensible bot and every plan of the step's search. **The round ran out of room before
either level reached its bars; what is shipped is a measured first step, and row D's "balance 9-10" is still to do.**

**Sparkfield, as shipped** (scalar 0.8; start 250 / 320 / 250 / 520; `pressure_rC_b3_records.txt`):

| Cell | Sensible | Plans | Verdict for the plain player |
| --- | --- | --- | --- |
| Easy | 3/3 whole | 5 of 5 win 3/3 whole | right (comfortable) |
| Medium | 3/3 whole | 4 of 4 win 3/3 whole | **too easy** (bar: wins all, not whole every seed) |
| Hard | 3/3 whole | 3 of 3 win 3/3 whole | **too easy** |
| Psycho | 3/3 whole | best 1/3 (3 % of the base), 0 of 3 win two seeds | too easy for the plain bot, **too hard for the plans** |

**Thousand Steps, as shipped** (scalar 1.25, no Wisp, start 250 / 300 / 370 / 880): **not played in this exact
state.** Its neighbours were:

| State | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- |
| scalar 1, with Wisps (`_s1`, sensible only) | whole | whole | whole | whole |
| scalar 1.25, with Wisps (`_b2a`, all plans) | whole, 5 of 5 | whole, 4 of 5 | whole, 3 of 3 | whole, 5 of 5 |
| scalar 1.5, no Wisp (`_b3`, all plans) | whole, 5 of 5 | **0/3, every plan 0/3 (waves 16 to 18)** | whole, 2 of 2 | whole, 4 of 5 |

So at 1.25 it reads **too easy on every difficulty** and at 1.5 Medium cannot be won while Hard and Psycho are still
won whole. 1.25 is shipped because a level Remco can finish beats one he cannot; its plans were searched on the
shipped data but not played, and `skilled_picks.txt` has no line for it.

**What both levels show.** Medium is far harder for the bots than Hard and Psycho on these two maps, and one scalar
per level cannot bridge it. Sparkfield at health multiples (`pressure_rC_b2b_records.txt`, scalar 1, estimated sums):
the sensible bot holds Medium whole at x0.8 and loses every seed from x0.9; Hard whole to x1.12, lost at x1.25; Psycho
and Easy whole at x1.4. Medium's waves carry 1.5 times the health of Hard's (wave 16: 1.51 against 0.99 before the
difficulty's own factor) and pay less (the Medium run spent 1430 coins, the Hard run 2480). Every loss is whole: the
base goes from full to nothing in the boss wave (Sparkfield 16) or just after the surge (Thousand Steps 16 to 18).
`DifficultyScale` is frozen, so the levers left are per difficulty: start money (Hard and Psycho have a long way down
on both levels: Sparkfield Hard is whole at 250), `EarlyBossShare`, the raids per difficulty, and for Thousand Steps
Medium the surge itself.

**The sensible bot does not build the Tesla** on Sparkfield below Psycho (0 Teslas on Easy, Medium and Hard, 4 on
Psycho) and the plans that win Medium at scalar 1 massed Cannons. The level meant to teach the Tesla is not yet
decided by it. Not looked into.

**Energy on a long level** (the spec's risk): on Thousand Steps every bot run ended with **two or three drones, one
of each kind, never a second of any** (20 waves, start 50). Not doubled. What the store held at the end was not
recorded.

Pins (`start_money_pins.txt`, dated, "NOT Remco's number", each marked a first step and not on its bar): Sparkfield
Hard 250, Psycho 520. Sparkfield Medium 320 and all of Thousand Steps are estimates in `r88e_start_money_arg.txt`
without a pin. The calibration was re-stamped after the last change (not stale).

### Checks

- Compile clean in the stage and, after the copy back, in the open editor (the known CS0618 warning only).
- EditMode on the stage's editor: the list in the handover.
- Bot batches: 27 + 54 + 201 + 117 runs on levels 9 and 10 over the round; none on Thousand Steps' shipped data.
- Levels 1 to 8: waves by MD5 as they were after every step; Whistling Narrows' Medium start money is the one data
  change (and the calibration's stamp).
- Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145 after every batch).

### Open

1. **Balance of levels 9 and 10** (above): neither is on its bars; Thousand Steps as shipped is unmeasured.
2. Whistling Narrows Medium has no sum between "whole" and "one seed lost whole" (section 0).
3. The stills in `Logs/rC/` were taken before Sparkfield's second pair moved two cells and its tint was made bluer,
   and before the Wisp left Thousand Steps: retake. Lightning and the surge were not stilled in play on their levels.
4. Row D (Railgun bypass, `LongGunReach`, `SeriesGates`, Field Repair): not started.
5. `Dlg_L10_Start`, the briefings, "Blade drill from the garrison" and the level names wait for Remco.
6. Terrace tops wear the continent's violet raised-ground texture; slate tops are art work.
7. Not written to `Docs/`: this file and `rC_level_guide_section.md` (and 88n to B before them).

### Files

New code: `Tests/EditMode/RoundCTests`; `Tools/LayoutLab/EngineStubs.cs`; `Tools/PlayTest/Scripts/ApplyRoundC.cs`.
Changed code: `Balance/` BalanceStats, WaveLoad, Ledger, Leak, RouteKill, StrategySpec, StrategyExecutor,
StrategySearch, TowerTypeCap; `Balance/Layout/` ForwardDefenceSpec, RoadLayout, RoadGenerator, LayoutChecks,
LayoutFlip; `Levels/BalanceLedger`; `Editor/` BalanceStages.Round22e, ProjectGenerator.Templates, .World, .Tints,
.Story.Crystal.07_10, LevelSpecs/LevelSpecs.Crystal.07_10; tests RoundATests, RoundBTests, WaveGrammarTests;
`Tests/PlayMode/` BalanceProbeTests, ProbeStamp.
New data: `Data/Levels/` Level_C1_09, Level_C1_10, Theme_C1_09, Theme_C1_10; `Data/Waves/` Waves_C1_09, Waves_C1_10;
`Art/Terrain/Level_C1_09_*`, `Level_C1_10_*`; `Data/Story/Dialogues/` Dlg_L09_Start, Dlg_L10_Start.
Changed data: `Data/Levels/` CampaignCatalog (two sites), Level_C1_07 (start money); `Data/Balance/BalanceCalibration`
(stamp); `Resources/Localization/en.data.txt` (12 lines by hand, `rC_table_lines.txt`).
`Tools/PlayTest/`: rC_*.md, rC_table_lines.txt, pressure_rC_*, Plans (Glass Meadows Hard, levels 9 and 10),
skilled_picks.txt, wave_tuning.txt, r88e_start_money_arg.txt, start_money_pins.txt, r88s_batch.sh, rPreA_search.sh,
calibration files and the reports the tests and the re-stamp write.

## For Docs/COMMANDS.md (round S5 C)

- `bash Tools/PlayTest/stage.sh run ApplyRoundC.cs ApplyRoundC.Run`: levels 9 and 10 from their specs. Safe to run
  again. Sent straight after a recompile the Pipeline may answer 400: send it again.
- `R88S_WORKERS=5 bash Tools/PlayTest/r88s_batch.sh <name> "C1_09 C1_10" "0 1 2 3"`: every plan and the sensible bot.
  **Export `R88S_WORKERS`; the default is 2.** A fifth argument-free form with health multiples:
  `R88S_CELLS="C1_09:1:sensible ..." bash Tools/PlayTest/r88s_batch.sh <name> "" "" "0.8,0.9,1.12,1.25,1.4"`.
- `bash Tools/PlayTest/rPreA_search.sh "8,9" "0,1,2,3"`: the plans of levels 9 and 10 (nodes count from 0).
- Do not stop a batch with a process filter on `pressure.sh`: the shell that runs the filter matches itself. Stop the
  clones by their project path (`TowerDefenseWorkers\wN`).
