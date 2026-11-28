# S5 draft: Crystal Plains levels 11–20 (specs, written outside Unity)

2026-11-27. Working copy: `C:\Users\remco\TowerDefenseWorkers\draft_11_20\` (a copy of `Assets/_Project/Scripts` and `Tools/LayoutLab`, same relative layout). Nothing in the project was touched except this report. Unity was not run; no bot played anything; **every wave number is a first value**.

**State: all ten levels pass `LayoutChecks` in LayoutLab (attempt 0), levels 1–10 lay out byte-identically to the project (same fingerprints), both flipped maps are proven mirrors, and the wave scripts pass a pure lint of the rounds' rules.** What cannot be checked without Unity is listed under "Not verified".

## 1. Files

New (copy into `Assets/_Project/Scripts/...` at the same paths):

| File | What |
| --- | --- |
| `Editor/LevelSpecs/LevelSpecs.Crystal.11_14.cs` | Basalt Gate, Ironback Pass, Longshot Mesa, Hollow Strata |
| `Editor/LevelSpecs/LevelSpecs.Crystal.15_17.cs` | Lichen Terraces, Corroded Basin, Ember Shelf (+ `RoadsOver`, `RoadPlans` helpers) |
| `Editor/LevelSpecs/LevelSpecs.Crystal.18_20.cs` | Molten Stair, Kestrel Drop, Drillhead Prime |
| `Editor/LevelSpecs/LookSpec.cs`, `LandmarkSpec.cs` | The look-variety brief as pure data per level (hex strings, no engine types) |
| `Editor/LevelSpecs/RouteScheduleSpec.cs` | A road that opens/closes per difficulty (17, 19), pure data |
| `Balance/Layout/LiquidRect.cs` | An authored rectangle of liquid |
| `Tools/LayoutLab/ScriptLint.cs` | `dotnet run --project Tools/LayoutLab -- lint` |

Changed (diff against the project; the copy was taken 2026-11-27 ~23:30, `LevelSpecs.Crystal.07_10.cs` is unchanged):

| File | Change |
| --- | --- |
| `Balance/Layout/ForwardDefenceSpec.cs` | + `ThirdRoad`, `ThirdGateShares`, `CentreBase`, `Liquids`, `Plateaus` |
| `Balance/Layout/RoadLayout.cs` | + `ThirdRoad`, `ThirdRoadToBase`, `SideRoads`, `ToBase(side)`, `RoadCells()`, `Plateaus` |
| `Balance/Layout/RoadGenerator.cs` | `BuildForward`: `JoinAtCentre`, `JoinThird`, `RaisePlateaus`, `PourLiquids`; approach tail and gate span over all side roads; centre south air route starts south-east; `Field` reads `RoadCells()` |
| `Balance/Layout/LayoutChecks.cs` | `MaxRoadLength` 141 → 165; `CheckCentre` replaces the "not built yet" refusal; third road in spacing, gates, screens, fronts, junction, forward checks; `ThirdRoadPath = 4` |
| `Balance/Layout/BaseEdge.cs` | comment only |
| `Balance/MainRoads.cs` | + `Third = 4`, `All` (appended) |
| `Editor/LevelSpecs/CampaignLevelSpec.cs` | + `Look`, `Routes`, `BossSpots` |
| `Editor/LevelSpecs/LevelSpecs.Crystal.cs` | `Crystal` adds the three new blocks |
| `Tools/LayoutLab/Program.cs`, `EngineStubs.cs` | third road in `Describe`, `lint` command; stub `LevelEventKind` + `Whiteout`, `SupplyDrop`, `Quake`, `BossCameo`, stub `LevelEvent` takes `amount` |

`_patch/patch1.py … patch8.py` are the edit scripts in order (they document every change to an existing file); `_patch/all.txt` and `lint.txt` are the raw outputs.

## 2. Generator extensions (pure C#, in the copy)

1. **Third road** (`ForwardDefenceSpec.ThirdRoad` / `ThirdGateShares`, level 14). Written like the second road: its last cell lies on the main road's last leg; its junction is inserted into the main road in walk order. Gates at shares of its own walk to the base. `LayoutChecks` holds it to every rule the second road has (legs, spacing, straight gate cells, screens, junction at ≥ 80 %, own gate, kill zone ≥ 20, approach). Not supported together with `Flip` or `CentreBase` (the generator says so). `LayoutSpec.MaxFronts = 3` on that level.
2. **Centre base** (`ForwardDefenceSpec.CentreBase` → `BaseEdge.Centre`, level 16). Main road enters at the west edge and ends at the base; the second road enters at the east edge and ends on the base's own cell (no junction waypoint). `CheckCentre`: entries on opposite edges, base within 20 % of the map's centre. The closed approach becomes a ring round the base by the existing rule (the tail of both roads). The south air route starts in the south-east corner.
3. **Authored liquid** (`ForwardDefenceSpec.Liquids`, `LiquidRect(element, from, to)`; levels 12, 15–20). Poured after terraces; keeps the road's shoulder (2 cells), a gate's ground, the second line, the closed approach, dry nests and the base's ring dry, so a rectangle may be drawn across a road (a span). No terrain share is needed for it.
4. **Authored raised blocks** (`ForwardDefenceSpec.Plateaus`, levels 11, 13). Raised exactly as a terrace is, but the terrace checks do not read them. `RoadLayout.Plateaus` lists the cells (the game's `WriteTerrain` should treat them as `authored`, like terraces).
5. **`MaxRoadLength` 165** (spec 3.9). No draft level needs it (longest: 137); it is there for the lengthening the spec foresees.
6. **Series gates need no code**: five single gates and `MinGateGroups = 5` (level 11).

Not built in the generator, written as data only: `RouteSchedule` (17, 19), `LongGunPerches`/`LongGunReach` (13), boss surfacing spots (20).

## 3. The levels

Sizes are width × height; "road" is walk cells; gates as shares of the walk as played; zones are open build cells within 4 of a gate group before rock is scattered.

**11 Basalt Gate** — fortress, gates in series. 44×24, base SE corner (East). Road 137: two short columns in the west, north run, down the east side, back west through the middle, out along the south edge.
Gates 5 single at 38/47/58/68/74 %, 13 walk cells apart, **5 gate groups** (zones 26/27/31/33/28); basalt blocks (raised) between them; second line 12 + 4.
24 waves, budget 11→200. Bosses: Pack Alpha 24, Storm Matriarch 12 (Hard, Psycho). Roster Skitter, Cragback ×3, Prowler, Shalebat (1 rift), Skyray; no raid before wave 17.
Surprise: wave 15 one Bulwark on a thinned road (teaser + `Crowd` 0.1), a pair at 21. Walkers 1/1/1.2/1.4. Start energy 50. Money 400.

**12 Ironback Pass** — two fronts 3 + 2, **base West (Flip, proven)**. 42×24. Long road 108 from the north wall, track 49 along the south wall.
Gates 46/52/57 % and 41/53 % of the track; 2 groups (zones 64/30); two ice sheets near the spawns, raised "pass walls" from the seed; second line 9 + 4; authored air routes, one per front.
30 waves, budget 12→210. Bosses: Crystal Warlord 30, Brood Mother 15 (Hard, Psycho). Roster Skitter (heavy escort), Cragback, Bulwark loose from wave 11 (Easy/Medium) or 8 (Hard/Psycho), Skyray.
Surprise: `Whiteout` waves 19–20; wave 20 leans on the long road and a Bulwark pair walks the track. Reward: Railgun. Walkers 1/1/1.05/1.25. Start energy 50. Money 420.

**13 Longshot Mesa** — three long north–south columns with two mesas between them (vertical serpentine). 44×24, base NE (East). Road 98.
Gates 2 on the middle column (43/49 %), 2 on the south run (63/69 %); 2 groups (zones 61/59); mesas are 7×12 raised blocks, eleven cells of ground from leg to leg (only a Railgun in the middle sees both legs); second line 17 + 4.
28 waves, budget 12→205. Bosses: Crystal Warlord 28, Roller King 14 (Hard, Psycho). Roster Skitter, Cragback, Bulwark loose, Roller, Skyray.
Surprise: wave 16 "tanks before escort" (a heavy wave), one bunched file of 4 Bulwarks at 24 (the Cannon's). Walkers 1/1/1.2/1.4. Start energy 50. Money 440.

**14 Hollow Strata** — **three fronts** (third road). 44×24, base East-middle. Rock's road 79 winding through the middle band, sand's road 52 along the north wall, pool's road 52 along the south wall; they meet at 90 % and 95 %.
Gates 2 + 2 + 1 (38/47 %, 50/62 %, 58 %); 3 groups (zones 49/33/31); a nest per element beside its road (rift, quicksand, pool); second line 10 + 4.
34 waves, budget 13→220. Bosses: Acid Empress 34, Crystal Warlord 17 (Hard, Psycho). Walkers: Skitter, Bulwark, Stinger (debut wave 8), Skyray on raids only; bats (Shalebat, Dustbat, Tidebat) only as authored nest surprises at 6, 10, 13, 20, 29.
Surprise: wave 25 every nest opens (nest 2 of 2). Waves 1–4 on two fronts. Reward: `Perk_FieldRepair`. Walkers 1/1/1.05/1.25. Start energy 70. Money 460.

**15 Lichen Terraces** — one road climbing three legs south-west → north-east, two terraces. 42×24, base NE (East). Road 118.
Gates 36/42 % round the first stair and 67/74 % round the second, **30 walk cells of bare road between** (bog on the south side of it, the closed approach north of it); 2 groups (zones 49/57); a terrace overlooks each pair; second line 16 + 4.
32 waves, budget 12→215. Bosses: Acid Empress 32, Pack Alpha 16 (Hard, Psycho). Roster Skitter, Bulwark, Stinger, Mossbat (1 grove), Skyray.
Wear wave 19 (heavy, Stingers), then `SupplyDrop` 120 coins at Spencer's post; Lichenhide ×2 at 23, ×3 at 28. Reward: Acid Sprayer. Walkers 1/1/1.2/1.4. Start energy 70. Money 480.

**16 Corroded Basin** — **base in the centre** of a crater. 44×24, base (22,11). West road 86 (up the west rim, along the north rim, back through the basin), east road 84 (down the east rim, along the south rim, back).
Gates 3 on the north rim (38/45/52 %), 2 on the south rim (38/45 %); 2 groups (zones 61/38); the basin floor is the closed ring, second line two pockets on opposite sides (12 + 4); four bog pools on the rim.
38 waves, budget 13→225. Bosses: Crystal Warlord 38, Acid Empress 19 (Hard, Psycho). Roster Skitter, Bulwark, Lichenhide loose from 6 and in herds of 4 from 20, Stinger from 9, Skyray.
Surprise: wave 25 is called on the west rim and a herd of 4 walks the east. Walkers 1/1/1.05/1.25. Start energy 70. Money 500.

**17 Ember Shelf** — hook: two tall columns in the north-west, north run, a third column down; a second road sealed under a crust along the south edge. 42×22, base East. Open road 77, crust road 49.
Gates 2 + 1 on the open road (44/52 %, 74 %), 2 on the crust road (49/61 %); **3 groups** (zones 54/24/36); lava vent inside the first bend, lava channel beside the crust road; second line 14 + 4.
34 waves, budget 13→220. Bosses: Storm Matriarch 34, Crystal Warlord 17 (Hard, Psycho). Roster Skitter, Bulwark, Lichenhide, Emberbat (vent), Skyray with heavier raids (×1.2/1.3).
Crust breaks at wave 17 (13 on Hard/Psycho): `Routes` + a `RoadPlan` that keeps earlier waves on the shelf; files of 30 Fire Larvae at 26 and 32; quake at 30. Reward: Lava Ball. Walkers 1/1/1.1/1.3. Start energy 70. Money 520.

**18 Molten Stair** — a Z with a 38-cell straight. 44×22, base SE (East). Road 135.
Gates 2 at the head of the Stair (39/43 %), 2 round its foot (61/67 %), **24 walk cells of bare road between**, lava channels along both sides of it; 2 groups (zones 59/61); second line 12 + 4.
40 waves, budget 13→230. Bosses: Roller King 40, Acid Empress 20 (Hard, Psycho). Roster Fire Larva and Skitter files (packs of 10, 0.25 s), Lichenhide, Bulwark, Emberbat (channel); raids only from wave 22, none on plain waves.
Surprise: wave 26, twelve Rollers down the Stair. Reward: R.A.T. (`GroundDrone`). Walkers 1/1/1.2/1.4. Start energy 70. Money 540.

**19 Kestrel Drop** — two long fronts over a ravine, **base West (Flip, proven)**, tallest map 44×26. Long road 107 along the south edge and back through the middle, track 53 along the north edge.
Gates 50/56/62 % and 42/53 %; 2 groups (zones 57/27); the ravine (rift) cuts the map north–south, both roads cross it on a span; three nests (ravine, pool, quicksand); second line 8 + 4; authored air routes.
50 waves, budget 14→240. Bosses: Hive Queen 50, Crystal Warlord 25 (Hard, Psycho). Walkers Skitter, Prowler, Bulwark, Lichenhide, Stinger; Skyray on raids only; one bat kind per surprise wave (6, 14, 22, 28, 38, 45).
North span groans from 27, **falls at 35** (`Routes` closes the track; waves 35–50 on the long road; crowd ×0.7 for 2 waves, 4 on Hard/Psycho); quake at 42. Walkers 1/1/1.1/1.3. Start energy 70. Money 560.

**20 Drillhead Prime** — two fronts 3 + 2, the continent's grammar on its widest map. 44×24, base East. Long road 114 from the north, track 52 along the south.
Gates 46/52/57 % and 38/50 %; 2 groups (zones 59/40); cracks (rifts) west of the track's front and in the north-east; `BossSpots` (24,16), (10,16), (16,11), (28,11); second line 14 + 4; authored air routes.
60 waves in six climbs of ten, budget 14→250. Bosses: Gravemaw 60, Crystal Warlord 37 (Hard, Psycho). Roster Skitter, Prowler, Bulwark, Lichenhide, Stinger; Skyray on raids only.
Quakes at 13 and 47, Gravemaw cameo at 33 on the spot in the long road's kill zone. Walkers 1/1/1.05/1.25. Start energy 50. Money 580.

### How neighbours differ

| # | Skeleton | Base | Feature |
| --- | --- | --- | --- |
| 10 | 3 horizontal legs, descending | E, SE | terraces 2 + 2 + 1 |
| 11 | spiral "G", 9 legs | E, SE corner | 5 gates in series, basalt blocks |
| 12 | two fronts (long north, track south) | **W** | ice sheets, squall |
| 13 | 3 vertical columns | E, NE | two mesas |
| 14 | three roads | E, middle | a nest per element |
| 15 | 3 horizontal legs, ascending | E, NE | terraces + bog, bare stretch |
| 16 | two spirals | **centre** | crater ring |
| 17 | hook + sealed south road | E, middle | lava vent, crust |
| 18 | Z with a 38 straight | E, SE | lava on both sides of the Stair |
| 19 | two fronts (long south, track north) | **W** | ravine with two spans, 26 high |
| 20 | two fronts (long north, track south) | E | cracks, boss spots |

15 shares its three-leg skeleton with 10 (five levels apart), mirrored top to bottom, with other gate groups and bog. 12 and 20 share Crysium Vein's skeleton (12 mirrored).

## 4. LayoutLab output

`dotnet run --project Tools/LayoutLab -- all` (exit code 0; levels 1–10 unchanged, omitted):

```
C1_11 Basalt Gate: attempt 0, layout f229d270d685451f, road 137, base (43,3) (East)
  gates: (16,21) 38%, (29,21) 47%, (40,17) 58%, (32,12) 68%, (23,12) 74%
  gate groups 5: zones 26 / 27 / 31 / 33 / 28 cells, largest 6% of the build ground outside the second line
  second line 12 + 4 spots, closed 165, island cells 0, nests Stone(8,12)
