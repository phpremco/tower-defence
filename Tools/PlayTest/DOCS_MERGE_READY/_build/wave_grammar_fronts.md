## Maps of fronts: the split, the deal, the lean, positional raids (rounds 88j to 88s, 2026-11-24 to 27)

What the level looks like is in Docs/LEVEL_GUIDE.md ("Forward defence and defence in depth"); this is the wave side.
A map of fronts is a level whose roads are fronts of their own: no gate on the stretch they share, a gate group on
every road (Shard Ridge, Fault Line, Crysium Vein, Prism Causeway). Its script sets `WaveScriptSpec.SplitFronts`.

**1. Every wave comes down every road (round 88j).** `WaveGrammar.RoadsOn` gives a script with `SplitFronts` both
roads on every wave; the level's own `RoadPlan` still wins on the waves it names. The rule of round 82 above (most
waves one road, in turns) asks a one-block defence for nothing, but on two fronts it asks each front to hold a whole
wave alone, which is the whole defence twice.

**2. Every front meets its share of every kind (round 88k).** The clusters do not take turns on such a map. The
composer deals each kind over the roads by bodies (`WaveComposer`: `FillContext.Dealt`, `ScatterAll`, `Shares`,
`Deal`): packs whole and first, loose bodies to the road that has had the fewest of the kind, and a tank-escort wave
fills its escort before its tanks, so the tanks go to the front the plated pack did not take. Every other level's
waves stay byte for byte the same.

**3. A walker walks in at `SplitFrontWalkers`** (`BalanceRules`, in the input hash): 0.6 on every difficulty in round
88k, an array per difficulty since round 88m, **0.6 / 0.6 / 0.73 / 0.6** since round 88s (Hard 0.69 in round 88m). It
replaces `FrontEfficiency` (0.7, round 88j) in the solver's line for a split map; `FrontEfficiency` stays the model's
number for a gun on another front. Why Hard has its own: Hard's formula walker is 1.074 / 1.634 of Medium's and both
lost the same 0.6, so a Hard wave was 0.98 of a Medium wave's walker health. Raids keep their size. **A boss walks in
at `SplitFrontBoss`** 1 / 1 / 1 / 0.85 (round 88l), off the formula bar only; the floor stays.

