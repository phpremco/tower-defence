# Level guide

Rules for building a level that plays fairly. A level is data (`LevelDefinition` plus its `LevelWaves` asset), generated from a
`CampaignLevelSpec` in `Editor/LevelSpecs/LevelSpecs.<Continent>.cs` (Crystal Plains from level 7 on:
`LevelSpecs.Crystal.<block>.cs`) by `ProjectGenerator.Templates.cs`; nothing here needs code. The validator (`LevelValidator`) and the EditMode tests
(`WorldContentTests`, `BalanceLedgerTests`) check the rules that can be checked.

## Roads and spawns

- One main road from the main gate to the base; side roads may join it. Every land spawn must reach the base.
- Roads are 74 to 141 cells long; a wide road (`RoadCorridor`) gets a second build row on the right of travel,
  and legs keep 5 cells between parallel runs and 3 to a plaza edge.
- Nests (ambush spawns in the field) join the road within the first 60% of its walk from the spawn, never next to the base itself.
- A nest group that decides alone whether a rift is used at all is authored, not drawn (round 74): a troop that comes out
  of the nests in ones and twos on a level with more than one nest for it names its nest (`Join(..., Nest, delay, nest: n)`,
  nest n of the level counted from 1; `SpawnGroup.Nest` in the wave data). The validator enforces it for walkers
  (`LevelValidator.SmallNestGroup`, 2). Bigger groups may draw: they average out over the nests. A level generator that
  places a rift as a lesson (the rift behind the first gate on Landing Site) writes the nest it means.
- Three to five gates per level, on straight road cells, spread over the walk; a second road gets a gate within a screen
  downstream of its junction. The pure `LayoutChecks` enforce all of this before an asset is written.
  The share of ambush creatures per difficulty is in the `DifficultyProfile`.
  (On a forward map, which is every level from Glass Meadows on, the rules of "Forward defence and defence in depth"
  below replace the junction rule and say where the gates stand; Landing Site is the one level still built on this bullet.)
- Every extra spawn point (second gate, pool, nest) is a second front the player must hold. Count the fronts
  before adding waves: two is normal, three is a hard level, four only in the second world.

## Forward defence and defence in depth (rounds 88i to 88s)

Remco's playtests of Shard Ridge. Round 88h: every ground gun stood in one block where the two roads had met, before the
last two gates near the base, and the gates far from the base were decoys. Round 88i moved the gates to the middle of the
roads and closed the whole last stretch: "the gates feel better, but once they are through I can do nothing". Round 88j
added a second line and halved a boss's bite on a gate; round 88k made the fronts even. Round 88l (Hard: "pretty good;
when all gates fall you can't do much anymore there, because from the plaza they go straight right, and you need one of
the four spots for air defence anyway") put real ground on the stretch to the base and carried the rules to the other
levels of the first continent. Rounds 88m to 88s added the front lean, written flight routes, the stop-and-strike rule
and the tuning lessons. These are the rules a map with forward gates follows (`LayoutSpec.Forward`, a
`ForwardDefenceSpec`). **Landing Site (C1_01) is not built this way and stays as it plays (Remco).** On a forward map the
rules replace "a second road gets a gate within a screen downstream of its junction" and "any two roads share a gate's
screen".

**The map**

- **Gates stand mid-road, in a group.** Every gate stands at 35 % to 75 % of its own road's walk (`MainGateShares`,
  `SecondGateShares`; `LayoutChecks.ForwardGateEarliest` / `Latest`), on a straight cell more than two cells from a turn,
  at least six walk cells from the next gate. The gates of one road stand together so one kill zone holds the walkers at
  each in turn and no gate stands alone as a decoy. A group may wrap a bend (Fault Line: two gates on the middle leg and
  one just past the turn on the last leg, the ground inside the bend sees all three). No gate near the spawn: a gate
  before 30 % of the walk is ground nobody defends.
- **A kill zone per gate group.** The ground within 4 cells of a group's gates (a ground gun's reach,
  `LayoutChecks.KillZoneReach`) holds at least 20 open cells (`KillZoneLeast`); it is kept free of liquid, plateau and
  drawn nests (`GateGround`, 6 cells). Mind the rows: the closed approach eats every cell within 4 of the last leg, so a
  track whose gates need ground on the side of the last leg lies at least 8 rows from it (3 open rows, 4 closed, and the
  road's own second row).
- **No gate near the base, and none on the stretch the roads share.** The approach is the last 18 % of the main road's
  walk and the same number of cells on every other road (`ApproachShare`). Roads that are fronts of their own meet at
  80 % of the main road or later (`ForwardJunctionEarliest`; all three two-road levels of rounds 88i to 88l meet at 91 %,
  nine or ten cells before the base), and no ground gun reaches two fronts' gates.
- **A second line, clearly smaller than a front, with real ground on the last stretch (round 88l).** The ground within a
  gun's reach of the approach is closed but for the second line (`ForwardDefenceSpec.SecondLine`, rectangles by two
  corners, and `EmergencySpots` beside the road before the base; a cell under two rectangles or under a spot counts
  once). It has two parts:
  - **a block on the stretch from where the roads meet to the base**, on the side away from the earlier legs, so its
    guns shoot what has come through and nothing that has not yet met its gates (Shard Ridge: nine cells south of the
    stretch, two more spots north of it). At least eight second-line cells reach the stretch, so two of them can hold
    sky guns (the flight routes end at the base) and the ground fallback is still a block of guns, not a pair
    (`Round88lTests.TheSecondLine_CoversTheStretchToTheBase_WithRoomForSkyGuns`);
  - **a pocket where the roads have met** (or, on a one-road map, beside the last column), outside every gate's kill
    zone, so one fallback serves every road.
  Together they hold **a quarter to a half of the smallest kill zone** (`LayoutChecks.SecondLineLeast` /
  `SecondLineMost`; Shard Ridge 19 against 39, 49 %), and **sixteen cells are enough whatever the zone**
  (`SecondLineEnough`: a one-road map's single group of four gates has a zone of 77 to 105 build cells, and a quarter
  of that would be a second front). A breach must hurt and leave a chance: what comes through can still be shot, with
  clearly less ground than in front.
- **A cleared ring round the base.** No pocket cell within 4 cells of the base (`LayoutChecks.BaseRing`); the base and
  its own turrets are the last line. (A base gun from the start is NOT part of the design: proposed in round 88k, not
  approved.)
