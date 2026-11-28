<!-- Round 88n: this text belongs at the end of Docs/STATUS.md (after the round 88m section). The agent may not write
     Docs/. r88n_level_guide_section.md holds the guide rules; r88n_handover.md what is left. Bot tables: see
     "Where the three maps stand" (filled from pressure_r88n_c_*_records.txt). -->

## Round 88n: positional raids, a flyer has one target at a time, the lean by threat (2026-11-25)

Not committed. All work in the stage, copied back once at the end (about 23:55; Remco was in Play Mode from about
22:20 to 23:40; the open editor compiled clean after it, 0 errors, the known CS0618). Remco played
round 88m's Shard Ridge on Hard (350) meanwhile and lost twice: "the air units shoot my air defence at the base to
pieces quite fast, and then I don't have enough money"; "the energy ball easily breaks through 2 and almost 3 gates";
"when they attack the tower, that costs time, and at that moment they can't attack the base. Now it all goes in one
go"; "the whole attack can be an animation; at that moment the enemy stands still for a bit". The bots had called
that cell right: bots overrate a person against raids.

### 1. Positional raids (wave grammar, general, per difficulty)

- **Rule.** On a map of fronts whose flight routes each cross one front (`WaveScriptSpec.AirRouteFronts`) the raids
  take turns leaning on a route, the first on the north route: `WaveGrammarRules.RaidLean` 0 / 0.10 / 0.10 / 0.20 of
  the flyers move off the even split (Medium and Hard 60 / 40, Psycho 70 / 30; Hard is kept as low as Medium until a
  person has played it). `WaveGrammar.RaidLeanOn`; a boss wave's flyers stay even; Easy is unchanged.
- **A leaning raid rides a full ground wave on the front under its route** (`WaveGrammar.RaidGroundLean`,
  `WaveComposer.RaidGroundShare`): the thin stream (0.4 of the budget) becomes `SplitFrontWalkers / AirFactor` of it
  (0.67 / 0.77 / 0.67), which is the health a plain wave of that place would bring, because a raid's creatures walk in
  with the raid's multiplier (no split factor). The walkers lean by `FrontLean` on the front under the route. A raid
  takes no turn in the ground waves' runs. **This is the largest change to the difficulty of the round**: the raids
  come late (Shard Ridge Hard waves 11, 12, 14, 15), where a plain wave is at its heaviest; wave 14 went from 1128 to
  about 3600 health on the ground, wave 15 from 1224 to 3700 (coins 162 -> 296, 178 -> 311). The heaviest plain wave
  of that difficulty (13) is 2340. See open item 1.
- **Routes.** Shard Ridge, Fault Line and Crysium Vein write their flight routes (`ForwardDefenceSpec.NorthAirVia` /
  `SouthAirVia`): north over the long road's gates and down the east edge, south along the track over its gates and
  up the east edge. `LayoutChecks.CheckFlightRoutes` holds the rule (each route crosses a gate group, the two cross
  different groups, no gun ground covers both before the base ring; sky gun reach 5.5, 10 % more from high ground).
  Data-only: `ApplyRound88n.cs` wrote the two flying paths of each level asset, nothing else moved (diffed). The old
  routes fail the new check (test). The arena copies keep their old routes.
- **Preview.** The per-road rows show a wing and the number of flyers on the route over that road's gates
  (`FrontSplit.RoutesOver`, `RoadShare.Flyers`), yellow on the heavy route of a leaning raid. The rows are larger
  (arrow 34, count size 32, two rows of 36) and hang under the creature chips instead of at the end of the bar,
  where they folded a boss wave's chips into one "+5". The bar of a row follows the walkers' health, not their head
  count (`RoadShare.Weight`).
- **Start money rule**: not touched; `StartMoneyRule` reads the first raid's sky gun only and the pins hold.

### 1b. A flyer has one target at a time (Remco's rule)

