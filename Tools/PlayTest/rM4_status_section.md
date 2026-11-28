<!-- Round S5 M4: this text belongs at the end of Docs/STATUS.md (after the S5 M3 section). The agent may not write Docs/. -->

## Round S5 M4: specs v2 merged, levels 11-14 imported with their looks, the sprayer's ruling, the causeway (2026-11-28)

Not committed. **All work is in the stage and was NOT copied back** (red tests on levels 11-14, section 6). Levels 15-20 are still not generated.

### 1. Specs v2 merged (`TowerDefenseWorkers\specs_v2_11_20`)

- 25 of the 26 base files had not moved: copied as written. `Tools/LayoutLab/EngineStubs.cs` had (M3's `BossCameo`):
  merged three ways, M3's real defaults (8 / 6 / 2.5) kept, v2's `SupplyDrop` overload added. `LevelEventCoins.cs` is new.
- The uncompiled engine patch (p6) compiled after one fix: `WriteBestLayout` had no generator context, it takes the
  difficulties now (`ProjectGenerator.DifficultyAssets`).
- **The ruling on authored groups**: `WaveScriptSpec.AuthoredShare` (default 1 = levels 1-10 as built); 0.6 on Basalt
  Gate and Longshot Mesa, so the procession and the plug walk with an escort of 40 % of their wave's budget.
- **HUD**: "Road breaks in N waves" / "Road falls next wave" behind the wave count on a road's last
  `CountdownWaves` waves (`RouteSchedule.Countdown`, `HudView`, four keys in `en.ui_level.txt` by hand). Only Ember
  Shelf asks for it; not seen in play yet.
- **Tests** (`RoundM4Tests`, 13): bare ground is closed ground and leaves road, gates and the second line alone; a
  level without it has none; a troop's last wave; the authored share and its escort; a `RouteChanged` trigger hears its
  own road only; Ember Shelf's line and countdown; the schedule's countdown; the film and the permanent upgrade; the
  sprayer's row and steps; every imported level's landmark; the four looks differ.
- LayoutLab builds against the project with 0 warnings; `all` passes for all 20 levels with v2's fingerprints, `lint`:
  "every script keeps the rules".

### 2. Levels 11-14 in the campaign (`ApplyRoundM4.cs`)

`LevelSpecs.Crystal` holds 14 levels; `CrystalDrafted` 15-20. Per level: theme, level and map, landmark, baked ground,
map site, story triggers, scans, waves, start money, a variant environment set and mist.

| # | Level | Reward | Start energy | Dialogues |
| --- | --- | --- | --- | --- |
| 11 | Basalt Gate | none | 50 | `Dlg_L11_Start`, `_Armour` (first Bulwark, also its scan), `_Won` |
| 12 | Ironback Pass | Railgun ("Dr. Voss's answer to the plate") | 50 | `Dlg_L12_Start`, `_Whiteout` (wave 19), `_Boss` (Crystal Warlord), `_Won` |
| 13 | Longshot Mesa | none | 50 | `Dlg_L13_Start`, `_Plug` (wave 16), `_Won` |
| 14 | Hollow Strata | Field Repair ("Field kit from engineering") | 70 | `Dlg_L14_Between`, `_Stinger` (also its scan), `_Nests` (wave 25), `_Won` |

- Texts are the proposals of `S5_dialogue_proposals.md` (54 keys added to `en.data.txt` by hand). Left out:
  `Dlg_L14_Boss` (written for an Acid Empress; the level's boss is the Hive Queen since specs v2). The Stinger's third
  line is the fallback (sting range unchanged). Scans: Bulwark, Stinger, Dustbat; four loading tips.
- Codex: Bulwark, Stinger and Dustbat already had rows. The Lichenhide (level 15) still has none.
- Scalars and start money: `rM4_level_guide_section.md`. Calibration re-stamped (inputs 353ef34a).
- **Smoke** (Medium, sensible bot, x1, seed 1; `pressure_rM4_smoke_records.txt`): Basalt Gate **lost on wave 22 of
  24** (base 0 / 800), Ironback Pass won 800 / 800, Longshot Mesa won 800 / 800, Hollow Strata **lost on wave 22 of
  34** (base 0 / 800). Every run played to its end; consoles clean.

### 3. Looks (`stage/Logs/rM4/c1NN_overview.png`, `_play`, `_landmark`, `_gate`, `_base`; sheet `rM4/c1_contact.png`)

New code: `LevelLandmark` / `LandmarkBuilder` (a level's landmark from its set, its ground closed and kept free of
decor), `LookSpec.MistStrength` and a real "none", the look variants of named levels write the mist too.

| # | Look as built | Verdict |
| --- | --- | --- |
| 11 | charcoal basalt ground (own layer), amber glow, the bare lead-in strewn with amber-lit shards, the colonnade (black six-sided pillars, amber joints) in the gap between the lead-in and the last leg | Nameable. The road is still the continent's lilac cobble and the frame is close to Thousand Steps in mean colour (Delta E 7, target 12): told apart by the orange field and the shape, not by hue. Boulders keep their pink rings. |
| 12 | blue-grey snow (the Northern Crown's layer), dark slate road, thin white mist, snowfall, the frozen fall against the north wall | Good: the most distinct of the four, road and gates read. Pink crystals stand on the second line (the decor's baked glow under an ice tint). White units on snow: gates and Spencer separate from the ground in the gate crop; not checked with a tower built or a creature walking. |
| 13 | brick-red sandstone (own layer), pale grey road, no mist, low evening sun, the needle rock on the west mesa's south end | Passable. It is "the red one", not the rose evening of the brief, and still dark; the mesas do not read as high ground from the overview. Warm creatures on warm ground: the road is neutral grey, so walkers should separate; not checked with a creature. |
| 14 | dark teal cave floor (own layer), teal road, violet glow, thin teal mist, spores | Nameable by colour and the yellow sand nest, but **the sinkhole does not show**: it is in the scene (instancer batch at the cell) and reads as nothing, dark on dark; its violet does not carry and a point light does not light the ground. The level is the darkest of the 14. |

First pass faults that were fixed: the colonnade stood on both road corners (moved, 0.9); Ironback's road vanished in
the snow and the mist hid the field (road tint, mist at 0.3); the fall showed its back (landmarks face the camera
now); Longshot Mesa was purple with the painted mist over it ("none" was an empty reference) and its ground black
under a 16 degree sun; Hollow Strata's floor was black.

### 4. The sprayer (the ruling after M3)

Steps 50 / 70 coins (were 70 / 90), "Stronger reagent" 12 % a second, ceiling 30 / 75 / 150 by tower level, the
permanent damage upgrade multiplies the film's rate (`Condition.Stronger`: game, role matrix, ledger and leak model).
The one-thing-per-step rule no longer counts the ceiling (it follows the level). Per 100 coins, sprayer over the other gun:

| Fight | Level 1 | Level 3 | Level 3, every upgrade, late waves |
| --- | --- | --- | --- |
| 3 Lichenhides, over the Gun Turret (target 1.15) | **1.499** | **1.159** | **1.167** |
| 12 Skitters, over the Laser (under 0.6) | 0.41 | 0.21 | 0.44 |
| 5 Oozers, over the Tesla (under 0.6) | 0.48 | 0.35 | **0.73** |

- The Regrowing row's margin is 1.15 at every moment (`ProjectGenerator.RegrowingMargin`; level 1 is still held at
  1.45 by `RoundM4Tests`). The three dated outliers of M3 hold and are gone from `CombatRulesTests`; the Boss row holds.
- **One cell fails and is a dated known outlier** (`RailgunDuelAssetTests`): five Oozers at the late moment, 0.73.
  The sprayer's permanent damage upgrade is x2 at its top, the late Lichenhides are on the ceiling of 150 (the
  multiplier adds nothing there) and the smaller Oozers are not. Measured: without the multiplier 0.50, at a third
  of it 0.60. The curator chooses: drop the multiplier, weaken it, or accept 0.73 at that moment.