C1_12 Ironback Pass: attempt 0, layout fc5852d52a186380, road 108, second road 49 to the base, base (0,9) (West)
  gates: (17,16) 46%, (23,16) 52%, (29,16) 57%, (21,1) 41% of the second, (15,1) 53% of the second
  gate groups 2: zones 64 / 30 cells, largest 14% of the build ground outside the second line
  second line 9 + 4 spots, closed 188, island cells 0, nests 
C1_13 Longshot Mesa: attempt 0, layout 40653bf15d6a7864, road 98, base (43,21) (East)
  gates: (20,18) 43%, (20,12) 49%, (25,3) 63%, (31,3) 69%
  gate groups 2: zones 61 / 59 cells, largest 9% of the build ground outside the second line
  second line 17 + 4 spots, closed 126, island cells 0, nests 
C1_14 Hollow Strata: attempt 0, layout f9cb86fbc8ba1a65, road 79, second road 52 to the base, third road 52 to the base, base (43,12) (East)
  gates: (14,8) 38%, (17,12) 47%, (26,21) 50% of the second, (32,21) 62% of the second, (30,3) 58% of the third
  gate groups 3: zones 49 / 33 / 31 cells, largest 10% of the build ground outside the second line
  second line 10 + 4 spots, closed 191, island cells 0, nests Stone(8,12) Sand(14,18) Water(12,5)