- **Closed ground must look closed, and the second line must look like build ground.** The closed ground is
  `LevelDefinition.ClearedCells` (and the level's liquid where it may lie south of the base's road:
  `ForwardDefenceSpec.ApproachFlats`, "Sand" on Shard Ridge, "Stone" for Fault Line's rifts, "Water" on Crysium Vein):
  no tower, no rock, no build pad; dark cracked ground with a faint glow in the cracks and a thin lit rim where it meets
  build ground (`TerrainPainter.ShadeCleared`, `VisualTheme.ClearedTint` / `ClearedDarkening` / `ClearedCracks` /
  `ClearedCrackGlow`). The second line's cells are `LevelDefinition.SecondLineCells` and the painter draws each as a
  **foundation plate**: the colony's cool metal, a dark seam to its neighbours, a lit frame and four corner squares
  (`TerrainPainter.ShadePlate`; `VisualTheme.FoundationColor` / `FoundationBlend` / `FoundationGlow`). Thin pale
  outlines on dark ground (rounds 88j and 88k) did not read as "build here"; the lit frames read from the whole-map
  view. The ground shader darkens the albedo a great deal: judge a ground look in a still of the game camera, never in
  the baked picture.
- **Closed ground is rough by itself (round 88m)** (`VisualTheme.ClosedRubble`, `ClosedRubbleScale`, `ClosedShards`): low rock
  and splinters on every cleared cell, off the half of a cell that faces a road or build ground. Keep the scale low
  (the tallest piece under a creature's height); the second-line plates stay bare and are the brightest ground.
- **Nests.** A forward map closes or reserves most ground a drawn nest could take (three to five cells off the first
  half of the road). `ForwardDefenceSpec.Nests` authors nest cells, in the order of `LayoutSpec.Nests` (the seed draws
  the rest); an authored nest may lie in the closed ground. Keep a nest three cells from every gate
  (`LiquidGateClearance`) or its pool is dropped and the nest with it. A level whose script names a nest by number
  (a rear rift) authors its nests, so the number keeps meaning the same rift.
- The roads of such a map are authored in the spec (`ForwardDefenceSpec.Road`, `SecondRoad`); the seed still draws the
  unauthored nests, the terrain and the scattered rock (never on a second-line cell), and the flight routes of a
  one-road map. `LayoutChecks.CheckForward` and the validator hold the rules; `Round88iTests`, `Round88jTests` and
  `Round88lTests` hold them on the written levels. A level that has only one road gets a forward gate group and a
  second line, never a fake second front.

**Flight routes on a map of fronts (round 88n)**

- **They are written, not drawn** (`ForwardDefenceSpec.NorthAirVia` / `SouthAirVia`: the
  cells a route flies over between its corner of the map and the base). The rule, held by
  `LayoutChecks.CheckFlightRoutes` for every level that writes its routes:
  1. every route crosses a gate group's kill zone (within `KillZoneReach` 4 cells of one of its gates), and the two
     routes cross different groups;
  2. no ground a gun can stand on (open ground, the second line's cells, the spots before the base) covers both routes
     before the ring round the base (`BaseRing` 4 cells; a sky gun reaches `SkyGunReach` 5.5 cells, 10 % more from
     high ground). Inside the ring every route ends at the base, so that part is the base's own to answer.
  In practice: the north route flies the length of the long road's front, over its gates, then along the east edge
  down to the base; the south route follows the track over its gates and comes up the east edge. The two last legs
  are a straight north-south line through the base, so the block south of the stretch covers the south route only
  and the two spots north of the road reach neither route before the ring.
- **The script names the front under each route** (`WaveScriptSpec.AirRouteFronts`, north then south; `Round88nTests`
  holds it to the layout and the level asset). With it the raids are positional (`WaveGrammarRules.RaidLean`).
- **Writing or moving a route is a data-only change**: `stage.sh run ApplyRound88n.cs ApplyRound88n.Run` writes the
  flying paths of every level that authors them from the layout attempt the level was written from, and refuses a
  level whose roads or gates no longer match its spec. No relayout, no terrain bake. The terrain's bake hash reads
  every path, so the next full generator run bakes those levels' ground again (the same pictures).
- **The arena copies keep the routes they were copied with** (a boss fight has no raid).
- A one-road map keeps the routes the seed draws (Whistling Narrows): written routes belong to maps of fronts.

**The waves on such a map**

- **The split of every wave follows the fronts.** A map whose roads are fronts of their own sets
  `WaveScriptSpec.SplitFronts`: every wave comes down every road (`WaveGrammar.RoadsOn`).
- **Every front meets its share of every kind (round 88k).** The composer deals each kind over the roads by bodies:
  packs whole and first, loose bodies to the road that has had the fewest, the escort of a tank wave before its tanks.
- **A wave leans on one front at a time (round 88m).** `WaveGrammarRules.FrontLean` 0 / 0.10 / 0.20 / 0.30 of the
  walkers move off the even split, for `LeanRun` 3 / 3 / 2 / 2 leaning waves in a row on one road, then as many on the
  other. Never in the surprise-free opening, on a boss wave or on a wave whose roads the level wrote. A swarm takes
  half the lean (`SwarmLean` 0.5, round 88n) and a leaning wave is dealt by threat, the heaviest first. Where a
  difficulty leans, the flank surprise is gone. The HUD's next-wave preview shows a row per road and the heavy
  entrance is marked ("MAIN PUSH"); Voss calls the first swing once per save.
- **A map of fronts states the ground of each front** (`WaveScriptSpec.FrontGround`, build cells within four of
  each gate group, first road first). The front with less ground takes the lean times the ratio of the grounds.
  Re-count after every relayout (`r88l_numbers.cs`); `Round88mTests` fails when the numbers drift more than two cells
  from the level.
- **A walker walks in at `SplitFrontWalkers`** on a split map: it meets one front, never the whole defence. Per
  difficulty since round 88m: 0.6 / 0.6 / **0.73** / 0.6 (Hard 0.69 in round 88m, 0.73 since round 88s; a Psycho number
  of its own was tried in round 88l and did nothing, the walkers were not what broke Psycho). The model's
  `FrontEfficiency` (0.7) is how the ledger counts a gun on another front and is not the wave's size.
- **Raids are positional (round 88n).** The raids take turns leaning on a route, the first on the north route
  (`RaidLean` 0 / 0.10 / 0.10 / 0.20 of the flyers). A leaning raid rides a ground wave on the front under its route
  that is a share of a full wave per difficulty (`WaveGrammarRules.RaidGround` 1 / 0.7 / 0.75 / 1, round 88o), so a
  level whose raids come late (Fault Line: wave 15 of 16) does not have its heaviest ground wave under its last raid on
  Medium. A boss wave's flyers stay even. Flyers keep their size whatever the roads.
- **A boss walks in at `SplitFrontBoss` per difficulty (round 88l: 1, 1, 1, 0.85).** One front holds a boss with two or
  three gates and half the guns. The share comes off the formula bar only; the floor (the boss is the toughest thing its
  level has sent) stays, and `WaveFormulaTests.TheLastBoss_GrowsWithTheLevel` reads such a boss as the boss of a whole
  defence, as it reads a flying boss as a walking one.
- **Count the bosses.** Every boss is a breach risk on a map where a breach is costly. Shard Ridge lost its
  Psycho-only Brood Mother of wave 6 in round 88l: two bosses on Hard and Psycho, one below. The long levels 7 to 10
  have two bosses at most on every difficulty.
- **No reward for holding a gate.** Geometry has to make forward defence the smart play.
- **The air-raid alert is gone (round 88m, Remco).** The preview shows the flyers; the sky gun's coins are in the
  start money on Hard and Psycho (`StartMoneyRule`).

**Creatures that hurt guns (rounds 88n to 88r)**

- **A creature that hurts guns stops to do it** (`EnemyDefinition.GunStrikes`, `StrikeRest`). A flyer has its blows for
  its whole flight (round 88n); a walker has them per stop and walks on for its rest (5 s for the plated walkers, 4 s
  for a walking boss) before it may brace again. For the layout of a level this means:
  - a gun within the walker's reach of the road (a Cragback's slam 3.2 cells, a Shardback's or Stinger's sting 4, a
    Bulwark 1.6) slows that walker under the guns: each stop is one attack interval it stands still. A kill zone with
    its guns close to the road holds plated walkers longer than one that shoots from the second row;
  - the gun it stops at is the nearest one in reach, so the front gun of a kill zone takes the blows; a pack of six
    takes 18 (Cragback) to 72 (Shardback) health off a gun a cell beside the road when nothing shoots back, where it
    took 63 to 168 before.
- A creature's blow on a gun is told in its strike colour (`EnemyDefinition.StrikeColor`): warm only. Teal, blue and
  white-blue belong to the colony.
- **No creature attacks a drone (round 88r).** A drone is not in the level's `StructureRegistry`; nothing aims at it,
  stops for it or catches it in a blast.
- A difficulty may carry its own health factor for plated creatures that are no boss (`BalanceRules.PlatedHealth`,
  1 / 1 / **1.3** / 1; Hard 1.2 in round 88p, 1.3 since round 88r). It is a factor, not an exception per level, and the
  wave solver does not see it: use it to make a difficulty's armoured walkers tougher without recomposing its waves.

**Bosses and gates**

- **A gate takes half a level boss's bite** (`BalanceRules.BossGateShare` 0.5; the base takes the bite in full; a
  continent boss has its own gate powers). A creature of a boss's brood lands 0.4 of its bite on a gate
  (`BalanceRules.EscortGateShare`, round 88n); the base takes it in full.
- **Check a boss against a gate group, not against a gate**: `gates x 500 / (bite per second x structure multiplier x
  BossGateShare)` plus the walk between them must be longer than the defence needs to kill it. The brood counts on
  top: a brood of Wisps bites a gate for 11.7 a second each (a Skitter 2.7, a Cragback 8.9), before the brood's share.
- **A boss with a brood hides behind it.** Guns aim at the creature nearest its goal (round 88f), and a Brood Mother's
  brood runs ahead of her: a defence whose fire only just keeps up with the brood never touches her, she walks through
  the gate group in the time the gates take to fall, and the brood then swamps the base. Read "boss +Ns ... health A+B
  ahead N" in the trace: health that does not move while "ahead" grows is this. It is a cliff, not a slope (Psycho on
  Shard Ridge: no seed at x1, both seeds with the base whole at x0.9).

