<!-- Round S5 A: this text belongs at the end of Docs/STATUS.md (after the S5 Pre-A section). The agent may not write
     Docs/. The level-guide text is in rA_level_guide_section.md. -->

## Round S5 A: Whistling Narrows and Prism Causeway (2026-11-27)

Not committed. All work in the stage, copied back once at the end. Defined by `Tools/PlayTest/S5_spec.md` (section 2,
3.9, row "A" of section 4) and the curator's task 0.

### 0. Two start-money steps from the Pre-A baseline (curator's call)

Bot 5, x1, seeds 1 to 3, every Hard plan of the cell and the sensible bot. Records: `pressure_rA_t0_records.txt`
(first step), `pressure_rA_t0b_records.txt` (second step).

| Cell | Start | Sensible | Skilled (best plan; plans that win two seeds or more) | Verdict |
| --- | --- | --- | --- | --- |
| Fault Line Hard | 420 (Pre-A) | 3/3 (93, 93, 83 %) | strategy3 3/3; 2 of 7 | too easy for the plain player |
| Fault Line Hard | 370 | 0/3 (w12, w12, w13) | 0/3; 0 of 7 | too hard: nothing wins |
| Fault Line Hard | **400** | 1/3 (94 %, w15, w12) | strategy1 3/3 and strategy15 3/3, base whole; 2 of 7 | **on its bar**, and kept |
| Glass Meadows Hard | 220 (Pre-A) | 1/3 | 0/3; 0 of 4 | too hard for the plans |
| Glass Meadows Hard | 260 | 0/3 (w12 x3) | 0/3; 0 of 4 | no better |
| Glass Meadows Hard | **290** | 0/3 (w12 x3) | strategy21 1/3 (base whole), 0 of 4 | **still off its bar**; kept at 290, stopped as told |

- Fault Line Hard has a cliff between 370 and 400 (round 88s saw the same one between 400 and 420 before the drone
  energy). At 400 the Pre-A pick `strategy3` loses every seed; `skilled_picks.txt` was not touched (it is part of the
  bot stamp): its Fault Line Hard line should become `strategy1` with the next picks run.
- Glass Meadows Hard does not answer to coins: every loss at 220, 260 and 290 is in wave 12, the Brood Mother's. The
  next lever is the level's scalar or the boss wave. The 290 is 70 coins more than Remco has played; say if it should
  go back to the shared rule's 220.
- `r88e_start_money_arg.txt`, `start_money_pins.txt` (dated lines, "NOT Remco's number") and the two level assets
  carry the sums; `Round88hTests` and `Round88dTests` hold them.

### 1. Generator, validator, checks

- **Spec partials** (D16): `LevelSpecs.Crystal.cs` keeps what the continent shares; the levels are in
  `LevelSpecs.Crystal.01_06.cs` (moved, unchanged) and `.07_10.cs`. Dialogues of 7 to 10 in
  `ProjectGenerator.Story.Crystal.07_10.cs` (the file of 1 to 6 was left as it is).
- **`ContinentPalette` was a switch**; it is a table now (`ProjectGenerator.Tints.cs`, the six old tints with the
  values they had, plus `Canyon` and `Prism`).
- **`Flip` / `BaseEdge`** (D12): `LayoutFlip.Mirror` on the finished layout, `RoadLayout.BaseEdge` read by
  `LayoutChecks.CheckRoad`, gate anchors so a mirrored map's kill zones hold the ground of the map as written.
  **Proven before level 7 was built**:
  - outside Unity, `dotnet run --project Tools/LayoutLab -- flip <key>` on Shard Ridge, Glass Meadows, Fault Line,
    Quartz Flats and Crysium Vein: road cells, closed ground, second line, spots, terrain, nests and gun ground are
    the mirror cell for cell; kill zones 57 / 39 against 57 / 39 on Shard Ridge; the checks pass on the mirror;
    fronts, lanes and every gate's lane are the same. The walked row is the road's other row, so a gate's share of
    the walk shifts (Shard Ridge 52 / 57 / 63 % as written, 48 / 54 / 59 % mirrored).
  - in Unity, `FlipLedger.cs` on Shard Ridge's stored waves: the band checks give the same verdict on all four
    difficulties (nothing outside, built or mirrored); wave lines differ by a few hundredths of pressure
    (`rA_flip_ledger.txt`).
  - The old BalanceLab tool does not build any more (its `BalanceSheet.cs` reads engine types since round 22d);
    `Tools/LayoutLab` is a new, smaller tool on the pure balance assembly and the real level specs.