C1_15 Lichen Terraces: attempt 0, layout e574d525b33ab220, road 118, base (41,20) (East)
  gates: (36,9) 36%, (32,12) 42%, (6,16) 67%, (10,20) 74%
  gate groups 2: zones 49 / 57 cells, largest 11% of the build ground outside the second line
  second line 16 + 4 spots, closed 157, island cells 0, nests Wood(30,6)
C1_16 Corroded Basin: attempt 0, layout 0a2bd353a232aade, road 86, second road 84 to the base, base (22,11) (Centre)
  gates: (15,21) 38%, (21,21) 45%, (27,21) 52%, (29,2) 38% of the second, (23,2) 45% of the second
  gate groups 2: zones 61 / 38 cells, largest 14% of the build ground outside the second line
  second line 12 + 4 spots, closed 204, island cells 0, nests 
C1_17 Ember Shelf: attempt 0, layout c3c11c13f067d5ac, road 77, second road 49 to the base, base (41,10) (East)
  gates: (17,11) 44%, (17,17) 52%, (28,17) 74%, (24,2) 49% of the second, (30,2) 61% of the second
  gate groups 3: zones 54 / 24 / 36 cells, largest 12% of the build ground outside the second line
  second line 14 + 4 spots, closed 153, island cells 0, nests Fire(11,14)