**The model, the search and the bots**

- A map with no gate on the shared stretch and a gate on every road is a **split map** (`LevelGeometry.Fronts`,
  written by `BalanceLedger.Geometry`): a gun counts for the fronts it covers (`FrontWeights`), the ground pressure of
  a wave is the worst front's (`FrontLedger`), the siege is fought per front (`Leak.ResolveFronts`), the spot ranking
  weaves the fronts and starts at each front's gate (`QueueFirst`, round 88k: road in reach alone put the guns in a
  bend of the approach and left the gate group bare). A map with a gate the roads share keeps its one defence gate
  and reads exactly as before.
- **The bots do not play the second line.** They build at the gates and put one emergency gun at the base when walkers
  already bite it (`GuardBesiegedBase`, when the purse allows). A bot loss on a forward map still reads "a front broke
  in this wave"; what a player can save with the second line is not in any bot number. The paper verdict of the plan
  search is far too kind on Psycho of a split map (30 of 30 strategies "hold" where none won as played): it knows
  neither gun wear nor the brood rule above. Bots also do not read a lean and overrate a person against raids.

**The levels built this way (gates as shares of their own road, kill zone in build cells)**

| Level | gates | kill zone | second line | roads meet |
| --- | --- | --- | --- | --- |
| Glass Meadows | 36 / 56 / 62 / 71 % | 105 | 19: pocket 8 west of the last column, block 9 south of the stretch, 2 spots | one road |
| Shard Ridge | 52 / 57 / 63 %; south track 38 / 50 % | 53; 38 | 19: pocket 8 west of the plaza, block 9 south of the stretch, 2 spots | 91 %, 10 cells before the base |
| Fault Line | 51 / 57 / 73 % (the bend); south track 36 / 49 % | 60; 33 | 15: pocket 4, block 9, 2 spots | 91 %, 9 cells |
| Quartz Flats | 44 / 50 / 61 / 66 % (two columns) | 77 | 19: pocket 8 east of the last column, block 9 north of the stretch, 2 spots | one road |
| Crysium Vein | 50 / 55 / 61 %; south track 36 / 48 % | 61; 38 | 19: pocket 8 west of the plaza, block 9, 2 spots | 91 %, 10 cells |
| Whistling Narrows (round A, flipped) | 38 / 44 % and 59 / 66 % as played (two groups) | 37; 49 | two pockets south of the last leg | one road |
| Prism Causeway (round A, islands) | 3 + 2 on the bridgeheads | 43; 28 | 5 + 4 | 4 cells before the base |
| Sparkfield (round C) | 40 / 46 % and 58 / 74 % (two groups) | 36; 64 | a pocket north of the last leg and one south of it | one road |
| Thousand Steps (round C, terraces) | 35 / 41 %, 50 / 54 %, 74 % (three groups) | 52; 57; 33 | see STATUS, "Round S5 C" | one road |

**Landing Site is not** on this layout: its gates stand at 13 %, 87 % and 93 % of the road, so two of the three
are the last thing before the base and a breach there is the base at once (a Hard trace: the base went from 700
to 62 in ten seconds, bitten by 26 Cragbacks and 52 Skitters, with the boss still halfway down the road). A forward
gate group and a second line would give it the same "a breach hurts but leaves a chance" as the others. Remco's call.

