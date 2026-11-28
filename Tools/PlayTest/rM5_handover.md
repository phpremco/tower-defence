# Round S5 M5 handover (2026-11-28)

**Stopped at the context limit, unfinished. NOT copied back. The stage holds the round and the project has none of it:
do NOT run `stage.sh make` before `stage.sh back`.** Changed files: `TowerDefenseWorkers/rM5/diff_not_copied_back.txt`.
Nothing committed. Remco's save untouched (progress.json MD5 6d9e353c0057b5d6813d6d424fa4bfa3 at the start and the end).
The stage editor is stopped (it ran with `TD_STAGE_GRAPHICS=1`).

## FIRST: the curator's correction, NOT STARTED

Received mid-round from the coordinator, with priority, and not begun (no context left to do it safely):
"Remco 2026-11-28: harvest drone keeps its cap; harvested money has no limit".
1. Revert M4f item 3 (`DroneDefinition.Unlimited`, `HarvestDrone.asset` `_maxActive` 0, `LevelContext.MaxDrones`,
   the card's "150   x3" and `base.drone_count_open`, the upgrade screen hiding "Extra drone" / "At once", the M4f
   harvest test in `RoundM4fTests`). See `rM4f_status_section.md` 1, "No harvest cap", and `rM4f/diff_before_copy_back.txt`.
2. New: the ore stock has no limit (data: stock 0 = unlimited, or no stock), no stock bar / "depleted" UI,
   `BalanceRules.HarvestLoad` 6 and the trip time unchanged, the money model, ledger and bots account for it.
3. Measure the guard after it and report the move (it becomes the new baseline); do not retune 1-14.

## State of the import (levels 15-17)

- **Done in the stage, compiled, generated** (`stage.sh run ApplyRoundM5.cs ApplyRoundM5.Run`, about 100 s, safe to run
  again; `TowerDefenseWorkers/rM5/regen.sh <label>` compiles, applies, dumps the boss ladder and checks 1-14):
  `LevelSpecs.Crystal` holds 17 levels, `CrystalDrafted` 18-20. Per level: theme, level, map, landmark, bake, map
  site, story, scans, waves, start money and energy, variant set and mist. 43 keys added to `en.data.txt` by hand.
  Wave/level/dialogue assets of 1-14 are byte-identical (only `CampaignCatalog`, `CodexCatalog`, `Story.asset`,
  `en.data.txt` moved among the old data files).
- **New code**: `RouteCrustView` + `RouteWindow.SealedPiece/OpenedPiece` + `RouteScheduleSpec.SealedPiece/OpenedPiece`
  (Ember Shelf's crust: `LavaCrust_Sealed` tiles along the closed road, brighter per wave, `LavaCrust_Broken` after
  the break; **never seen in a still**), a rewarded gun outside the roster is sold from its level on
  (`ProjectGenerator.Templates.cs`), `Bestiary.ById` falls back to the creature asset (the Fire Larva),
  `ProjectGenerator.Story.Crystal.15_17.cs`, three scans and three tips, the Lichenhide's Codex row
  (`ApplyRoundM5.AddCodexRows`), `RoundM5Tests` (written, **never run**).
- **Scalars** (`wave_tuning.txt`): C1_15 1.6 (first guess 1.8), C1_16 2.15, C1_17 1.9 (mean per-length scalar of 7-14,
  0.90 at 16 waves, times waves / 16).