C1_18 Molten Stair: attempt 0, layout ceba8d46066351ce, road 135, base (43,3) (East)
  gates: (38,11) 39%, (32,11) 43%, (8,11) 61%, (3,7) 67%
  gate groups 2: zones 59 / 61 cells, largest 14% of the build ground outside the second line
  second line 12 + 4 spots, closed 154, island cells 0, nests Fire(21,15)
C1_19 Kestrel Drop: attempt 0, layout cfd73d24c62d2816, road 107, second road 53 to the base, base (0,13) (West)
  gates: (9,9) 50%, (15,9) 56%, (21,9) 62%, (21,23) 42% of the second, (15,23) 53% of the second
  gate groups 2: zones 57 / 27 cells, largest 10% of the build ground outside the second line
  second line 8 + 4 spots, closed 194, island cells 0, nests Stone(35,5) Water(25,5) Sand(1,5)
C1_20 Drillhead Prime: attempt 0, layout c7e63ec6733d7a3c, road 114, second road 52 to the base, base (43,11) (East)
  gates: (27,16) 46%, (21,16) 52%, (15,16) 57%, (20,2) 38% of the second, (26,2) 50% of the second
  gate groups 2: zones 59 / 40 cells, largest 12% of the build ground outside the second line
  second line 14 + 4 spots, closed 210, island cells 0, nests
