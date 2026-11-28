<!-- Round S5 M5b: belongs at the end of Docs/STATUS.md. The agent may not write Docs/. -->

## Round S5 M5b: harvest correction, levels 15-17 green and replayed (2026-11-28)

Not committed. Copy-back and calibration: see the last lines of `rM5b_handover.md`.

### 1. Harvest correction (Remco 2026-11-28: "harvest drone keeps its cap; harvested money has no limit")

- **The cap is back** (M4f item 3 reverted): `HarvestDrone.asset` `_maxActive` 2 (the value before M4f, read from the
  older copy `TowerDefenseWorkers/stageB`), the card reads "150   1/2" and "max 2/2", the upgrade screen lists
  "Extra drone" and "At once" for the harvester again. Gone: `DroneDefinition.Unlimited`, the int.MaxValue branch of
  `LevelContext.MaxDrones`, the loc key `base.drone_count_open`, the special case in `ModelPerformanceTests`.
  `RoundM4fTests.TheHarvestDrone_KeepsItsCap` replaces the no-cap test.
- **No ore stock** (removed, not "0 = unlimited": level assets 1-14 had to stay byte-identical, so the number could
  not be changed in them). Gone: `LevelDefinition._mineStock` / `MineStock`, `DroneWorld.MineStocks`,
  `LevelContext.MineHalved` / `MineDepleted`, the half and empty states of `MiningNodeView` (the vein always shows its
  full mesh; the `_Half` and `_Empty` renderers of the imported vein stay hidden), the generator's `MineStock` 140.
  Every trip brings a full load (`BalanceRules.HarvestLoad` 6 times the upgrade's yield); trip time and dig time
  are untouched. Level assets 1-14 still carry a dead `_mineStock: 140` line until something re-saves them (Unity
  ignores it); 15-17 lost the line when they were regenerated.
- **Side effect to know**: a drone takes the nearest node (with the old small jitter), and the nearest node never
  runs dry now, so the farther nodes are rarely visited. Before, a node was empty after 24 loads and the drones moved on.
- **Money models**: new rule `BalanceRules.MineYield` 140 (coins a node is reckoned to pay over
  `MineDepletionShare` of the waves). `Ledger.MineIncome` and `PlanEvaluator.MineIncome` no longer stop at the wave
  the nodes used to be empty; the pace is the one they had. The plan model's numbers do not move at all (at load 6
  its mines never emptied inside a level). The wave ledger pays more after 60 % of the waves: at the last wave, three
  nodes, Medium: 270 before; now 419 (16 waves), 469 (26), 475 (28), 495 (38). Prism Causeway (one node): 0 before,
  58 now. `LevelFacts.MineStock` / `LevelInput.MineStock` are gone (also out of `InputHash`).
  Known simplification, not fixed: the pace still scales with the node count and 1 / wave count; a measured
  "loads per wave" rule would be truer on long levels (a real harvester brings about the same per wave on any level).
- **Bots**: untouched. They never read the stock; sensible and skilled still launch one harvester. A human can now
  run two (more with the "Extra drone" upgrade) for the whole level; no bot measures that.
- **Tests that moved**: none red. `BalanceModelTests`, `ContinentEconomyTests`, `DroneLensTests`, the band and
  formula classes all pass unchanged; the stored waves of levels 1-17 are byte-identical before and after the
  harvest change (the wave solve does not read the ore term).
- **Guard, sensible x1** (`pressure_rM5b_guard_before_records.txt`, `pressure_rM5b_a_records.txt`):

| Cell | Before (M4f state) | After (new baseline) |
| --- | --- | --- |
| Shard Ridge Medium | 700 / 700 / 700 | 700 / 700 / 700 |
| Shard Ridge Hard | lost w16 / 668 / 668 | lost w16 / 668 / 668 |
| Prism Causeway Medium | 782 / 800 / 782 | 800 / 800 / 800 |
| Sparkfield Hard | 900 / 900 / 900 | 900 / 900 / 900 |

### 2. Curator rulings applied

