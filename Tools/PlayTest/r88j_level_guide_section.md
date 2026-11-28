<!-- Round 88j: this text REPLACES the section "## Forward defence (experimental, Shard Ridge only, round 88i)" of Docs/LEVEL_GUIDE.md
     (from that heading up to "## Bosses"). The agent could not write Docs/ itself (the edit was refused); apply by hand. -->

## Forward defence and defence in depth (rounds 88i and 88j)

Remco's playtests of Shard Ridge. Round 88h: every ground gun stood in one block where the two roads had met, before the
last two gates near the base, and the gates far from the base were decoys. Round 88i moved the gates to the middle of the
roads and closed the whole last stretch: "the gates feel better, but once they are through I can do nothing, and that is
not ok", and the Core Wisp "breaks all gates in no time". Round 88j is the answer to both, and these are the rules a map
with forward gates follows (`LayoutSpec.Forward`, a `ForwardDefenceSpec`). Shard Ridge is the one level built this way so
far (`Round88iTests` holds that); the other levels of the first continent are audited against these rules in STATUS,
"Round 88j". On such a map the rules replace "a second road gets a gate within a screen downstream of its junction" and
"any two roads share a gate's screen".

**The map**

- **Gates stand mid-road, in a group.** Every gate stands at 35 % to 75 % of its own road's walk (`MainGateShares`,
  `SecondGateShares`; `LayoutChecks.ForwardGateEarliest` / `Latest`), on a straight cell. The gates of one road stand
  together, six cells apart, so one kill zone holds the walkers at each in turn and no gate stands alone as a decoy
  (Shard Ridge: 52 / 57 / 63 % of the long road, 38 / 50 % of the south track). No gate near the spawn: a gate before
  30 % of the walk is ground nobody defends.
- **A kill zone per gate group.** The ground within 4 cells of a group's gates (a ground gun's reach,
  `LayoutChecks.KillZoneReach`) holds at least 20 open cells (`KillZoneLeast`); it is kept free of liquid, plateau and
  nest (`GateGround`, 6 cells). Shard Ridge: 57 cells round the long road's three gates, 39 round the two of
  the south track.
- **No gate near the base, and none on the stretch the roads share.** The approach is the last 18 % of the main road's
  walk and the same number of cells on every other road (`ApproachShare`; Shard Ridge 19 cells). Roads that are fronts of
  their own meet at 80 % of the main road or later (`ForwardJunctionEarliest`; Shard Ridge 91 %, ten cells before the
  base), and no ground gun reaches two fronts' gates.
- **A second line, clearly smaller than a front (round 88j).** The ground within a gun's reach of the approach is closed
  but for the second line: a pocket of build cells where the roads have met (`ForwardDefenceSpec.SecondLine`, rectangles
  by two corners; Shard Ridge ten cells south of the last leg, just before the plaza) and four spots beside the road
  before the base (`EmergencySpots`). Together they hold **a quarter to a half of the smallest kill zone**
  (`LayoutChecks.SecondLineLeast` / `SecondLineMost`; Shard Ridge 14 against 39). A pocket lies outside every gate's kill
  zone (else it is a third front, not a second line) and sees the shared stretch, so one fallback serves every road. A
  broken front is then a setback: what comes through can still be shot, with less ground than in front.
- **A cleared ring round the base.** No second-line cell within 4 cells of the base (`LayoutChecks.BaseRing`); the base
  and its own turrets are the last line.
- **Closed ground must look closed.** The closed ground is `LevelDefinition.ClearedCells` (and sand flats where a liquid
  may lie): no tower, no rock, no build pad. The terrain painter draws it as dark, cracked ground with the level's glow
  in the cracks and a thin lit rim where it meets build ground, and draws the build pads of such a level plainly
  (`TerrainPainter.ShadeCleared`; the look is data: `VisualTheme.ClearedTint`, `ClearedDarkening`, `ClearedCracks`).
  A player must see where he can build without trying. The level's ore nodes lie in the closed ground.
- The roads of such a map are authored in the spec (`ForwardDefenceSpec.Road`, `SecondRoad`); the seed still draws the
  flight routes, the nests, the terrain and the scattered rock (never on a second-line cell). `LayoutChecks.CheckForward`
  and the validator (`LevelValidator.HasOwnGate`, the cleared cells in `CheckBlockedCells`) hold the rules;
  `Round88iTests` and `Round88jTests` hold them on the written level.

**The waves on such a map**

- **The split of every wave follows the fronts.** A map whose roads are fronts of their own sets
  `WaveScriptSpec.SplitFronts`: every wave comes down every road, about half and half (`WaveGrammar.RoadsOn`; the
  level's own `RoadPlan` still wins on the waves it names). The ordinary rule (round 82: most waves down one road, in
  turns) asks a one-block defence for nothing, but on two fronts it asks each front to hold a whole wave alone, which
  is the whole defence twice. `Round88jTests` holds that the script's flag follows the map.
- **A walker meets one front, not the whole defence.** On a split map the wave formula takes the model's two-front rule
  off the walkers (`BalanceRules.FrontEfficiency` 0.7, `WaveSolver.Solve`; a boss keeps its formula bar): the guns of
  one front do nothing for the other, and a gun at a forward gate sees a creature once where a gun in a block between
  the legs saw it two or three times. Raids keep their size (flyers cross to the base whatever the roads).
- **No reward for holding a gate.** Geometry has to make forward defence the smart play.

**Bosses and gates**

- **A gate takes half a level boss's bite** (`BalanceRules.BossGateShare` 0.5; the base takes the bite in full; a
  continent boss has its own gate powers). One number for every level boss on every level, read by the game
  (`EnemySpawner`) and by the model (`WaveLoad`, `Leak`). Alone, a level boss brought a plain gate (500) down in 15 s on
  Hard and 11 s on Psycho, so a group of three six cells apart was gone in under a minute with its brood biting beside
  it; now a gate holds it 30 s on Hard, 21 s on Psycho, 67 s on Easy and Medium, before the brood.
- **Check a boss against a gate group, not against a gate.** The time a boss alone needs for a group is
  `gates x 500 / (bite per second x structure multiplier x BossGateShare)` plus the walk between them. It must be
  longer than the time a defence the model expects at that wave needs to kill the boss, or the group is lost on every
  pass. The brood counts on top: a brood of Wisps bites a gate for 11.7 a second each (a Skitter 2.7, a Cragback 8.9).

**The model, the search and the bots**

- A map with no gate on the shared stretch and a gate on every road is a **split map** (`LevelGeometry.Fronts`,
  written by `BalanceLedger.Geometry`): each road's first gate is a defence gate. A gun counts for the fronts it covers
  (`FrontWeights`), the ground pressure of a wave is the worst front's (`FrontLedger`), the siege is fought per front at
  that front's own gates (`Leak.ResolveFronts`), the spot ranking weaves the fronts in proportion to their share of the
  walkers (`LevelGeometry.Rank`), the adaptive strategy offers its next spot on every front, and the play bot ranks,
  mends and falls back per front (the sensible rung first puts a gun on every front). A map with a gate the roads share keeps its one defence gate and reads exactly as
  before.

**Start money**

- Two fronts ask for two openings: the level's start money must buy the roster's opening on every front on every
  difficulty (Shard Ridge Medium went from its own 140 back to the shared rule's 240), and still sit on the ladder of its
  neighbours (`Tools/PlayTest/level_ladder.py`, `start_money_pins.txt`).