- **Before** (read from `Enemy.Step`): a flyer fired at the nearest structure in its reach every attack interval
  while flying at full speed (`TryAttackStructure`), stopped only for its gate strikes, and at the base two readers
  ran one cooldown down, so it hit twice per interval. Ten Skyrays flown past a gun one cell beside their route with
  nothing shooting back (`Round88nFlyerTests`, the worst case): **the gun takes 320** (four blows of 8 each), a
  two-star Rocket has 156; the base takes 672 in the first ten seconds. On round 88m's Shard Ridge both routes ended
  over the second line's block and the spots before the base, so every flyer of every raid passed the sky guns there.
- **After.** `EnemyDefinition.GunStrikes` / `GunDamage` / `GunStrikeInterval` / `StrikeWindUp` / `BaseSiegeInterval`
  (data per kind; the generator's `FlyerStrikes` table, written to the assets by `ApplyRound88n.cs`): a flyer with
  blows left stops at the nearest gun in reach, braces (`Enemy.Braced`, wind-up half an interval), strikes once per
  interval, and flies on when the blows are spent or the gun is down; it never fires in passing; at the base it hits
  the base only, once per siege interval. Skyray 2 blows of 4 (was 8 per blow, unlimited), bats 2 of 3, Storm
  Matriarch and Sky Sovereign 4 blows at their own damage. The same ten Skyrays: **the gun takes 80, the first flyer
  is at the base 2.1 s later, the base takes 336 in ten seconds.** A two-star sky gun under the route keeps half its
  health in the worst case (repair 24 coins). Flyer health and numbers are unchanged (Shard Ridge Hard: a Skyray has
  72 / 97 / 111 / 119 health in waves 11 / 12 / 14 / 15, as in round 88m).
- **With the new routes** the second line's guns are out of a Skyray's reach altogether (the routes come down the
  east edge, four cells from the block and the spots); the guns it strikes are the ones under the route in a kill zone.
- **Model.** `EnemyStats.BaseSiegeInterval`, `StrikeSeconds`; `WaveLoad.AirHover`; a sky gun that covers the route
  gets `BalanceRules.AirHoverCover` 0.5 of the hover as extra time on the raid (`Ledger`), the siege of the base runs
  at the flyer's own tempo, both in the input hash. The bots play the game's own rule.
- **Not built:** the stop-and-brace rule for walkers (Cragback, Shardback, Stinger, Bulwark still lash out at guns
  while walking) and every pose. `Enemy.Braced` and `IsStriking` are there for the view. See the handover.
- **Raids out of the level scalar: not done.** Shard Ridge's scalar is under one (0.85), so the formula without it
  would make its flyers 18 % tougher, not softer.
- **The Core Wisp's brood.** A level boss's own bite on a gate has `BossGateShare` 0.5; its brood bit in full. New
  `BalanceRules.EscortGateShare` 0.4: a brood creature lands that share of its bite on a gate, the base takes it in
  full (spawner and model). Not yet measured against "a held group of three loses about one gate": see the handover.

### 2. The lean by threat, and a swarm's share of it

- **Trace of Crysium Vein (round 88m records):** 6 of 8 Hard runs and most Psycho runs lost the whole base in wave
  16, the swarm: 121 of 175 Skitters on one front on Hard, 150 of 219 on the south track on Psycho. Fault Line Psycho
  died in its swarm (wave 13) the same way. A swarm is bodies, not health.
- **`WaveGrammarRules.SwarmLean` 0.5:** a swarm takes half the difficulty's lean and keeps its turn in the runs.
- **A leaning wave is dealt by threat, the heaviest first** (`WaveComposer.DealLeaning`, `ScatterHeaviestFirst`,
  tanks before their escort). Shard Ridge Hard, first road's share of the threat, rule -> round 88m -> now: wave 4
  70 -> 93 -> 73 %, wave 7 70 -> 87 -> 70 %, wave 9 36 -> 11 -> 35 %, wave 13 36 -> 35 -> 36 %. The head counts may
  point the other way (wave 9: two Cragbacks on the heavy track, nineteen Skitters on the other), which is why the
  row's bar follows health.

### 4. Preview rows at 720p, 5. rubble

- Stills `Logs/r88n/w11_720_top.png` (zoomed): rows read at 720p ("x15" with a wing "x4" in yellow over "x20" with a
  wing "x3"), taken with the rows still at the end of the bar; **the rows under the chips were not captured yet.**
- `VisualTheme` defaults: `ClosedRubble` 3.4 -> 4, `ClosedShards` 0.3 -> 0.4 (more glowing splinters, the rock count
  as it was). **No still taken yet.**

### Where the three maps stand (bots, x1, seeds 1-3; wins/seeds, base left of each win, wave of each loss)

Records `pressure_r88n_c_sr`, `_c_fl` (the whole round's state), `pressure_r88n_d_cv` (the same plus the fix of a
thrown exception, see Checks). The plans were searched again for this state (`r88l_search.sh`). Bots do not read the
lean or the routes and do not fall back. **Since Remco's playtest the bar for Hard is his: a person wins it in one or
two tries, err on the easy side; the bot verdicts below are against the old bars and say so.**

| Level (scalar) | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- |
| Shard Ridge (0.85) | sensible 3/3 (685 689 692); strategy 5 3/3 whole. **right** | sensible 3/3 (649 617 599); strategies 1-3 3/3 each. **right, on the easy side** (88m: 638 545 638) | sensible 2/3 (564 580; w16); strategies 2, 4, 5 3/3 (strategy 5: 692 700 692); strategy 3 0/3 (w11). **too easy by the old bot bar, which is what Remco's two losses ask for** | strategy 5 2/3 (329 363; w16); every other rung 0/3 (w10-w16). **right** |
| Fault Line (1.04) | sensible 3/3 (655 513 462); four strategies 3/3. **right** | **sensible 0/3 (w16 w16 w15)**; strategies 1-3 3/3 (409-653). **too hard on the sensible rung** (88m: 2/2) | strategies 1 and 3 3/3 with the base whole (800); sensible 0/3 (w12-13). **too easy for the strategies, as in 88m; not tuned** | **all five strategies 3/3, base 766-800**; sensible 0/3. **too easy** (88m: 1/2) |
| Crysium Vein (0.79) | sensible 3/3 (692 642 664). **right** | sensible 3/3 (685 682 674). **right** | sensible 2/3 (768 784; w16); strategies 1, 3, 4, 5 3/3 (712-784 of 800). **too easy by the old bar** (88m: 0/8) | strategy 2 2/3 (745 754; w18); others 0/3. **right** (88m: 0/8) |

- What moved Crysium Vein from 0/8 to these: the swarm's half lean (wave 16) and the flyer rule; no level number.
- Fault Line: Medium's sensible rung now loses its last waves while every strategy wins; Hard and Psycho are won
  whole by the strategies. Nothing was tuned on Fault Line (task 3 not done): its scalar is the lever, but Medium and
  Hard/Psycho pull opposite ways, so look at Medium's last waves first (wave 15 is a leaning raid with a full ground
  wave, wave 16 the Storm Matriarch).