- **A fault found on the way**: the pure `LayoutGeometry.Corridor` mitred a waypoint on a straight stretch (a
  junction) like a corner and claimed a cell two rows beside the road; the game's `RoadCorridor` never did. Fixed in
  the pure model. Every layout of levels 1 to 6 is the same before and after (fingerprints in LayoutLab's `all`).
- **`BuildIslands`**: `ForwardDefenceSpec.Islands`, `IslandLiquid`, `BaseIsland`; `RoadGenerator.FloodBetweenIslands`;
  eroded lake ends become cleared shore (`ProjectGenerator.Shores`); island cells are reserved from rocks and ore.
- **`SpreadKillZones`**, `GateGroups`, `MinGateGroups`, island checks: in `LayoutChecks.CheckForward` for every
  forward map. Largest zone: 12 to 22 % on levels 1 to 6, 11 % on Whistling Narrows, 41 % on Prism Causeway (bar 60 %).
- **A named nest may send a walker without an element** (`NestAssignment.MaySend`; validator, surprise schedule and
  the draw): needed for the stampede. Flyers without an element and unnamed nests are as they were.
- **`VisualTheme.GroundLift`**: the one lever on a level's ground brightness under an environment set.
- **New levels without the full generator**: `ProjectGenerator.ApplyCampaignLevels`, `LocalisationTables.KeyKnownTexts`
  (keys a field only where the table already holds its text; the Localisation step was not run; 16 lines were added
  to `en.data.txt` by hand through `rA_table_add.py`, listed in `rA_table_lines.txt`).
- `CampaignLevelSpec.StartEnergy`, written by `WriteLevelBasics` only where a spec has it.

### 2. Level 8, Prism Causeway (`C1_08`, built first)

- 42 x 24, base east. North causeway 83 cells over four bends, south causeway 63 to the base over three; they meet
  four cells before the base. Eight islands (9 to 25 build cells; the spec's "5 to 9 each" did not give a gate group
  the 20 cells a kill zone needs), 106 island build cells in all, second line 5 + 4. Gates 3 + 2 on the bridgeheads;
  kill zones 43 / 28 (`FrontGround`). Two lake nests: north-west (the ordinary Tidebats) and between the causeways
  beside the south bridgehead (quiet until wave 11).
- 17 waves, `SplitFronts`, positional raids. Skitter packs, Prowler packs of 5, Roller from wave 5, Wisp, Tidebat,
  Skyray. Surprise wave 11: the wave walks the north causeway alone and seven Tidebats rise between the causeways.
- Reward: Tesla. Start money (estimated, not measured) 230 / 260 / 330 / 770; start energy 50; ore: **one node**.
- **Deviations from the spec**: bosses Storm Matriarch (final) and Pack Alpha (Hard and Psycho), not Pack Alpha and
  Roller King: the Roller King has no attack that reaches a gun, and round 88b's rule (`Round88bThreatTests`) asks
  one of every level boss. Roller joins at wave 5 and the first budget is 12: with a Roller in wave 4 a leaning
  wave could not give its heavy front more than half (`Round88mTests`).

### 3. Level 7, Whistling Narrows (`C1_07`, built second, flipped)

- 42 x 22, **base on the west edge**. One road of 117 cells in an S. Two gates just past the first hairpin (38 % and
  44 % as played) and two round the second (59 % and 66 %): two groups, zones 37 / 49. Second line: two pockets south
  of the last leg (the first hairpin lies above the approach, so the ground north of it is the first pair's).
  Rifts south of the first leg and beside the middle leg, behind the first pair.
- 15 waves. Roller from wave 1, Skitter packs, Prowler packs of 4, Shalebat, Cragback, Skyray raids (flight routes as
  the seed draws them: written routes belong to maps of fronts, `Round88nTests`).
- Surprise wave 9: the rear rift opens and **six** Rollers come out (the spec says eight: a surprise is paid out of
  its wave's budget and eight left the road one Skitter). The existing rear-rift warning of Voss covers it.
- Start money (estimated) 220 / 250 / 320 / 720; start energy 50.
- **Deviations from the spec**: bosses Pack Alpha (final) and Core Wisp (Hard and Psycho), for the Roller King's
  reason above; the first pair stands past the hairpin and not on it (36 % of the walk is the earliest a forward gate
  may stand, and the hairpin's column is at 33 %); layout seed 4107 (107 put high ground on the map's corner cell,
  where the landscape cannot hold a tower's height: `Round65Tests`).

### 4. Smoke and stills

Sensible bot, Medium, x1, seeds 1 to 3 (`pressure_rA_smoke_records.txt`; calibration re-stamped first, not stale):

| Level | Won | Base left | Guns / upgrades |
| --- | --- | --- | --- |
| Whistling Narrows | 3/3 | 700 of 700 every seed | 12 to 14 / 10 to 11 |
| Prism Causeway | 3/3 | 771, 768, 727 of 800 | 19 / 12 to 14 |

Both are on the easy side of Medium as built (Whistling Narrows is won whole). Not balanced: that is round B. Not
measured: Easy, Hard, Psycho, any searched plan, any ladder.

Stills (stage, `Logs/rA/`): `c107_*` and `c108_*`: overview, play view with HUD, both gate groups, base, one island
or rift. What they show: the canyon reads rust-violet against the blue-violet of levels 1 to 6; the base faces the
road on the west edge; Prism Causeway reads as black water with bright roads and mid-violet islands inside pebble
shores. **Not reached**: "white-violet glass islands". The ground of every Crystal Plains level is the continent's
ground set, and a theme can only lift it (`GroundLift` 2.2, light 1.7 here). Glass islands need a ground layer of
their own: Blender work.

### 5. Checks

- Compile clean in the stage and, after the copy back, in the open editor (the known CS0618 warning).
- EditMode, targeted, on the stage's editor, all green: **RoundATests 11 (new)**, LayoutTests 47, PreATests 11,
  Round66 18 (1 skipped), CombatRules 20 (1 ignored), BalanceLedger 2, BalanceModel 16, MonocultureLedger 1,
  WaveFormula 11, WaveGrammar 34, Continent1Content 11, WorldContent 13, Localisation 22, StoryData 3, Story 3,
  Campaign 16, Teaser 3, RearNest 7, DroneIntro 4, LevelDefinition 3, Level 9, SightingHints 7, DecorClearance 2,
  OverviewFraming 5, SpawnOrigin 8, RoadCorridor 10, Terrain 7, ContinentEconomy 6, ContinentFinale 6,
  ElementCoverage 4, EscortRule 19, LeakModel 7, DifficultyProfile 2, Round60 9, 61 7, 62 12, 63 8, 64 14, 65 12,
  83 6, 86 5, 87 17, 88a 7, 88aFeel 9, 88bWave 4, 88bThreat 16, 88c 10, 88d 6, 88f 6, 88g 23, 88h 8, 88i 8, 88j 8,
  88k 3, 88l 7, 88m 7, 88n 9, 88nFlyer 3, 88o 7, 88p 7, 88r 9, 88s 3, 88t 13, EnemyBehaviour 19, PoolSpawn 4,
  WaveStorage 1, WavePreview 14, WaveCall 16, CounterAffordability 5, LevelRoster 4, EnvironmentFootprint 1,
  EnvironmentArt 8, LiquidContour 7, PlayerStateParity 2, RegionUnlock 1, NodePlacement 5, PlanetLayout 3,
  MenuStage 3, Progress 4, Credits 4, ExpandedBase 6, BaseStructure 2, ColonyRig 2, GroundEntranceRules 3,
  BossGateCrossing 5, TowerRoles 2, TowerParity 105 (48 skipped, as before). **No known red.**
- Older tests changed because the campaign grew, not weakened: `Round88nTests` (four maps of fronts),
  `Round88lTests` (a flipped map's nests are compared mirrored), `WaveGrammarTests` (levels 7 and 8 write their own
  surprise; the schedule's "wrong creature" is a flyer now; Tidebat and Roller King in the fixture's roster),
  `DecorClearanceTests` (a mesh wider than 12 units, the lake's swept shore, is measured by its vertices instead of
  its box: the box of a shore round a lake holds every gate in it).
- Data of levels 1 to 6: waves, levels, themes, difficulties and dialogues have the MD5 they had (but Fault Line's and
  Glass Meadows' start money, the calibration's stamp, and `Story.asset` with the Tidebat scan).
- Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145 after every batch).

### Open

1. **Roller King** needs an attack or power that reaches a gun before it can be a level boss (levels 7, 8, 10, 13,
   18 name it). Then put it back in `LevelSpecs.Crystal.07_10.cs`.
2. Glass Meadows Hard is off its bar at every start sum tried (section 0).
3. `skilled_picks.txt`: Fault Line Hard's pick loses at 400.
4. Both new levels read easy on Medium (round B); Prism Causeway has one ore node, so a harvester earns little.
5. Wave 9 of Whistling Narrows: Rollers climbing out of a rift has not been looked at in motion.
6. Lines marked "proposed" in `ProjectGenerator.Story.Crystal.07_10.cs` and the Tidebat scan wait for Remco.
7. Glass islands (section 4).
8. Not written to `Docs/`: this file and `rA_level_guide_section.md` (and the sections of 88n to Pre-A before it).

### Files

New code: `Balance/Layout/` BaseEdge, LayoutFlip; `Editor/` ProjectGenerator.NewLevels, ProjectGenerator.Tints,
ProjectGenerator.Story.Crystal.07_10, LevelSpecs/LevelSpecs.Crystal.01_06, LevelSpecs/LevelSpecs.Crystal.07_10;
`Tests/EditMode/RoundATests`; `Tools/LayoutLab/` (LayoutLab.csproj, Program.cs).
Changed code: `Balance/Layout/` ForwardDefenceSpec, LayoutChecks, LayoutGeometry, RoadGenerator, RoadLayout;
`Levels/` EnvironmentSurface, LevelValidator, NestAssignment, SurpriseSchedule, VisualTheme; `Editor/`
LocalisationTables, ProjectGenerator (theme palette), ProjectGenerator.ScanHints, .Story, .Templates, .Waves,
.World (palette), LevelSpecs/CampaignLevelSpec, LevelSpecs/LevelSpecs.Crystal; tests DecorClearanceTests,
Round88lTests, Round88nTests, WaveGrammarTests.
New data: `Data/Levels/` Level_C1_07, Level_C1_08, Theme_C1_07, Theme_C1_08; `Data/Waves/` Waves_C1_07, Waves_C1_08;
`Art/Terrain/Level_C1_07_*`, `Level_C1_08_*`; `Data/Story/Dialogues/` Dlg_L07_Start, Dlg_L08_Start, Dlg_Scan_Tidebat.
Changed data: `Data/Levels/` CampaignCatalog (two sites), Level_C1_02 and Level_C1_04 (start money);
`Data/Story/Story` (scan); `Data/Balance/BalanceCalibration` (stamp); `Resources/Localization/en.data.txt`.
`Tools/PlayTest/`: Scripts/ApplyRoundA.cs, Scripts/FlipLedger.cs, rA_compile.sh, rA_tests.sh, rA_dump_wave.py,
rA_table_add.py, rA_table_lines.txt, rA_flip_arg.txt, rA_flip_ledger.txt, rA_*.md, pressure_rA_*, r88e_start_money_arg.txt,
start_money_pins.txt, calibration.txt, calibration_waves.txt and the reports the tests and the re-stamp write.

## For Docs/COMMANDS.md (round S5 A)

- `bash Tools/PlayTest/stage.sh run ApplyRoundA.cs ApplyRoundA.Run`: levels 7 and 8 from their specs, the campaign's
  waves solved, texts keyed. Safe to run again; after a change to their specs, tints or dialogues.
- `"<Unity>/Editor/Data/DotNetSdk/dotnet.exe" run --project Tools/LayoutLab -- map C1_08` (the map in text),
  `-- flip C1_03` (the proof of the mirror), `-- all` (the checks and a fingerprint per level). Delete
  `Tools/LayoutLab/bin` and `obj` before a copy back.
- `bash Tools/PlayTest/rA_compile.sh`: recompile on the stage and wait (stage.sh compile calls `refresh`, which the
  CLI no longer has; a `run_script` sent before the compile ends runs the old code).
- `bash Tools/PlayTest/rA_tests.sh <Class> ...`: EditMode classes one at a time on the stage, a line per class.
- `python -I Tools/PlayTest/rA_dump_wave.py C1_07 1 9`: the groups of one stored wave.
- `bash Tools/PlayTest/stage.sh run FlipLedger.cs FlipLedger.Run`: the ledger on a level's mirrored shape
  (`rA_flip_arg.txt` holds the key).
- Smoke of new levels: `R88S_WORKERS=5 R88S_CELLS="C1_07:1:sensible C1_08:1:sensible" bash Tools/PlayTest/r88s_batch.sh <name>`;
  the table at the end knows levels 1 to 6 only, read `pressure_<name>_records.txt`.