### 5. Level 8's causeway

`LevelDefinition.FloodedCells` (view only) and `ViewTerrain`: the dry closed shoulders of a crossing are drawn under
water; the builders of the field's look read the view terrain, the game reads its own. `ApplyRoundM4Causeway.cs`
found 9 shoulder cells on Prism Causeway and baked the ground again. The level asset changed in `_floodedCells` and in
the empty new fields a re-save writes (`_burrowSpots`, `_landmarks`, `_routes`, the story triggers' `PathIndex: 0`);
terrain, cleared cells, paths and the layout's fingerprint did not move, and its three guard runs equal M3's.
**Verdict**: water lies against the road on the crossing now and the lit kerb pieces run along it, but it is one short
stretch; from the game camera the level still reads as islands with roads along their shores rather than a bridge.
Not proven.

### 6. Checks

- Stage compiles without errors; no warning after the merge's first compile, not re-read at the end (the console
  held 78 warnings after the 106 test runs, not inspected). Wave and level assets of 1-10: MD5 identical after the import, the sprayer's numbers
  and the re-stamp, except `Level_C1_08.asset` (section 5).
- Guard batch (x1, seeds 1-3, sensible; `pressure_rM4_guard_records.txt`): Shard Ridge Medium 700 700 700, Hard lost
  / 668 / 668, Prism Causeway Medium 782 800 782, Sparkfield Hard 900 900 900: run for run M3's.