```

`-- flip C1_12` and `-- flip C1_19`: "PROVEN: the flipped map is the mirror of the map as written" (cell sets, counts, kill zones, checks, fronts and gate lanes equal).

`-- lint` (exit code 0):

```
C1_11 Basalt Gate: 24 waves, budget 11-200, bosses PackAlpha@24, StormMatriarch@12 from difficulty 2
  rhythm PPRPPHPRPHRPPPPRPHPRPHPP
  kinds Skitter, Cragback, Prowler, Shalebat, Skyray; raids 17 23 19 (1/2/2/3); walkers 1/1/1,2/1,4; early boss 1/1/0,9/1,1
  events ; routes ; start energy 50/50/50/50; money 400
C1_12 Ironback Pass: 30 waves, budget 12-210, bosses CrystalWarlord@30, BroodMother@15 from difficulty 2
  rhythm PRPPHPRPPPHRPHPPRPPPHRPPHPRPHP
  kinds Skitter, Cragback, Bulwark, Skyray; raids 9 24 27 6 22 (2/3/4/5); walkers 1/1/1,05/1,25; early boss 1/1/0,9/1,1
  events Whiteout 19-20; routes ; start energy 50/50/50/50; money 420
C1_13 Longshot Mesa: 28 waves, budget 12-205, bosses CrystalWarlord@28, RollerKing@14 from difficulty 2
  rhythm PPRPHPRPPPHRPPPHPRPPRPPHPRPH
  kinds Skitter, Cragback, Bulwark, Roller, Skyray; raids 10 20 25 7 18 (2/3/4/5); walkers 1/1/1,2/1,4; early boss 1/1/0,9/1,1
  events ; routes ; start energy 50/50/50/50; money 440
