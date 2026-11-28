<!-- S5 round A: this text belongs in Docs/LEVEL_GUIDE.md, after "Forward defence". The agent may not write Docs/. -->

## Shapes of S5 (round A)

Forward defence is the grammar of every level from Glass Meadows on. S5 adds shapes on top of it; each is data in the
level's `ForwardDefenceSpec` (`Editor/LevelSpecs/LevelSpecs.Crystal.<block>.cs`) and held by the pure `LayoutChecks`.

### Two rules for every forward map (D1)

- **No kill zone holds most of the build ground.** `LayoutChecks.SpreadKillZones`: the open ground of the largest gate
  group's kill zone is at most 60 % (`LargestZoneMost`) of all the ground a gun can stand on outside the second line.
  On open maps it is 10 to 22 %; it bites on maps with little ground (Prism Causeway: 41 %).
- **A one-road map of S5 has two gate groups.** `ForwardDefenceSpec.MinGateGroups = 2`. A group is what
  `LayoutChecks.GateGroups` counts: gates a ground gun can bridge (within twice `GroundGunReach` 4.3 of each other,
  directly or through a gate between). Glass Meadows and Quartz Flats (one group of four) keep the default of 1.

### Base on the west edge: `Flip`

- Write the map **with the base on the east edge**, as every map, and set `Flip = true`. `LayoutFlip.Mirror` mirrors
  the finished layout: every road cell, gate, nest, terrain patch and build cell lies where a mirror puts it.
- It mirrors the result, not the inputs. A wide road takes its second row on the right hand of travel, and a mirrored
  walk has the other hand, so the mirrored waypoints are the mirror of the road's far row. Consequences:
  - The walked line is the road's other row: every right turn of the map as written shortens the walk by two cells,
    every left turn lengthens it by two. A gate's share of the walk shifts with it (Shard Ridge mirrored: 52 % becomes
    48 %). Leave a gate three cells of margin from 35 %, 75 % and every turn, as played.
  - A hairpin of two right turns loses two cells as played: write it at least eight cells high if a gate must stand
    on it.
  - A gate's own cell is the walked row. The checks measure a gate from its **anchor** (`RoadLayout.GateAnchors`: the
    mirror of the cell as written), so the kill zones of a mirrored map hold exactly the ground of the map as written.
- `RoadLayout.BaseEdge` says where the base stands; `LayoutChecks.CheckRoad` reads it. `Centre` is refused until
  round G builds it.
- Proof, outside Unity: `dotnet run --project Tools/LayoutLab -- flip C1_03` (any forward level): cell sets, counts,
  checks and shape of the map as written against the mirror. In Unity: `RoundATests`, and
  `Tools/PlayTest/Scripts/FlipLedger.cs` for the ledger's verdicts on the mirrored shape.
- A flipped level's spec is read unmirrored by everything that reads the spec (nest numbers stay in order; a test
  that compares spec cells with the layout mirrors them: `LayoutFlip.Across`).

### Island map: `Islands`

- `Islands` holds rectangles of land (pairs of corner cells). Everything off the road that is no island, no second
  line and not the base's own ground (`BaseIsland`, 6 cells round the base, cleared) is `IslandLiquid` (water). The
  roads between islands are bridges; build ground exists on the islands only.
- Draw an island so it touches the road it serves; a gate keeps a step of ground round both of its rows by itself.
- Checks: an island holds at least 4 build cells (`IslandLeast`); on a map of two roads no island cell reaches both
  roads before the approach at a ground gun's reach, so a gun holds one causeway.
- The lake's thin ends are eroded before the terrain is written (`WriteTerrain`); what is left there becomes cleared
  ground ("shore"), never a build cell (`ProjectGenerator.Shores`).
- Nests of the island liquid are authored (`ForwardDefenceSpec.Nests`); nothing is drawn on an island map.
- Ore nodes need cleared ground two to four cells off a road and clear of every island: an island map has few (Prism
  Causeway: one).
- The second line's pockets and the spots before the base are islets of their own.

### A walker out of a rift it does not live in

A creature without an element (Roller, Prowler, Skitter) may come out of a nest **when the level names that nest for
it** (`FromNest(n, ...)` in a surprise, or `Join(..., Nest, delay, nest: n)`), and only then: `NestAssignment.MaySend`.
It never draws a nest, and a flyer without an element keeps to its routes. A surprise is paid out of its wave's
budget: Whistling Narrows' stampede is six Rollers, not eight, because eight left the road itself one Skitter.

### Start energy

`CampaignLevelSpec.StartEnergy` (Easy to Psycho) is written into `LevelDefinition._startEnergy`. Levels 7 to 13 must
pay for the first repair drone by wave 4 on Medium (S5 1.3): 50 does it on levels 7 and 8 (`RoundATests` holds the
wave through `WaveTiming.FirstDroneWave`). A spec without it leaves the level's list alone.

### The look per level

- `CampaignLevelSpec.Tint` names an entry of `ProjectGenerator.ContinentTints` (a table since round A; it was a
  switch). New: `Canyon` (rust-violet rock, low warm side light, dust on the wind) and `Prism` (near-black water,
  bright cool light, the highest bloom).
- The ground of a level whose theme wears an environment set is the continent's ground textures; the theme's ground
  colour cancels out of the painted tint. `VisualTheme.GroundLift` (palette `GroundLift`) is the one lever: above 1
  the same ground reads brighter (the tint has a ceiling of about 1.7 times). Islands of white glass need a ground
  layer of their own in the continent's set; that is art work, not data.

### Making a new level without the full generator

`ProjectGenerator.ApplyCampaignLevels(keys)` (round A: `Tools/PlayTest/Scripts/ApplyRoundA.cs`): theme (a copy of a
sibling's, then the tint), level, map, baked ground, site on the map, dialogues, scans, the campaign's waves solved,
start money estimated, known texts keyed. It prints the `key = text` lines the English table lacks; add them with
`python -I Tools/PlayTest/rA_table_add.py Assets/_Project/Resources/Localization/en.data.txt <file of lines>` and run
again. Lay a map out in text first: `dotnet run --project Tools/LayoutLab -- map C1_08`.