**Tuning such a level (rounds 88l to 88s)**

- **Read a two-seed bot table as "can be won", never as a ladder.** Results are decided in the last waves, all or
  nothing, and flip between neighbouring settings (Fault Line lost Medium with EASIER waves; Crysium Vein won Psycho at
  scalar 0.79 and never at 0.72).
- **Start money is the lever for a cell; the level's scalar is not a lever for a boss-wave loss** (the boss keeps its
  formula bar whatever the scalar, and the adaptive strategies seem to buy less against softer walkers).
- **Mind an early raid.** Fault Line's Hard has its first raid in wave 3: the opening has to buy a sky gun AND a gun
  on each front, or the strategies leave the south track bare and lose in wave 4.
- **An arena that borrows the map has needs of its own.** Arena_Ruins puts its ruin gate north of Fault Line's first
  leg: that leg stays two rows off the top edge.
- **The sensible bot's break-even is the yardstick that carries from one level to the next (round 88s).** Play the
  sensible rung at x0.8 / 0.9 / 1 (/ 1.12) of the creatures' health and read where it stops winning two seeds of three.
  Shard Ridge, the level Remco judged: Medium holds every multiple ("felt right"), Hard breaks between x0.9 and x1 ("JUST a
  tiny bit too easy" at that reading, with the skilled bot winning at about 90 % base). A level whose sensible bot
  wins Hard at x1 is softer than Shard Ridge; one whose sensible bot loses Medium at x1 is harder. (Since round C4 the
  bar for Hard is stated on the sensible bot outright: see "Hard on the sensible bot, and thinning a crowd".)
- **The searched strategies are not a reference on a one-road map.** On Landing Site and Glass Meadows they lose
  Medium in the boss wave where the sensible bot wins it with the base whole. Read those two levels on the sensible
  rung; read the maps of fronts on both.
- **A one-road level is all or nothing.** On Glass Meadows every won run kept the whole base and every lost run fell
  in the last (boss) wave, on every difficulty. "Base under 85 % on a win" cannot be met there by tuning numbers;
  it is a property of four gates on one road with a closed approach. A lost seed among won ones is the tension such
  a level can show to a bot.
- **A new plan search can lose a cell's winner.** The search numbers its plans from 1 and drops the old ones; the new
  set is not always better as played (Landing Site Psycho: the old plan won every seed whole, none of the new five
  won one). Keep the proven plan beside the new ones: `bash Tools/PlayTest/r88s_keep_plan.sh <old plans folder>
  Level_C1_03_2_strategy4` copies it in as `strategy14`. The picks batch then chooses between old and new.
- **Start money does not move a boss-wave loss on Landing Site.** Hard at 230 instead of 200: the sensible bot lost
  every seed at x0.85 and x0.9 as well (at 200 it won two of three at x0.8). The level's last wave decides it; the
  levers there are the boss rules (`BossDifficulty`, `PlatedHealth`), which are every level's.
- **A level that is soft on Medium, Hard and Psycho alike wants its scalar, not three start sums.** Quartz Flats
  0.82 -> 0.93 and Glass Meadows 0.88 -> 0.95 (`wave_tuning.txt`); then the one cell that still stands out gets its
  start money. Quartz Flats' sensible bot lost Medium's last wave from 0.96 up: the scalar's ceiling is where
  Medium's sensible bot stops winning every seed.

Start money on a forward map: see "Start money and the level ladder" at the end of this guide.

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

### Drone energy and a level's start energy

- **Drones cost drone energy, never money (round 88t).** A level has a second store (`Game.Economy.DroneEnergy`): it
  starts at the level's start energy, gains 0.5 a second from the moment the first wave starts and 10 when a wave has
  come out in full, and holds at most 250 (Psycho: 0.75 a second and 15 a wave). Repair drone 100, harvest 150,
  attack 150. The numbers are `BalanceRules.DroneEnergy*` written into the `DifficultyProfile` and the
  `DroneDefinition`s (`ApplyRound88t`). It is not the upgrade screen's Power, which is kept between levels. The
  harvest drone's load is 6 coins.
- `CampaignLevelSpec.StartEnergy` (Easy to Psycho) is written into `LevelDefinition._startEnergy`;
  `StartEnergyRule.For(level, difficulty)` is the one place the figure is made (the level's own entry wins, else the
  difficulty's, 0). A spec without it leaves the level's list alone.
- Levels 7 to 13 must pay for the first repair drone by wave 4 on Medium, levels 14 to 19 by wave 3 (S5 1.3): 50 does
  it on levels 7 to 10 (`RoundATests` and `RoundCTests` hold the wave through `WaveTiming.FirstDroneWave`). Without
  start energy the repair drone is there in wave 5 or 6 on Medium (levels 2 to 6, round Pre-A's reckoning by the
  game's own wave clock; round 88t's "wave 4 or 5" was a wave early).

### The look per level

- `CampaignLevelSpec.Tint` names an entry of `ProjectGenerator.ContinentTints` (a table since round A; it was a
  switch). `Canyon` (rust-violet rock, low warm side light, dust on the wind), `Prism` (near-black water,
  bright cool light, the highest bloom), and since round C `Storm` (indigo ground, pale yellow light from high up,
  drifting sparks) and `Terrace` (slate-blue ground, cold white light, cyan plateau outlines).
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

## Levers and events of S5 (round B)

### A level's early boss: `EarlyBossShare`

- `WaveScriptSpec.EarlyBossShare` (Easy to Psycho; one by default) is the share of its formula bar a boss walks in with
  **when it comes before the level's last wave**. The floor is not moved by it (a boss stays three times the toughest
  walker its level has sent) and the last boss keeps its whole bar, so `WaveFormulaTests` keep holding "a boss grows
  with the difficulty and with the level".
- Use it for a cell its second boss decides. The sign in a trace (`PR_KEEPTRACE=1`): the `boss +NNs` lines of the early
  boss run on for a hundred seconds with its body barely touched, `ahead`/`behind` in the dozens (the guns shoot what
  is nearest the base, so a slow boss walks behind its own crowd) and the gates count down. Start money does not move
  such a cell. In play the sign is the HUD's "<name> still alive" several waves on (see "The HUD's boss line").
- Set today (Hard / Psycho; the levers of every long level are in the table under "Hard on the sensible bot, and
  thinning a crowd"): Glass Meadows Hard 0.8 (its floor lies at 0.713 of the formula), Whistling Narrows 0.8 / 1.25,
  Prism Causeway 0.7 / 1, Sparkfield 1.0 / 1.5, Thousand Steps 1.6 / 1.85. After a change:
  `bash Tools/PlayTest/stage.sh run ApplyWaves.cs ApplyWaves.Run`, then a plan search of the cell and a batch.

### A boss that can be a level's boss

Every level boss must hurt a gun from `CombatRules.BossReach` (4 cells; `Round88bThreatTests`). Three ways exist: a
volley power (`BossVolley`), a ranged attack style (Sting, Bolt), or since round B the **rolling slam**
(`AttackStyle.Shockwave`, reach 4.5): a walker's braced blow on one gun (`WalkerStrikes`, with a tempo of its own:
seconds per stop and the wind-up within it). The Roller King uses it: 22 on one gun, 1.6 s wind-up of a 2.8 s stop,
5 s of rolling before the next. A roller with this style curls up and spins on the spot over the wind-up (view only).

### Level events: `LevelEvent`

Data on the level (`LevelDefinition._events`, written from `CampaignLevelSpec.Events`; cells as the map is written, a
flipped map mirrors them). The pure `LevelEventSchedule` runs them; the level controller applies what lands; views
and the HUD listen to `LevelContext.Events`.

- **Lightning** (`LevelEventKind.Lightning`, level 9): `new LevelEvent(LevelEventKind.Lightning, fromWave: 9, toWave: 0,
  cells)`. Every wave of the span one cell is marked (the cells in turn), `Delay` seconds after the wave starts; the
  strike lands `Seconds` (2) later. Guns within `Radius` (1.5 cells) fall silent for `Amount` (3 s); a gun whose
  damage type is `Feeds` (Arc: the Tesla, the Storm Rifle) fires `FeedRate` (1.5) times as fast for `FeedSeconds` (6 s)
  instead. Gates, the base and health are untouched. Put the cells where a player wants to build: beside a bend, in a
  kill zone; a cell nobody builds on is no event.
- **Surge** (`LevelEventKind.Surge`, level 10): `new LevelEvent(LevelEventKind.Surge, 14, 16)`. The waves after the
  first of the span start the moment the wave before has sent its last creature out (no countdown); the HUD's countdown
  line counts the creatures on the field ("SURGE  N contacts") and the music stays on the heavy loop.
- The wave numbers above are those of the first, short versions; when a level is lengthened its events move with the
  length (since round C2: lightning from wave 12 on Sparkfield, the surge at waves 28 to 30 on Thousand Steps;
  `RoundCTests` names them).
- `LevelDefinition.OnValidate` warns about a span past the last wave, a cell off the map, a lightning without cells.
- Try one on any level from the stage: `WAVES=1 NAME=lightning PROBE=rB_lightning.cs bash Tools/PlayTest/rB_stills.sh`.

### Wide Slash

`HeroPerkDefinition`: `_meleeTargets` (3), `_meleeReachMultiplier` (1.25), `_extraTargetShare` (0.6). A level grants it
as `RewardHeroPerk = "Perk_WideSlash"` (level 9 in the spec). The ledger counts it only in a crowd and only once owned
(`HeroStats.BladeBodies`).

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

- Sparkfield: `new LevelEvent(LevelEventKind.Lightning, SparkfieldFirstStrike, 0, cells)` with four cells, each a
  build cell in a kill zone (`RoundCTests` holds both: a cell nobody builds on is no event), from wave 12 of 26
  (wave 9 on the short level of round C). Choose them after the map is drawn: a rock of the scatter may sit on the
  cell you had in mind.
- Thousand Steps: `new LevelEvent(LevelEventKind.Surge, StepsSurgeFrom, StepsSurgeTo)`, waves 28 to 30 of 36 (14 to 16
  on the short level).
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
- Where nothing holds on paper the search also writes its best strategy without its favourite gun
  (`StrategySearch.WithoutFavourite`): the paper cannot rank guns on a cell it calls lost (Glass Meadows Hard was won
  by that fourth plan).
- A searched strategy carries at most four kinds of gun once the player owns five or more
  (`BalanceRules.PlanTowerTypeCap` 4, round Pre-A): one gun for every role the level's creatures ask for, the places
  left filled from its other guns.
- To give an old cell the new reading, search it again: `bash Tools/PlayTest/rPreA_search.sh "<node>" "<difficulty>"`.

### Making levels 9 and 10 again

Change `LevelSpecs.Crystal.07_10.cs` (or a tint in `ProjectGenerator.Tints.cs`: `Storm`, `Terrace`), then
`bash Tools/PlayTest/rA_compile.sh` and `bash Tools/PlayTest/stage.sh run ApplyRoundC.cs ApplyRoundC.Run`. Texts the
table lacks are printed; add them with `rA_table_add.py` (round C's are in `rC_table_lines.txt`). Then `RoundCTests`,
`RoundATests`, `LayoutTests`, `WaveGrammarTests`, `Round88hTests` (the start sums in `r88e_start_money_arg.txt`).

## A level's walkers per difficulty and long levels (S5 round C2)

### `WalkerShare`: when Hard plays lighter than Medium

- The shared formula gives Hard softer walkers than Medium that pay more (0.57 to 0.67 of Medium's health per kill
  coin on every level). Hard is harder through the gates (structure damage, gun wear) and its second boss. **A map on
  which the defence stands before the first gate and kills everything there has no Hard**: check a new one-road map
  with the health ladder of the sensible bot on all four difficulties before tuning anything
  (`bash Tools/PlayTest/r88s_batch.sh <name> "C1_NN" "0 1 2 3" "1,1.25,1.5,1.75,2,2.5" "sensible"`); the multiple a cell
  flips at must fall from Medium to Hard.
- The level's own answer is `WaveScriptSpec.WalkerShare = new[] { 1f, 1f, hard, psycho }` in its spec: the level's
  scalar per difficulty. `DifficultyScale` stays frozen (1.23 / 1.634 / 1.074 / 1.38, pinned by
  `PreATests.DifficultyScale_IsFrozenForS5`) and no other level moves (a level without a share stores one
  scalar as before). Bosses are not moved by it.
- **Walkers alone may not move a cell**: on Thousand Steps Hard x2 and x2.3 changed nothing. If the second boss dies
  before the first gate, raise it too (`EarlyBossShare` above one); that was the lever with the bite.
- Order of work that held: the level's scalar for Medium, then Hard (walkers, then the early boss), then Psycho
  (the same, then start money). After a spec change: `rA_compile.sh`, `stage.sh run ApplyRoundC.cs ApplyRoundC.Run`,
  the plan search of the changed cells only (`rPreA_search.sh "8" "3"`), the batch. The input hash does not hold a
  level's scalar: no re-stamp is needed for a share (it is for start money).

### A long level (24 to 36 waves)

- Remco, 2026-11-27: "waves up to 60 are fine". Levels 7 to 10 were built short (15, 17, 16 and 20 waves) and are
  long now: Whistling Narrows 24, Prism Causeway 28, Sparkfield 26, Thousand Steps 36.
- The ramp is by phase: a longer level is not tougher per wave at its end, it is **richer in total** (more waves pay
  more), so the same scalars play easier. The scalar moves with the wave count: see "The length rule" below.
- Write the rhythm as several climbs (build-up, a mid peak, a breather, a late peak) and move the events, the raids
  (`AirWaves`) and the second boss with the length; keep raids off the boss waves and off a surge. `RoundCTests`
  names the waves of the lightning and the surge.
- A batch run of a 36-wave level takes about twice as long as a 20-wave one.

## Balancing a long level (S5 round C3)

- **How much the scalar rises with length** is the length rule now (round C5, below); rounds C3 and C4 gave its four
  data points.
- **Order of work that held** (about 25 minutes a full step, 5 minutes for one cell):
  1. The first guess of the length rule, then the sensible ladder on all four difficulties. Medium's scalar goes one
     step up until it still wins every seed with 97-99 % of the base.
  2. Hard and Psycho through `WalkerShare` in absolute terms (scalar x share): when the scalar rises, lower the shares
     so the product moves by what the ladder says, not by the scalar's ratio.
  3. `EarlyBossShare` last, in small steps (1.12, not 1.5): on Sparkfield 1.25 already lost the cell.
- **The ladder overstates a scalar** on Hard and Psycho: the probe's multiple also grows the bosses, the scalar does not.
- **Cliffs**: on a one-road map whose defence stands on one leg a cell is held whole or lost whole within 4 % of
  walker health. Do not hunt the exact edge; ship a measured point and say so in the pin's text. (Round C3 shipped
  "the best plan wins two seeds of three"; since round C4 that is Psycho's bar, and Hard is set on the sensible bot.)
- **A searched plan can be blind to walkers** (Thousand Steps Hard: whole at 2.3, 2.4, 2.6) while the plain bot falls off
  between two neighbours. Set such a cell on the plain bot and leave the plan's side to start money.
- **Only the changed cells** need a new search (`rPreA_search.sh "8,9" "2,3"`); an unchanged cell replays identically.
- **Stills of an event in play**: `OUT=Logs/<round> bash Tools/PlayTest/r88_shots.sh c109 8 1 "eval:skip_wave.cs"
  "skip:10" "step:330" "shot:mark|cell:29:7 1.3 hud"` (the first skip lands on wave 2; the stage steps 0.02 s a frame,
  so a strike with a 6 s delay is marked 300 frames after its wave starts and lands 100 later). Start the stage's
  editor with `TD_STAGE_GRAPHICS=1`.

## Hard on the sensible bot, and thinning a crowd (S5 round C4)

- **Hard is calibrated on the sensible bot** (curator, 2026-11-27, after Remco fell on Sparkfield Hard at a point where
  the bot won two seeds of three): target "wins every seed, some of the base lost on some seeds". A searched plan
  keeping the base whole there is fine. Psycho stays on the plans (skilled wins two seeds of three or more).
- **`WaveScriptSpec.Crowd`**: `Crowd = new[] { Crowd(19, 22, Hard, Hard, 0.7f) }` spends 0.7 of the budget of waves 19
  to 22 on Hard. Fewer heads and less kill money, the same health per creature, bosses untouched. Use it where the
  complaint is numbers against affordable guns, or to thin the boss's own wave and the waves behind it when a cell is
  all or nothing on the second boss (Prism Causeway Hard: 13-18 at 0.6). `WalkerShare` below one is allowed for Hard.
- **A cliff level takes its base loss from raids**: `AirRaidScale` per difficulty (Whistling Narrows 1.5 on Medium and
  Hard) cost 2-4 % of the base on Hard without losing a seed, where 3 % more walker health lost the cell.
- **Keep a raid three waves or more before the second boss**: the sky gun it asks for is paid by selling a ground gun.
- **A lengthened level**: the length rule below. Early heavy waves of a long level are over in seconds: a default
  rift group after them can break the grammar's 16 s of silence (keep the wave free with an empty
  `Surprise(wave, 0, Psycho)`), and a leaning wave needs enough bodies to be dealt unevenly (raise `Budget`).
- **The step scripts of the round** (`TowerDefenseWorkers/rC4/`): `apply.sh` (compile, levels 7-10), `sb.sh <name>
  "<nodes>" "<diffs>" "<keys>" "<batch diffs>"` (search + batch + table; 5 workers when the open editor is stopped,
  else 2), `tests.sh <classes>` (EditMode on the stage with the failure texts), `wait.sh <name>`.

The levers of the long levels as shipped (rounds C4 and C5; the truth is the spec, `LevelSpecs.Crystal.07_10.cs`, and
`wave_tuning.txt`):

| Level (waves) | Scalar | `WalkerShare` E/M/H/P | `EarlyBossShare` H/P | Other |
| --- | --- | --- | --- | --- |
| Whistling Narrows (24) | 1.47 | 1 / 1 / 1.33 / 1.38 | Pack Alpha (wave 12) 0.8 / 1.25 | raids x1.5 on Medium and Hard (`AirRaidScale`) |
| Prism Causeway (28) | 1.85 | 1 / 1 / 0.85 / 1.1 | Roller King (wave 14) 0.7 / 1 | Hard waves 13-18 at 0.6 of their crowd; first raid at 9 |
| Sparkfield (26) | 1.5 | 1 / 1 / 1.0 / 1.6 | Core Wisp (wave 14) 1.0 / 1.5 | Hard waves 19-22 at 0.7 of their crowd |
| Thousand Steps (36) | 2.1 | 1 / 1.08 / 1.5 / 2.6 | Roller King (wave 18) 1.6 / 1.85 | |

## Lengthening a level, and the roster a cell is measured with (S5 round C5)

### The length rule (accepted by the curator, 2026-11-27)

When a level gets more waves, its level scalar (`wave_tuning.txt`, the level's line; `WaveScriptSpec.TargetScale`) moves
with the wave count. A longer level pays more kill money in total, so the same scalar plays easier.

1. **First guess: new scalar = old scalar x (new waves / old waves).** Write it, apply the level (`ApplyRoundA` /
   `ApplyRoundC`, never the full generator), leave `WalkerShare`, `EarlyBossShare`, `Crowd` and start money as they were.
2. **Then the ladder, always.** Sensible bot, seeds 1-3, the multiples x1 / 1.25 / 1.5 / 1.75 / 2 on every difficulty
   (`r88s_batch.sh <name> "<key>" "0 1 2 3" "1 1.25 1.5 1.75 2" sensible`). The first guess is a starting point, never a
   number to ship unmeasured: the four levels it comes from landed at 0.71, 0.93, 1.07 and 1.15 of it.
3. **Read the ladder per difficulty.** Medium: the scalar is where the sensible bot still wins every seed with nearly all
   of the base (the multiple one step under its first loss tells how far the scalar may go). A level that loses a seed
   one small step above "whole" is a cliff (Whistling Narrows): stop there and take base loss from raids
   (`AirRaidScale`), not from more walker health.
4. **Then the difficulties on the level's own levers**, in this order: `WalkerShare` (Hard on the sensible bot: wins
   every seed, some base lost; Psycho on the searched plans: the best plan wins two seeds of three or more),
   `EarlyBossShare` (a cell that is all or nothing on the second boss), `Crowd` over a stretch of waves, start money
   last (it needs a new pin line). `DifficultyScale` stays frozen.
5. **Re-search the plans of every cell whose data moved** (`rPreA_search.sh "<nodes>" "<difficulties>"` after backing
   up `Plans` and `skilled_picks.txt` outside the project) before reading "the plans".

The four data points (round C4, section 5 of its status text):

| Level | Waves | Scalar shipped | Shipped over the first guess |
| --- | --- | --- | --- |
| Whistling Narrows | 15 -> 24 | 1.3 -> 1.47 | 0.71 (a cliff map; its short scalar was never a measured Medium point) |
| Prism Causeway | 17 -> 28 | 1.05 -> 1.85 | 1.07 |
| Sparkfield | 16 -> 26 | 0.8 -> 1.5 | 1.15 |
| Thousand Steps | 20 -> 36 | 1.25 -> 2.1 | 0.93 |

### The roster of a cell: a first-time player's

- **No cell owns the weapon its own level rewards**, on any difficulty: `Progression.OwnsRewardOf` (a reward is owned
  from the next level in campaign order on). The paper player (`Progression.StateAt`, so the plan search and
  `PlanEvaluator` through `CampaignModel.InputFor`), the counter table (`CounterAffordability.OwnedTowers`) and the bots
  (`BalanceProbeTests.OwnedTowers`) share it. Until round C5 a Hard or Psycho cell owned its level's reward (round 22f:
  "cleared on Medium first"); the game lets anyone start a level on Hard, so the cell must hold without it.