- The two FLAGGED comments read "Curator-approved 2026-11-28 (S5 M5)" (`RoundATests`, `WaveGrammarTests`).
- **Ember Shelf leans.** The data was already right: the level writes waves 1 to break-1 onto the first road
  (`RoadsOver`), and the composer leans nothing on a wave that does not walk every road. Only the grammar's own answer
  (`WaveGrammar.RaidLeanOn`, read by the tests and the lean lab) still named the sealed road. New small rule
  `WaveGrammar.OffARouteFront`: a raid on a wave the level wrote off a front under a flight route does not lean and
  takes no turn. No level before Ember Shelf writes such a wave; wave assets 1-16 are byte-identical, and so is
  Ember Shelf's (two sealed raids per difficulty, so the turns after the break did not shift). Lean lab: 0 of 57
  leaning waves break. No test slack widened, preview bar untouched.
- **Lichenhide herd out of level 16**: accepted for now. The ledger misprices packs that regrow (its pressure fell as
  their health rose); a future fix.

### 3. Found and fixed on the way

- **Ember Shelf's files of Fire Larvae were never in the waves.** The Fire Larva is not a row of the bestiary (it is
  made with the bosses), so the solve had no stats for it and the composer dropped the written entries in silence.
  `GenerateCampaignWaves` now adds the stats of any creature a level's written surprise names. Waves 26 and 32 of
  Ember Shelf carry the files on every difficulty now; waves 1-16 byte-identical.
- `RoundM5Tests`: the sprayer is sold from the level that rewards it (the generator's rule and `WorldContentTests`),
  not from the level after; the test said "after".
- Ember Shelf's second fire nest is written at (9, 4), the lava cell the builder snapped (10, 4) to.
- **FLAGGED for the curator**: `RoundATests.AFlippedMap...` leaves Ember Shelf out by name. The map is written
  unflipped and never flipped in the game; its mirror puts two gates next to a turn and the second line inside the
  base ring. Making it flippable means moving gates and second line by a cell, which moves the level's balance.

### 4. Balance, levels 15-17 (sensible bot, x1, base left; after the harvest change)

| Level | Medium s1/s2/s3 | Hard s1/s2/s3 | Psycho s1 |
| --- | --- | --- | --- |
| 15 Lichen Terraces | 800 / 800 / 800 of 800: a step easy | 900 / 900 / 900 of 900: a step easy | won 1000 of 1000: too easy |
| 16 Corroded Basin | 800 / 800 / 800: a step easy | 900 / 900 / 900: a step easy | lost wave 28 of 38: right |
| 17 Ember Shelf | 554 / 511 / 533: right | 256 / 562 / 29: right, tight | won, 149 left: right |

- Levers now: `LichenWalkers` 1/1/0.75/1.45, `BasinWalkers` 1/1/1/1.25, `EmberWalkers` 1/1/0.93/1.3; start money
  Level 15 Psycho 800 (was 1000), Level 17 Hard 600 (was 520), both hand-set in the level asset and in
  `r88e_start_money_arg.txt`. Scalars and boss shares as M5 left them; ladder green (`rM5/ladder_b6.out`).
- **Hard is a cliff on 15 and 16**: 15 loses seed 1 at wave 23 at walkers 0.82 and 0.88 and is whole at 0.75; 16
  loses at 1.07 and 1.15 and is whole at 1. There is no value with "won, some base loss".
- **15 Psycho is still a clean sweep** (43 guns, the Empress dies at a third of the road) at walkers 1.45 with a start
  of 1000, 800 or 550. More walkers lift the Empress's floor above level 16's last boss, so the ladder caps the
  lever at 1.45. Options for the curator: raise the Psycho last bosses of 16 and 17 with it, or a Psycho lever that
  does not feed the floor.
- **17 Hard** hangs on the Sky Sovereign: at a start of 520 one seed of three lost at the base at walkers 1, 0.93
  and 0.85 alike. Its health is held up by the ladder (Hard never under Medium, Medium never under level 16).

### 5. Docs to update by the curator

`Docs/STATUS.md` 538-539 ("Mining nodes deplete") and `Docs/BALANCE.md` 592 ("ore stock") describe the old stock.
