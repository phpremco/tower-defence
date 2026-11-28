<!-- S5 round C: this text belongs in Docs/LEVEL_GUIDE.md, after "Levers and events of S5 (round B)". The agent may not write Docs/. -->

## Terraces and the family table (S5 round C)

### A terrace map: `Terraces`

- `ForwardDefenceSpec.Terraces` holds strips of high ground (pairs of corner cells, as `Islands`). The generator
  raises every cell of a strip that the map can carry: plain ground, more than one cell off every road (the plateau's
  slope needs the cell between), outside the closed approach and clear of the second line. The seed draws nothing on
  them, and the erosion that roughens a drawn patch leaves them whole (`WriteTerrain`'s `authored` cells): a terrace
  is a cut step.
- **Write a strip two cells deep.** Round 65's sight rule closes a raised cell with two raised cells between it and
  the ring; in a strip of two every cell sees the road on both sides. With six rows of ground between two legs the
  rows are: plain, slope, terrace, terrace, slope, plain. The terrace's guns stand three and four cells from the legs,
  so a plain gun (reach 4 to 4.3) touches both and a gun on the terrace (reach x1.1) holds both: reach is bought with
  height.
- Checks (`LayoutChecks.CheckTerraces`, only where a map writes terraces): a terrace holds at least 6 raised cells
  (`TerraceLeast`), overlooks at least two legs of the road before the approach at a high gun's reach
  (`GroundGunReach` x `HighGroundReach`), and **every gate group has a terrace cell within that reach of one of its
  gates**. Thousand Steps asks `MinGateGroups = 3` (2 + 2 + 1).
- A forward gate stands at 35 to 75 % of the walk, and on a zigzag of three legs the first leg is the first 30 %: the
  first group of a terrace map stands on the stair down from the top step, not on the top step itself. Thousand
  Steps' first gate is the first cell the window allows, so the map as written is **not mirror-fair** (the mirror
  walks the road's other row and puts that gate a cell early): `RoundATests`' flip proof leaves terrace maps out as
  it leaves island maps out. A terrace map that is to be flipped needs that margin written in.
- Lay it out in text first: `dotnet run --project Tools/LayoutLab -- map C1_10` (`^` is raised ground). The tool
  compiles the level specs outside Unity; since the specs name `LevelEvent`, `Tools/LayoutLab/EngineStubs.cs` stands
  in for the two engine-side types.

### A level's event in its spec

`CampaignLevelSpec.Events` (round B built the mechanism, round C the first two):

- Sparkfield: `new LevelEvent(LevelEventKind.Lightning, 9, 0, cells)` with four cells, each a build cell in a kill
  zone (`RoundCTests` holds both: a cell nobody builds on is no event). Choose them after the map is drawn: a rock of
  the scatter may sit on the cell you had in mind.
- Thousand Steps: `new LevelEvent(LevelEventKind.Surge, 14, 16)`.
- A level whose surprise is an event and that has no nest writes no wave surprise (`WaveGrammarTests`).

### The family table in a searched plan

- The combat rules' family table (a beam on an energy body x1.5, an arc x0.5) was not in the pure balance model at
  all: the paper that judges a plan and the bot that plays it priced a Laser against a Core Wisp like any gun, so no
  searched plan ever built one. Since round C the model carries it (`EnemyStats.Family`, `TowerStats.FamilyFactors`,
  `WaveLoad.StreamFamilyLift` / `BossFamilyLift`) and **a plan reads it when its strategy says so**
  (`StrategySpec.ReadsFamilies` -> `LevelInput.ReadsFamilies`).
- Every strategy a search writes from now on reads it. A strategy file written before has no such field and is judged
  and played exactly as it was; the sensible bot and the archetypes do not read it either.
- **The wave ledger never reads it** (`LevelInput.ReadsFamilies` is false wherever waves are solved or bands are
  checked), so no stored wave, no calibration and no input hash moved.
- To give an old cell the new reading, search it again: `bash Tools/PlayTest/rPreA_search.sh "<node>" "<difficulty>"`.

### Making levels 9 and 10 again

Change `LevelSpecs.Crystal.07_10.cs` (or a tint in `ProjectGenerator.Tints.cs`: `Storm`, `Terrace`), then
`bash Tools/PlayTest/rA_compile.sh` and `bash Tools/PlayTest/stage.sh run ApplyRoundC.cs ApplyRoundC.Run`. Texts the
table lacks are printed; add them with `rA_table_add.py` (round C's are in `rC_table_lines.txt`). Then `RoundCTests`,
`RoundATests`, `LayoutTests`, `WaveGrammarTests`, `Round88hTests` (the start sums in `r88e_start_money_arg.txt`).