- EditMode, 106 targeted classes one by one (`TowerDefenseWorkers/rM4/tests_all.out`): 94 green (`TowerParityTests`
  51 known skips, `Round66Tests` and `CombatRulesTests` 1 skip each), **12 classes red with 21 tests, all on levels
  11-14** (levels 1-10 pass in every one of them):
  - lists that pin the earlier state: `RoundCTests.OnlySparkfieldAndThousandSteps_CarryAnEvent` (12 has the squall),
    `RoundC2Tests.OnlyTheLongLevels_WriteAWalkerShare`, `Round88hTests` (start money: the levels are not in
    `r88e_start_money_arg.txt`), `CampaignTests` (19 tips expected on the loading screen, 18 found);
  - rules the drafted specs do not meet: `WaveGrammarTests` x3 (Basalt Gate's procession comes down the main path
    and is one creature: "a surprise is a group of 3 on a surprise path"), `Round88nTests` x4 and `Round88mTests` x4
    (the lean and the preview rows on Hollow Strata's rotating fronts and Ironback Pass; flight routes without
    `AirRouteFronts` on 11 and 14; `FrontGround` 64 written, 69 as built on 12), `Round88lTests` (Hollow Strata's
    second line: 5 cells in reach of the last stretch, 8 asked), `RoundATests` (the mirror of Longshot Mesa has a gate
    on a turn; the map is not flipped), `WaveFormulaTests` x2 (Basalt Gate's Pack Alpha: Medium on its floor above
    Hard; the last boss of 11 under 10's on Psycho), `Round65Tests` (`ExpectedUpgradeBonus` of 13 under 12's),
    `Round88bThreatTests` (the Crystal Warlord as a level's own boss reaches 2.8 cells, 4 asked).
- Remco's save: MD5 79247f8af6604d72dbb86397d34306a4 at the start and at the end.

### Open

1. The Oozer duel at the late moment (section 4).
2. Hollow Strata's sinkhole, Longshot Mesa's mesas, Basalt Gate against Thousand Steps (section 3); the readability
   stills with a built tower and a walking creature on 12 and 13 were not taken.
3. Basalt Gate and Hollow Strata lose on Medium at their first-guess scalar: the ladder.
4. The causeway (section 5). The HUD's road countdown has no still.
5. From M3, still open: `WeakPointView`, the regrow chevrons and film on bar and chip, the Lichenhide's Codex row.
