<!-- Round 88l: this text REPLACES the section "## Forward defence and defence in depth (rounds 88i and 88j)" of
     Docs/LEVEL_GUIDE.md (which itself still lives in Tools/PlayTest/r88j_level_guide_section.md plus the additions at
     the bottom of r88k_status_section.md), from that heading up to "## Bosses". The agent may not write Docs/. -->

## Forward defence and defence in depth (rounds 88i to 88l)

Remco's playtests of Shard Ridge. Round 88h: every ground gun stood in one block where the two roads had met, before the
last two gates near the base, and the gates far from the base were decoys. Round 88i moved the gates to the middle of the
roads and closed the whole last stretch: "the gates feel better, but once they are through I can do nothing". Round 88j
added a second line and halved a boss's bite on a gate; round 88k made the fronts even. Round 88l (Hard: "pretty good;
when all gates fall you can't do much anymore there, because from the plaza they go straight right, and you need one of
the four spots for air defence anyway") put real ground on the stretch to the base and carried the rules to the other
levels of the first continent. These are the rules a map with forward gates follows (`LayoutSpec.Forward`, a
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
  80 % of the main road or later (`ForwardJunctionEarliest`; all three two-road levels meet at 91 %, nine or ten cells
  before the base), and no ground gun reaches two fronts' gates.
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
- **Nests.** A forward map closes or reserves most ground a drawn nest could take (three to five cells off the first
  half of the road). `ForwardDefenceSpec.Nests` authors nest cells, in the order of `LayoutSpec.Nests` (the seed draws
  the rest); an authored nest may lie in the closed ground. Keep a nest three cells from every gate
  (`LiquidGateClearance`) or its pool is dropped and the nest with it. A level whose script names a nest by number
  (a rear rift) authors its nests, so the number keeps meaning the same rift.
- The roads of such a map are authored in the spec (`ForwardDefenceSpec.Road`, `SecondRoad`); the seed still draws the
  flight routes, the unauthored nests, the terrain and the scattered rock (never on a second-line cell).
  `LayoutChecks.CheckForward` and the validator hold the rules; `Round88iTests`, `Round88jTests` and `Round88lTests`
  hold them on the written levels. A level that has only one road gets a forward gate group and a second line, never
  a fake second front.

**The waves on such a map**

- **The split of every wave follows the fronts.** A map whose roads are fronts of their own sets
  `WaveScriptSpec.SplitFronts`: every wave comes down every road, about half and half (`WaveGrammar.RoadsOn`).
- **Every front meets its share of every kind (round 88k).** The composer deals each kind over the roads by bodies:
  packs whole and first, loose bodies to the road that has had the fewest, the escort of a tank wave before its tanks.
- **A walker walks in at `SplitFrontWalkers` (0.6)** on a split map: it meets one front, never the whole defence. Raids
  keep their size (flyers cross to the base whatever the roads). One number for every difficulty: a Psycho number of its
  own was tried in round 88l (0.52 and 0.5) and did nothing, the walkers were not what broke Psycho.
- **A boss walks in at `SplitFrontBoss` per difficulty (round 88l: 1, 1, 1, 0.85).** One front holds a boss with two or
  three gates and half the guns. The share comes off the formula bar only; the floor (the boss is the toughest thing its
  level has sent) stays, and `WaveFormulaTests.TheLastBoss_GrowsWithTheLevel` reads such a boss as the boss of a whole
  defence, as it reads a flying boss as a walking one.
- **Count the bosses.** Every boss is a breach risk on a map where a breach is costly. Shard Ridge lost its
  Psycho-only Brood Mother of wave 6 in round 88l: two bosses on Hard and Psycho, one below.
- **No reward for holding a gate.** Geometry has to make forward defence the smart play.

**Bosses and gates**

- **A gate takes half a level boss's bite** (`BalanceRules.BossGateShare` 0.5; the base takes the bite in full; a
  continent boss has its own gate powers).
- **Check a boss against a gate group, not against a gate**: `gates x 500 / (bite per second x structure multiplier x
  BossGateShare)` plus the walk between them must be longer than the defence needs to kill it.
- **A boss with a brood hides behind it.** Guns aim at the creature nearest its goal (round 88f), and a Brood Mother's
  brood runs ahead of her: a defence whose fire only just keeps up with the brood never touches her, she walks through
  the gate group in the time the gates take to fall, and the brood then swamps the base. Read "boss +Ns ... health A+B
  ahead N" in the trace: health that does not move while "ahead" grows is this. It is a cliff, not a slope (Psycho on
  Shard Ridge: no seed at x1, both seeds with the base whole at x0.9).

**The model, the search and the bots**

- A map with no gate on the shared stretch and a gate on every road is a **split map** (`LevelGeometry.Fronts`): a gun
  counts for the fronts it covers, the ground pressure of a wave is the worst front's, the siege is fought per front,
  the spot ranking weaves the fronts and starts at each front's gate (`QueueFirst`, round 88k).
- **The bots do not play the second line.** They build at the gates and put one emergency gun at the base when walkers
  already bite it (`GuardBesiegedBase`, when the purse allows). A bot loss on a forward map still reads "a front broke
  in this wave"; what a player can save with the second line is not in any bot number. The paper verdict of the plan
  search is far too kind on Psycho of a split map (30 of 30 strategies "hold" where none won as played): it knows
  neither gun wear nor the brood rule above.

**The levels built this way (round 88l; gates as shares of their own road, kill zone in build cells)**

| Level | gates | kill zone | second line | roads meet |
| --- | --- | --- | --- | --- |
| Glass Meadows | 36 / 56 / 62 / 71 % | 105 | 19: pocket 8 west of the last column, block 9 south of the stretch, 2 spots | one road |
| Shard Ridge | 52 / 57 / 63 %; south track 38 / 50 % | 53; 38 | 19: pocket 8 west of the plaza, block 9 south of the stretch, 2 spots | 91 %, 10 cells before the base |
| Fault Line | 51 / 57 / 73 % (the bend); south track 36 / 49 % | 60; 33 | 15: pocket 4, block 9, 2 spots | 91 %, 9 cells |
| Quartz Flats | 44 / 50 / 61 / 66 % (two columns) | 77 | 19: pocket 8 east of the last column, block 9 north of the stretch, 2 spots | one road |
| Crysium Vein | 50 / 55 / 61 %; south track 36 / 48 % | 61; 38 | 19: pocket 8 west of the plaza, block 9, 2 spots | 91 %, 10 cells |

**Tuning such a level (round 88l)**

- **Read a two-seed bot table as "can be won", never as a ladder.** Results are decided in the last waves, all or
  nothing, and flip between neighbouring settings (Fault Line lost Medium with EASIER waves; Crysium Vein won Psycho at
  scalar 0.79 and never at 0.72).
- **Start money is the lever for a cell; the level's scalar is not a lever for a boss-wave loss** (the boss keeps its
  formula bar whatever the scalar, and the adaptive strategies seem to buy less against softer walkers).
- **Mind an early raid.** Fault Line's Hard has its first raid in wave 3: the opening has to buy a sky gun AND a gun
  on each front, or the strategies leave the south track bare and lose in wave 4 (Hard 400 and 460: lost; 520: held).
- **An arena that borrows the map has needs of its own.** Arena_Ruins puts its ruin gate north of Fault Line's first
  leg: that leg stays two rows off the top edge.

**Start money**

- Two fronts ask for two openings: the level's start money must buy the roster's opening on every front on every
  difficulty, and still sit on the ladder of its neighbours (`Tools/PlayTest/level_ladder.py`, `start_money_pins.txt`).