C1_14 Hollow Strata: 34 waves, budget 13-220, bosses AcidEmpress@34, CrystalWarlord@17 from difficulty 2
  rhythm PPRPPHPRPPHPPRHPPPRPPHPRPPRPHPRPPH
  kinds Skitter, Bulwark, Stinger, Skyray; raids 12 23 31 9 27 (2/3/4/5); walkers 1/1/1,05/1,25; early boss 1/1/0,9/1,1
  events ; routes ; start energy 70/70/70/70; money 460
C1_15 Lichen Terraces: 32 waves, budget 12-215, bosses AcidEmpress@32, PackAlpha@16 from difficulty 2
  rhythm PPRPHPPRPPPHRPPPPRHPPRPPRPHPPRPH
  kinds Skitter, Bulwark, Stinger, Mossbat, Skyray; raids 11 22 29 8 26 (2/3/4/5); walkers 1/1/1,2/1,4; early boss 1/1/0,9/1,1
  events SupplyDrop 19-19; routes ; start energy 70/70/70/70; money 480
C1_16 Corroded Basin: 38 waves, budget 13-225, bosses CrystalWarlord@38, AcidEmpress@19 from difficulty 2
  rhythm PPRPPHPRPPPHPRPPHRPHPPRPPPRPHPPRPPHPRH
  kinds Skitter, Bulwark, Lichenhide, Stinger, Skyray; raids 13 28 34 10 23 32 (3/4/5/6); walkers 1/1/1,05/1,25; early boss 1/1/0,9/1,1
  events ; routes ; start energy 70/70/70/70; money 500
C1_17 Ember Shelf: 34 waves, budget 13-220, bosses StormMatriarch@34, CrystalWarlord@17 from difficulty 2
  rhythm PPRPHPPRPPHRPPPHPPRPPHPRPPHPRPPPPH
  kinds Skitter, Bulwark, Lichenhide, Emberbat, Skyray; raids 9 21 28 6 24 31 (3/4/5/6); walkers 1/1/1,1/1,3; early boss 1/1/0,9/1,1
  events Quake 30-30; routes road 1 opens 17/17/13/13 closes 0; start energy 70/70/70/70; money 520
C1_18 Molten Stair: 40 waves, budget 13-230, bosses RollerKing@40, AcidEmpress@20 from difficulty 2
  rhythm PPRPPHPRHPPRPPRPHPPPPRPHPPPPRHPRPPHPRPPH
  kinds FireLarva, Skitter, Lichenhide, Bulwark, Emberbat, Skyray; raids 22 31 37 34 (1/2/3/4); walkers 1/1/1,2/1,4; early boss 1/1/0,9/1,1
  events ; routes ; start energy 70/70/70/70; money 540
C1_19 Kestrel Drop: 50 waves, budget 14-240, bosses HiveQueen@50, CrystalWarlord@25 from difficulty 2
  rhythm PPRPPPPRHPPRPPPHRPPPRPHPPPRPPHPRPPPHPPRPPHPRPPHRPH
  kinds Skitter, Prowler, Bulwark, Lichenhide, Stinger, Skyray; raids 12 31 44 8 19 39 46 (3/4/6/7); walkers 1/1/1,1/1,3; early boss 1/1/0,9/1,1
  events Quake 42-42; routes road 1 opens 0 closes 35; start energy 70/70/70/70; money 560
C1_20 Drillhead Prime: 60 waves, budget 14-250, bosses Gravemaw@60, CrystalWarlord@37 from difficulty 2
  rhythm PPRPPHPRPHPPRPPHPRPPHPPRPPHPRPPHPPRPPPRHPPRPPHPRPHPPRPHPRPPH
  kinds Skitter, Prowler, Bulwark, Lichenhide, Stinger, Skyray; raids 9 22 42 53 15 28 48 (3/4/6/7); walkers 1/1/1,05/1,25; early boss 1/1/0,9/1,1
  events Quake 13-13, BossCameo 33-33, Quake 47-47; routes ; start energy 50/50/50/50; money 580