- **`_availableTowers` is the continent's whole roster on every level, by design** (`ProjectGenerator.Templates`): the
  game filters it by the save (`LevelBootstrapper`: `ProgressService.IsTowerUnlocked`), so the bar never shows a weapon
  the player has not been handed. Seeing the reward weapon in a level's list is therefore not a bug; a bot building it is.
- **Consequence for a level that hands out a weapon**: its Hard and Psycho cells are measured without that weapon. A
  level whose own reward is its answer to something (a sky gun on a level with raids) must offer another answer.
- The own-level research and hero perk of the lower clears are still part of the Hard and Psycho player (round 22f);
  only the weapon changed.
- The developer switch "open all levels" does not unlock weapons: a save that skips ahead plays later levels with
  fewer guns than the balance assumes.

### The HUD's boss line

BOSS shows only on the wave that brings a boss (`LevelContext.BossWave`). A boss that outlives its wave is named beside
the plain wave count, in the warning colour ("Wave 21/26  ! Core Wisp still alive", `LevelContext.LingeringBoss`,
`hud.wave_boss_alive`), until it dies. So "a boss on wave N" in a play report is now reliable; "X still alive" several
waves on is the signal to lower `EarlyBossShare`. (Until round C5 the HUD read BOSS while any boss was alive, so a
report of "a boss wave" on a wave without one meant the second boss had outlived its wave.)