**4. The front lean (round 88m).** A wave leans on one front: `WaveGrammarRules.FrontLean` 0 / 0.10 / 0.20 / 0.30 of
the walkers move off the even split (Hard 70 / 30), for `LeanRun` 3 / 3 / 2 / 2 leaning waves in a row on the first
road, then as many on the second (`WaveGrammar.LeanOn`, `WaveLean`). Never in the surprise-free opening, on a boss
wave (a boss's crowd stays even), or on a wave whose roads the level wrote. The first wave on another front is the
swing; it draws a peak like a surprise wave does (`WaveSolver.PeaksOf`), but not on a swarm.

- **Capped by ground.** `WaveScriptSpec.FrontGround` (kill-zone build cells per front as built; a test holds them to
  the level assets): the front with less ground takes the lean times the ratio of the grounds.
- **Same bodies.** The stored counts of a leaning wave are those of the even wave (`WaveComposer.LaneDeal`,
  `DealLeaning`); as played a count may differ by one.
- **By threat, the heaviest first (round 88n).** A leaning wave is dealt by threat (`ScatterHeaviestFirst`, tanks
  before their escort), because by bodies a lone plated pack rode with the heavy front and the lean by health was far
  lumpier than the rule. **A swarm takes half the lean** (`SwarmLean` 0.5) and keeps its turn in the runs: a swarm is
  bodies, not health.
- **The flank surprise is gone where a difficulty leans**; Easy keeps it.
- **One-road maps are unchanged.** A lean between the road and the rifts would be a larger `SurpriseShare`.
- **Readable.** The game stores the heavy road on the wave (`WaveDefinition.LeanPath`); the next-wave preview shows a
  row per road (`RoadSplitStrip`, `FrontSplit`; the bar follows the walkers' health), a ring pulses at the heavy
  entrance during the countdown ("MAIN PUSH", `FrontLeanMarkerView`), and Voss calls the first swing once per save.

**5. Positional raids (round 88n).** On a map of fronts whose flight routes each cross one front
(`WaveScriptSpec.AirRouteFronts`) the raids take turns leaning on a route, the first on the north route:
`WaveGrammarRules.RaidLean` 0 / 0.10 / 0.10 / 0.20 of the flyers move off the even split (`WaveGrammar.RaidLeanOn`).
A boss wave's flyers stay even; a raid takes no turn in the ground waves' runs.

- **A leaning raid rides a ground wave on the front under its route** (`WaveGrammar.RaidGroundLean`), not the thin
  stream. Since round 88o its size is a share per difficulty: `WaveGrammarRules.RaidGround` 1 / 0.7 / 0.75 / 1 of a full
  ground wave, `WaveComposer.RaidGroundShare` = max(thin stream 0.4, min(1, `SplitFrontWalkers` / `AirFactor`) x
  `RaidGround`): Medium 0.47, Hard 0.58, Psycho 0.67 of the front's budget. Troops walk in whole, so a single raid may
  move far more or less than the share (Shard Ridge Hard wave 14 lost 62 %, wave 15 10 %).
- The wave solver does not read a walker's stops at a gun (`EnemyStats.FightSpeed`, round 88o); the purchase model does.

**6. The first raid: the alert is gone (round 88m).** Section 3 of "Round 88c" above describes a warning two waves
ahead; Remco had it removed. Out: `AirRaidAlertView`, `FirstRaidRule.WarningWave`, `BalanceRules.FirstRaidWarningWaves`
(also out of the input hash) and the `hud.air_raid_*` texts. Kept: the preview, `FirstRaidRule.FirstRaid` /
`SkyGunPrice` and `StartMoneyRule` (the sky gun's coins in the start money on Hard and Psycho, round 88d).

**7. Hard's own factors (rounds 88p and 88r).** `BossDifficulty` is 0.7 / 1 / 1.22 / 1.8 (Hard was 1.09).
`PlatedHealth` (1 / 1 / 1.3 / 1; Hard 1.2 in round 88p) multiplies body and armour of a plated non-boss creature as
spawned and in the ledger's load; the threat table and the solver do not read it. `DifficultyScale` is 1.23 / 1.634 /
1.074 / 1.38 in code and frozen for S5.

## A level's own levers and the bars of S5 (rounds S5 B to C5, 2026-11-27/28)

The rules are in Docs/LEVEL_GUIDE.md; this is where they touch "The solver" and "How to balance a new level" above.

- **Levers per level, written in its spec** (no shared ratio moves for one level): `WaveScriptSpec.EarlyBossShare`
  (the share of its formula bar a boss before the last wave walks in with; the floor and the last boss are untouched),
  `WalkerShare` (the level's scalar per difficulty; bosses are not moved by it; not in the input hash), `Crowd` (a
  stretch of waves spends a share of its budget on some difficulties: fewer heads and less kill money, the same health
  per creature), `AirRaidScale`, and the level's start money.
- **Length.** A lengthened level's scalar starts at old scalar x (new waves / old waves) and is then measured (the
  length rule). The long levels 7 to 10 stand at 1.47 to 2.1 (`wave_tuning.txt`), outside the 0.7 to 1.4 of step 6
  above (`BalanceRules.LevelScalarMost`, `Round83Tests.ALevelsScalar_LiesNearOne`). No S5 round names that bound or
  that test among its checks: open, to be settled by the curator (widen the bound for long levels, or carry the
  length in a factor of its own).
- **The bars a cell is held to since round S5 C4** (bots at x1, seeds 1 to 3, a first-time player's roster): Easy and
  Medium the sensible bot wins every seed; Hard the sensible bot wins every seed with some of the base lost; Psycho
  the best searched plan wins two seeds of three or more. The frozen targets of the table above (break-evens on a
  ladder of multiples, `closed_loop_thresholds.txt`) were not changed and not re-read on the maps as they are now;
  the last full ladder is round 88h's.