lint: every script keeps the rules
```

The lint holds, per level and difficulty: rhythm length = waves, no two rushes in a row, no boss on a rush wave, ≤ 2 bosses with one on the last wave, raids not on a boss wave, a heavy wave or within 2 waves before the second boss, no raid in a surge, **≤ 6 kinds listed per wave** (troops joined + Skyray on raids or sprinkles + boss + teasers + authored surprise), surprise nests exist, no authored surprise on a raid/boss/last wave, events and story waves in range, a wave never walks a road its `Routes` has closed, Hard walkers within 1.0–1.3, unequal wave counts for neighbours, start energy and look present.

## 5. Look variety (from `S5_look_variety.md`)

Each level carries a `LookSpec` with its row of the brief's table: palette hex (background, ground, rock, accent, liquid, rift), light colour and intensity, sun pitch/yaw, sky, rim, fog colour and density, bloom, vein, ground lift, grading (12, 13, 17, 19, 20 as the brief suggests), six props with the bold decor family at least twice, ambience kind/rate/rise (negative for snow and ash), moss coverage, silhouettes, mist colour. Tint names: Basalt, Pass, Mesa, Hollow, Lichen, Verdigris, Ember, Molten, Dusk, Drill.
Terrain features are in the layouts: basalt blocks (11), ice (12), mesas (13), rift + quicksand + pool (14), bog + terraces (15), bog pools on the rim (16), lava vent and channel (17), lava channels (18), ravine (19), cracks (20).
The brief's "small code" items are data only and marked: `GroundTint`, `RoadTint`, `DecorGlow` (C8, C9), `Landmark` (C10; `NeedsArt` on 12, 17, 18, 19, 20), `AmbientDriftX/Z` (C11). Rows not in the brief's table (sky, rock and fog hex where it gave none) are my picks in the row's spirit.

## 6. Every TODO(unity)

Runtime that does not exist (the level data is written as if it did):
1. **Lichenhide** (15 teasers, 16–20 troops) — enemy asset and regrowth (S5 3.3). The generator fails on the name until it exists.
2. **Acid Sprayer, Railgun bypass, Field Repair, Lava Ball tuning, R.A.T.** — named only as rewards (`AcidSprayer`, `Railgun`, `Perk_FieldRepair`, `LavaBall`, `GroundDrone`); nothing else depends on them here.
3. **`LevelEventKind` Whiteout (12), SupplyDrop (15), Quake (17, 19, 20), BossCameo (20)** — appended as 2–5 in LayoutLab's stub; the real enum, scheduler rows and views are missing. SupplyDrop carries one amount (120 coins); the pod's energy (40) needs a second field.
4. **`RouteSchedule`** (17 opens, 19 closes) — `CampaignLevelSpec.Routes` is data; until the runtime exists the scripts' `RoadPlan` keeps wave fronts off the closed road (the lint checks they agree). Views: crust cracks, falling span.
5. **Three fronts in the wave model** (14) — `MainRoads.Third/All` are appended, but `WaveGrammar.RoadsOn`, `WaveComposer`, `FrontLedger`, `FrontGround[2]` deal two roads. As written, waves would only use the first two roads.
6. **`BaseEdge.Centre` in the game** (16) — base facing, a spawn gate on the east edge for the second road, `OverviewFraming`, recon view, `ProjectGenerator.Templates` (`MergeIntoMain` assumes a junction on the main road).
7. **Third road in the game's generator** (14) — `ProjectGenerator.Templates` writes one side road; path index 4 is assumed (`LayoutChecks.ThirdRoadPath`).
8. **`Liquids` and `Plateaus` in `WriteTerrain`** — treat as authored cells (no erosion), as terraces are.
9. **Gravemaw finale** (20) — `BossSpots`, weak-point window, last burrow, cue, rig fall, `FinaleModel` (S5 3.8).
10. **`LongGunPerches` / `LongGunReach`** (13) — the mesas are plain raised blocks.
11. **Look**: `LookSpec` → `Palette`/`ContinentTints`, variant `EnvironmentSet` and `MistDefinition`, and the brief's C8–C11; landmarks with `NeedsArt`.

To verify or measure in Unity:
12. `SecondRoadPath = 3` / `MainRoadPath = 0` for `DownPath(...)` surprises (12, 13, 16, 17, 18).
13. Start energy 70 for "first repair drone by wave 3" (14–19) is arithmetic; hold it with `WaveTiming.FirstDroneWave`.
14. `FrontGround` values are LayoutLab's zones before rock (`Round88mTests` holds them as built).
15. Basalt Gate's lone Bulwark: a `Crowd` share of 0 is unproven, 0.1 is written.
16. Longshot Mesa's bunched file of four Bulwarks is an authored surprise on the main road's own path.
17. Ironback Pass: "Crystal Warlord's plate regrowth kept small" has no per-level lever.
18. Kestrel Drop's roads are 107 and 53, not the spec's 160 and 95 (two roads with build rows do not fit that on 44×26).
19. Dialogues named but not written: `Dlg_L11_Armour`, `Dlg_L12_Won`, `Dlg_L13_Start`, `Dlg_L14_Between`, `Dlg_L14_Stinger`*, `Dlg_L15_Start`*, `Dlg_L15_Regrow`, `Dlg_L16_Start`, `Dlg_L17_Between`, `Dlg_L17_Crust`*, `Dlg_L18_Start`, `Dlg_L18_Ball`*, `Dlg_L19_Start`, `Dlg_L19_Span`*, `Dlg_L19_Rat`*, `Dlg_L20_Tremor`, `Dlg_L20_Boss`*, `Dlg_L20_Won` (* not in the spec: proposals). Briefings, reward stories and credits are proposals too.

## 7. Not verified, and choices to overrule

- **No wave was composed or solved.** Budgets, weights, pack sizes, raid counts, `WalkerShare` (Hard 1.05–1.2, Psycho 1.25–1.4), `EarlyBossShare` 1/1/0.9/1.1 and start money (`200 + 20 × (n − 1)`) are first values. Hard is deliberately moderate (the Sparkfield lesson); expect the level scalar to rise with length as in C3/C4.
- **The six-kinds rule is held by my lint's reading** (every joined troop listed on every wave), which is stricter than the game on some waves. It cost: Prowler on 14 and 17, Skyray sprinkles on 14, 18, 19, 20, and the bats on 14 and 19 come only as authored surprises (one or two kinds a wave). Say so if a fuller roster matters more than the preview.
- **The wear rule** is held only as "no raid on a heavy or boss wave"; Stingers are ordinary troops from their debut, so a plain wave after a raid may still carry both on Hard where sprinkles are on (15, 16). The bots' gun-wear report decides.
- **Gate window**: Lichen Terraces' first gate stands at 35.6 % (the first cell clear of the stair's turns), Basalt Gate's last at 74.5 %, Ember Shelf's single at 74.0 %. None of the three maps is flipped; they would need margin if they were.
- **The bare stretches** (15, 18) keep one row of build cells along the road's shoulder (liquid keeps two cells from a road). If they must be truly bare, close them with rock in the game's scatter or lower the liquid clearance for authored rectangles.
- **Level 15's middle-leg north side** is bare because the closed approach of the last leg covers it, not because of bog.
- **Not run**: Unity compile of the new files (they compile in LayoutLab with the pure assemblies; `LevelEvent`'s real constructor accepts the named `amount:` argument), `LevelValidator`, EditMode tests (`Continent1ContentTests`, `WaveGrammarTests`, `WavePreviewTests`, `RoundATests`' flip proof list, `LayoutTests`), the wave solver, start-money estimate, input hash.
- Tests that will need new expectations when these land: wave counts 14–20 in `Continent1ContentTests` (now 24–60), `OnlySparkfieldAndThousandSteps_CarryAnEvent`, the "Centre is refused" assertion in `RoundATests.TheChecks_ReadTheBaseEdgeFromTheLayout` (if it asserts the old message), `MaxRoadLength` users (`OverviewFraming`, `ScreenHalfX`).

## 8. How to run

```
cd C:\Users\remco\TowerDefenseWorkers\draft_11_20
& "C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data\DotNetSdk\dotnet.exe" run --project Tools/LayoutLab -- all
... -- map C1_16      (text map: # road, G gate, s second line, e spot, : closed, ^ raised, digits/~/v liquids, N nest, B base)
... -- flip C1_19
... -- lint
```

Delete `Tools/LayoutLab/bin` and `obj` afterwards (done here).