## Bosses

- **Bosses come through the main gate by default**, with the other creatures, so the towers built against the
  wave also fight the boss. This is the rule for the whole first continent (Crystal Plains).
- A separate boss entrance (a pool or the open ground, `BossEntrance.Kind` other than `Gate`) is allowed only when
  at least one of these holds, and the level description says which:
  - it is a late level (second world or later), where the player arrives with stronger permanent upgrades;
  - the level pays clearly more money per wave, so a second defended front is affordable;
  - the road is simple (one road, at most two fronts), so the boss lane is the only extra.
- A boss that regrows armour must stay beatable with the level's own roster: the ledger counts health plus armour
  once, so regrowth is tuned by hand and kept small (see the Crystal Warlord and Acid Empress history in STATUS).
- Boss waves pay for the losses they cause: a boss pays one and a half times the kill money of its threat (`BossRewardFactor`).
  Kill money is the same on every difficulty; the difficulty's reward multiplier pays research, not money.
- Bosses are per difficulty (`BossSpec.MinDifficulty` in `WaveScripts`): every difficulty keeps the level's bosses,
  Hard adds one boss wave and Psycho another, by turning an ordinary wave into a boss wave. The way in is per boss
  and per difficulty too (`BossSpec.Routes`: main gate, second road, or the level's own entrance, written as
  `SpawnSource.Entrance`). The first world stays on the main gate everywhere (`WorldContentTests`).
  On a forward map count the bosses (above): Shard Ridge and the long levels 7 to 10 have two at most on every
  difficulty, the second on Hard and Psycho only.