- Guns on Shard Ridge Hard per run (the records' "wear" field), round 88m -> now: damage taken by guns about 2100 ->
  1500, guns wrecked 2 to 4 -> 0 or 1 on the strategies, gate wear 3000-4500 -> 1150-2350.
- Intermediate records: `pressure_r88n_a_sr` (positional raids alone, old plans: Hard 1/3, Psycho 0/3),
  `pressure_r88n_b_*` (plus the swarm's share and the threat deal, raid lean 0.2 / 0.3, the old flyer rule: Shard
  Ridge Hard strategy 2 2/3, Psycho 0/18; Crysium Vein Hard strategy 1 3/3, Psycho 0/18), `pressure_r88n_c_cv` (cut
  short by the exception; do not read).

### Checks

- Compile clean in the stage (the known CS0618). Validator 0 errors on all ten level assets.
- EditMode on the stage's editor: the 49 level and map classes **432 of 433** (one skip), the round's classes **183
  of 184** (Round88nTests 9, Round88nFlyerTests 3 after the fix, Round88m/l/k/j, WaveGrammar, WaveFormula,
  Round88bWave, EnemyBehaviour, EscortRule, LeakModel, RouteKill, Round88h/d/c; the one failure is the stale grace
  gate of `CombatRulesTests`, red since 88d). **The full suite was not run** (it holds the plan search, which rewrites
  the plans and hangs the stage's editor) and no PlayMode test was run.
- **A bug of this round, found by the bots and fixed:** a flyer kept the gun it was striking after the gun was sold or
  its wreck cleared and threw on the destroyed object (411 errors in the first Crysium Vein batch). It asks the
  registry first now (`Enemy.GunLost`; test `AFlyer_WhoseGunIsSoldUnderIt_FliesOn`). The Shard Ridge and Fault Line
  batches ran without an error before the fix.
- Stills (stage, looked at zoomed in), `Logs/r88n/`: `w11_720_top`, `w12_720` (rows at the end of the bar, the first
  try: readable but the chips folded into "+3" / "+5"); `c11` (1080p) and `c16_720_top` (rows under the chips): the
  boss wave keeps its five chips and the two rows hang under them, "x20" with a wing "x3" over "x19"; on the raid
  the heavy row is yellow, "x15" wing "x4" over "x20" wing "x3" (fewer, heavier walkers on the heavy road, so the
  yellow bar is the long one). `c11` at whole-map zoom: the closed strips between the legs and round the pockets
  carry clearly more pink splinters than `Logs/r88m/b_map`; the plates' cyan frames are still the brightest ground
  and no piece stands on the road. The other four rebuilt levels were not looked at. The creature pictures of the
  chips do not render in stage stills (as in 88m).

### Open items

1. **The leaning raid's ground is a full late wave under each raid** (section 1). With the flyer rule the bots hold it,
   but it is the first thing to lower if Hard still plays hard: `WaveComposer.RaidGroundShare`.
2. Everything in `r88n_handover.md`: walkers that stop to strike, the poses, the Core Wisp's gate count measured,
   Fault Line (Medium's sensible rung, Hard and Psycho too easy), the picks batch and the ladder, the missing stills.
3. Calibration stale (rules, three maps' waves and routes, enemy data, the input hash gained fields); the level
   scalars were not moved.
4. `skilled_picks.txt` names strategies of the old plan search for C1_03 / C1_04 / C1_06.

### Files

New code: `Tests/EditMode/Round88nTests.cs`, `Round88nFlyerTests.cs`. Changed: `Balance/` WaveGrammar,
WaveGrammarRules, WaveScript, WaveComposer, BalanceRules, BalanceStats, WaveLoad, Ledger, InputHash,
`Layout/` ForwardDefenceSpec, RoadGenerator, LayoutChecks; `Enemies/` Enemy, EnemyDefinition; `Levels/` FrontSplit,
RoadShare, BalanceLedger, EnemySpawner, VisualTheme; `UI/` RoadSplitStrip, WavePreviewView; `Editor/`
ProjectGenerator.Templates (`ApplyFlightRoutes`), ProjectGenerator.Bestiary (`FlyerStrikes`, `ApplyFlyerStrikes`),
LevelSpecs.Crystal; tests Round88kTests, Round88mTests. Data: `Level_C1_03/04/06` (the two flying paths each),
`Waves_C1_03/04/06`, the ten flying enemies' assets (every enemy asset gained the new fields' lines). Tools:
`r88n_cycle.sh`, `r88n_fronts.py`, `r88n_wave.cs`, `r88n_deal.cs` (+ `_arg.txt`), `Scripts/ApplyRound88n.cs`,
`Plans/Level_C1_03_*`, `_04_*`, `_06_*` (searched again), `plans_summary.txt`, `pressure_r88n_*`, these three
documents.

### For Remco to play

1. **Shard Ridge on Hard (350)**: do the raids still take the air defence apart? A Skyray now stops at a gun, hits it
   twice for 4 and flies on; the rows under the "Next" chips say which front a raid flies over (wing and number).
2. Shard Ridge on Medium once: still good?
3. Crysium Vein on Hard (420), then Fault Line on Medium (260): the bots call the first easy and the second hard.