- **Start money E/M/H/P** (estimator; also appended to `r88e_start_money_arg.txt`): 15: 360/430/520/**1000** (Psycho
  hand-set from 1290 in `Level_C1_15.asset`), 16: 350/430/510/1300, 17: 360/440/520/1320. Start energy 70.
- **Levers now**: `LichenWalkers` 1/1/0.75/1.4, `BasinWalkers` 1/1/1.15/1.25, `EmberWalkers` as drafted;
  `LichenLastBoss` 1/1/1.25/1.66, `BasinLastBoss` 1.07/1.46/1.2/1.59, `EmberLastBoss` 1.03/1.4/1.15/1.53 (ladder
  in `rM5/ladder_8.out`: non-decreasing 14 -> 17 on every difficulty, Hard over Medium); `BasinLeanGroundFloor`
  0/0/0/1, `EmberLeanGroundFloor` 0/1/0/0.
- **Data bent to rules** (all commented in `LevelSpecs.Crystal.15_17.cs`): Basin's bog pool one cell off the base,
  flight routes written on 16 and 17 (LayoutLab `all` passes: 16 `e8eef9e23135922f`, 17 `707e749c13b8ec2f`), the
  Empress walks the main road, **the herd troop of Lichenhides is out** (the one herd of the level, wave 37, made the
  ledger's pressure fall with health: `Scripts/rM5_pressure_lab.cs`, now 0 cells fall on 14-17), Ember's files come
  out of a second fire nest (10,4) beside the crust road, no surprise on Ember's relief waves.

## Tests: first run only (`rM5/tests_1.out`, 123 classes, before the fixes)

107 green, 16 not (3 are the known skips). The fixes in `rM5/m5_rules.py` .. `m8_ladder.py` answer every red, **but no
class was run again after them**: run `bash rM5/tests.sh @classes.txt` (add `RoundM5Tests`) before anything else.
Expect work on:
- `Round88mTests` / `Round88nTests`, Ember Shelf's raid waves: `rM5/lean.sh C1_17` showed raids leaning on the crust
  road with nothing on it (Medium wave 11, Hard and Psycho wave 10: the road is still sealed then) and Medium wave 29.
  Note the lab's "asbuilt" line zeroes the floors: write `m 1=1` (17) and `p 3=1` (16) in
  `rM5_lean_lab_arg.txt` to read the levels as written.
- `Round88hTests`: `r88e_start_money_arg.txt` said C1_11 Hard 470, the asset 360 since M4f; the file now says 360.
- `Round65Tests`: the tip on `Dlg_L16_Start` was taken out (not a scan; its key removed from `en.data.txt`, the
  asset's `_loadingTip` blanked by hand).

**FLAGGED test edits for the curator** (dated comments in the files): `RoundATests` skips a centre-base map
(Corroded Basin has no mirror); `WaveGrammarTests` accepts the surge as Corroded Basin's surprise on Easy (no lean on
Easy, and the flank's share never buys a group: `Scripts/rM5_surprise_lab.cs`). Lists updated with a dated comment:
`RoundCTests` (levels with an event), `RoundM2Tests` (the sprayer and Lichenhide from level 15 on), `RoundM4Tests`
(Ember Shelf read from `LevelSpecs.All`), `WaveGrammarTests` (C1_17 writes its own surprise).

## Balance: one pass, BEFORE the levers above (`pressure_rM5_a_records.txt`, sensible bot, x1)

| Level | Medium s1/s2/s3 (800) | Hard s1/s2/s3 (900) | Psycho s1 (1000) |
| --- | --- | --- | --- |
| 15 (1.8, walkers 1/1/1/1.4) | 800/800/800: a step easy | lost w23 / w23 / w20: too hard | won 1000: too easy |
| 16 (2.15) | 800/800/782: right | 900/900/900: a step easy | lost w29 of 38: right |
| 17 (1.9) | 654/659/414: right | 824/780/(no record): right | lost w34 of 34: right |

Nothing was played after the lever changes, the map changes of 16 and 17 or the ladder. Replay all three:
`bash rM5/play.sh <name> "$(cat rM5/units_a.txt)"` (nodes 14-16; about 12 minutes).

## Not done

Looks (no still taken, no contact sheet, no Delta E; `rM4e_stills.sh` + `rM4e_uncull.cs` + `rM4e/contact.py` with
three more names), the M3 view items (regrow chevrons, film on bar and chip; art is in
`Art/Models/Blender/UI/`), the guard, the console check, the re-stamp (calibration STALE, data aaa0236f at the last
apply), copy-back, Docs. `Dlg_L15_Start` lacks Voss's "same button" line (unverified), `Dlg_L16_Surge` is a new text,
the Fire Larva's description still names the Cinder Matriarch.

**Project files to delete: none.** Tools of this round: `Scripts/ApplyRoundM5.cs`, `rM5_lean_lab.cs`,
`rM5_pressure_lab.cs`, `rM5_surprise_lab.cs`; outside the project `TowerDefenseWorkers/rM5/` (`m1_specs.py` ..
`m8_ladder.py` the exact edits, `apply.sh`, `regen.sh`, `tests.sh`, `play.sh`, `lean.sh`, `classes.txt`, `ladder_*.out`).
**Never run** `PlanSearchTests`, the full generator, the full EditMode suite or "Tools/Generate/Localisation Tables".