- Every level boss must be able to hurt a gun from 4 cells ("A boss that can be a level's boss"), takes half its bite
  on a gate ("Bosses and gates") and may walk in early on a share of its bar (`EarlyBossShare`). A level boss's health
  per difficulty is `BalanceRules.BossDifficulty` 0.7 / 1 / 1.22 / 1.8 (Hard 1.22 since round 88p).

## Waves

- Wave count and bosses differ per level; never one fixed number. The script sets the crowd (`Budget` to
  `FinalBudget`); the wave solver sets how tough each wave's creatures are (Docs/BALANCE.md). Never hand-tune a wave's
  health multiplier: change the script or the rules and regenerate. Bosses are species bosses of the creatures that
  appear in that level, the Hive Queen only at the end of the world.
- Since round 87 the solver is a formula with one scalar per level (`Tools/PlayTest/wave_tuning.txt`;
  Docs/WAVE_GRAMMAR.md, "The solver"). A level's own levers on top of it, all in its spec: `WalkerShare` (the scalar
  per difficulty), `EarlyBossShare`, `Crowd`, `AirRaidScale`, and its start money. `DifficultyScale` is frozen for S5.
  Levels 1 to 6 have 12 to 18 waves; the long levels 7 to 10 have 24 to 36 (Remco: up to 60 is fine).
- Difficulty adds air; the easy script of a level must be holdable with the starting roster. Every cell is measured
  with a first-time player's roster ("The roster of a cell").
- After any change to a weapon, a creature or a wave, run the balance model: `dotnet run --project Tools/BalanceLab --
  solve` (or in Unity: regenerate, then `unity command run_tests --mode EditMode --filter BalanceLedgerTests --timeout
  300`) and read `Tools/PlayTest/balance_ledger.txt`. Every wave must stay inside its difficulty band.
- Fronts: the model counts a second road that meets the main road late (less than 35% shared trunk) as a separate
  front whose towers work at 70%. A nest or pool whose creatures join with little road left meets less defence. Gates
  on the trunk hold the queue and give the towers extra time. All of it comes from the map (`LevelShape`).
  A split map (no gate on the shared stretch, a gate on every road) is read per front since round 88j ("The model,
  the search and the bots").

## Look

- Impact effects are data: one `ImpactVfxDefinition` per kind of blast in `Data/Vfx` (flash, shock ring, sparks,
  smoke, shards, light, camera shake) and the `VfxLibrary` that maps projectile styles, the mine, the death burst
  and the boss pulse to them; a path object may carry its own definition (`_impactVfx`).
- Quality profiles: `PcPlatformSettings` (High) and `SwitchPlatformSettings` (Low: softer bloom, no mist, no
  tilt-shift, half the particles), chosen by the `_lowQuality` flag on the Boot scene.
- One `VisualTheme` per level: palette, light, fog, bloom, ambience kind. Water, bog and lava cells in the terrain
  drive their own loops and particles; the theme's ambience kind adds wind or a lava bed.
- Terrain textures per level live in `Art/Terrain/Level_<Name>_albedo.png` and `_emission.png`.

## Checklist before a level ships

1. `LevelValidator` passes (roads reach the base, build spots valid, every referenced asset present).
   Since round 88a it also holds the spawn clearance: no cell on a nest's opening (the nest's cell and its eight
   neighbours), a route gate's mound or an air gate's pod is a build cell, and no mining node lies there
   (`SpawnClearance`, read by `BuildGrid`; a level generator need not block these cells itself, but it must not put a
   mining node on them and must leave enough build cells round each gate once they are gone).
   A forward map also passes `LayoutChecks.CheckForward` (and `CheckFlightRoutes`, `CheckTerraces` where it writes
   routes or terraces).
2. Boss entrance follows the rule above.
3. Ledger inside its bands on all four difficulties.
4. Play the level once on Medium from the menu: towers survive a boss wave, the money after it allows a rebuild.
5. The level's cells read within a step of their targets and the ladder holds against the level
   before it, or the report says where not and why ("Start money and the level ladder").
6. The bars as played by the bots at x1, seeds 1 to 3, with a first-time player's roster (since round C4): Easy and
   Medium the sensible bot wins every seed; Hard the sensible bot wins every seed with some of the base lost on some
   seeds; Psycho the best searched plan wins two seeds of three or more. A cliff level says so in its pin's text.
7. From level 7 on: the first repair drone is affordable by wave 4 on Medium (levels 14 to 19: wave 3).

## Stone and teasers (S4)

- **Rifts** (`TerrainKind.Rift`, element `Stone`) are written by a spec's terrain share `TerrainShare("Stone", share)` and
  hold stone nests (`NestCount("Stone", n)`). A rift cannot hold a tower and is spawn terrain, like a liquid. Stone
  creatures are heavy and slow and carry no armour before level 11 of Crystal Plains (the armour story).
- **Teasers:** in the last third of the level, never on a boss wave, the same count on every difficulty, a species that is
  not one of the level's troops, with a `FirstSighting` dialogue (`TeaserTests`), killable with the level's own roster.
- **Air before the Flak:** no flyer on any difficulty before the level after the one that grants the Flak
  (`Continent1ContentTests`).

## Start money and the level ladder (round 88h)

- A level's start money per difficulty is the shared rule's sum (`StartMoneyRule.Shared`: the level's starting money
  times the difficulty's multiplier, plus the sky gun on Hard and Psycho when the level has air raids) unless the
  level sets its own (`LevelDefinition._startMoney`). The level's own sum is the lever for what its map and script
  add or take; shared ratios and waves are not touched for one level (Docs/WAVE_GRAMMAR.md, "The level ladder").
  The sums as they stand are `Tools/PlayTest/r88e_start_money_arg.txt`; why a cell has its sum is in
  `Tools/PlayTest/start_money_pins.txt`.
- **A new level:** the generator writes an estimate from the map (shortest ground road against the main road, how far
  down that road its first gate stands) and the script (share of air raids) into a level asset it creates
  (`StartMoneyEstimator`, weights in `Tools/PlayTest/start_money_estimate.txt`). Then measure it and let
  `Tools/PlayTest/start_money.py` set the sums against the ladder; never keep a sum that was not measured.
- **The ladder:** per difficulty a level reads at or a little above the level before it (at most one ladder step
  harder, at most half a step softer); a level that brings a new tower may stand one step more. Check with
  `python -I Tools/PlayTest/level_ladder.py <records>`.
- A level whose own sum would leave 0.6 to 1.6 of the shared rule's sum has a map or script question (or a level
  scalar that is off), not a purse question.
- **Two fronts ask for two openings (round 88j):** on a map of fronts the level's start money must buy the roster's
  opening on every front on every difficulty (Shard Ridge Medium went from its own 140 back to the shared rule's 240),
  and still sit on the ladder of its neighbours (`level_ladder.py`, `start_money_pins.txt`).
- **Start money is the level's own lever for one difficulty (round 88o).** The level scalar (`wave_tuning.txt`) moves
  all four difficulties; when Medium is right and Hard or Psycho read easy, move that cell's start money
  (`r88e_start_money_arg.txt`, `Round88eStartMoney.Set`) and write the pin with its date and whose number it is
  (`start_money_pins.txt`). On the long levels it comes last, after `WalkerShare`, `EarlyBossShare` and `Crowd`
  ("The length rule").
- **Start money is a cliff on Hard and Psycho, measure both sides (round 88s).** Fault Line Hard (walkers 0.73): 400
  no run won (0 of 21), 440 the sensible bot won two of three and a strategy won whole, 420 lands between (after the
  drone energy of round 88t the same cliff lies between 370 and 400, and the cell stands at 400). Glass Meadows
  Psycho: 660 nothing (round 88l), 700 to 800 whole. Move twenty at a time and play both neighbours.
- **The ladder since round 88l:** the levels were relaid, the waves and rules moved and the drones went to energy
  after round 88h's measurement, and the ladder of multiples (`level_ladder.py`) has not been read again. Until it is,
  the bars of checklist item 6 are what a cell is held to.
