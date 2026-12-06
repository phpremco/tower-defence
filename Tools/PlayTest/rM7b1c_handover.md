# Round S5 M7b-1c (2026-11-29): called creatures, the harvest rule, the bot record, spot 1 removed

**State.** Stage only: no copy-back, no commit, no `Docs/` edit. It compiles, and no Unity editor of this round is running.
Of 1529 hashed data, prefab, settings and terrain files, three differ from the start, all level 20's. **All 20
`Waves_*.asset` files have their old hashes.** Evidence: `C:\Users\remco\TowerDefenseWorkers\rM7b1c\` (stills in `report\`,
the start of the round in `before\`). `stageB` holds the code from before this round (M7b-1b) plus this round's tools, except
`rM7b1c_card.sh`, `rM7b1c_dump.py` and `ApplyRoundM7b1c.cs`; its `rM7b1c_called.*` files are the ones from the runs below.
The handovers of M7b-1b and M7b-1 follow below. **They use the old spot numbers:** spots 2, 3 and 4 are now 1, 2 and 3.

## STOPPED: the wave ledger does not use the harvest rule. The curator has to decide

The ledger's money sets the Easy raid floor (`CampaignModel.EasyRaidFloor`), and `BuildWaves` reads that floor. Every
`ApplyCampaignLevels` solves **all** levels, whichever one you name. I put the new income in the ledger and ran the solve
in memory (`rM7b1c_solve.cs`, no asset written), then compared it with the old code:

- The floor came earlier on 7 levels: 10, 12, 14, 15, 16, 17 and 18 (by 1 or 2 waves).
- **The solve dealt other Easy waves on level 12 (7 of 30) and level 17 (9 of 34).** The other levels and difficulties
  were the same. A regen with it would have rewritten those waves.

So the ledger has its old ore term again. `MinesOpenFromWave`, `MineDepletionShare`, `MineYield` and `HarvesterCost` stay
for that reason only. After that, the in-memory solve and all 4620 ledger dump lines (4600 wave lines with money, pressures and purchases, and 20 Easy floors) were
byte-identical to before. **Not done from point 15: "the ledger uses the shared function".** The full version is in
`rM7b1c\ledger_variant\`. It compiled, but no test class was run on it. Use it as a reference. Don't copy it over whole:
some comments and tests have changed since. Two options, both for the curator:
1. Accept the new Easy waves on 12 and 17, and replay both levels.
2. Let the raid floor read kill money only, as its own comment says. That changes a rule of the wave solve. I haven't
   tried it, so I don't know whether it gives today's floors.

**What that version would move** (all 20 levels are in `ledger_variant_movement.txt`). "Readings" are wave lines over all
difficulties and both lenses. "Medium money" is before the last wave, lens 0.

| Levels | Readings moved | Medium money |
| --- | --- | --- |
| 1, 2 | none | 0 |
| 3, 4, 5, 6 | 70/128, 65/128, 68/136, 74/144 | -203, -205, -255, -216 |
| 7, 8, 9, 10 | 96/192, 162/224, 118/208, 198/288 | -111, **+692**, -222, +68 |
| 11, 12, 13, 14 | 132/192, 183/240, 116/224, 226/272 | +281, +108, -125, +38 |
| 15, 16, 17, 18 | 200/256, 256/304, 210/272, 178/320 | +120, +227, +36, -149 |
| 19, 20 | 272/400, 378/480 | -10, +113 |

Over all levels, ground pressure moves by x0.55 to x1.80 and air by x0.79 to x1.20. Levels 8 and 11 move that much at least
partly because the old term counts per node, and they have 1 and 2 nodes. No tests were run on these readings.

## Harvest: what is built

The API and the parity table are in `rM7b1c\harvest_api.md`.

- **The rule** is `HarvestRule.BookCoins(loads, fullLoad, rules)` in `Scripts/Balance/`. `RichOre` (420) and `DeepLoad` (3)
  are in `BalanceRules`. The game uses it through `OreSeam` (one per level), and so do the bots. `PlanEvaluator` uses
  `HarvestRule.Coins`. The bot still buys one harvester, as before.
- **Book coins** are before the output upgrade and the income share. They count per level, when a load is dug. The load
  that crosses the line is full. With loads of 6 that can't happen (70 x 6 = 420).
- **Flag: 420 per level, not 140 x nodes.** The plan has both. They differ on level 8 (1 node) and level 11 (2 nodes),
  where 140 x nodes would be 140 and 280. I followed the text of this round's task.
- **Rounding:** `RoundToInt(3 x output)` gave nothing extra at tiers 2, 7 and 10. Now the remainder goes with the next
  load, for full and small loads alike. A test checks all 10 tiers. So full loads also change for players with the
  upgrade: tier 1 now gives 7.5 on average, and it gave 8. The upgrade screen shows that decimal (`0.#`).
- **What the player sees:** the floating amount is now what the purse got (`Wallet.Earn` returns it and `Drone.Paid` passes
  it on). The old number left out the income share. The card says "Deeper ore, smaller loads." (`base.drone_deep_ore` in
  `en.ui_menus.txt`). My first text wrapped. This one takes one row: the box is 224 high, as for the Repair card (it was
  253). `card_1080.png` and `card_720.png` are from the final text. I looked at the 1080p one, and for 720p only at the first
  text (it fitted, on two rows). There is no still of the floating amount; a test checks that the drone reports what the purse got.
- **Parity** (EditMode: the real `Drone`, nearest node only, one drone from second 0, the level's length plus 30 s). Levels
  3 / 10 / 17 / 20: the drone brings 347 / 541 / 510 / 635, the function says 353 / 547 / 515 / 644 (0.9-1.7% apart). It
  doesn't cover the node jitter or the docks. `Drone.Update` now calls `Step(deltaTime)`, so a test can fly a real drone.
- **Income on level 20 Medium: CALCULATED, not measured** (`rM7b1c\income.py`). It uses 1141 s, a trip of 7.54 s, and
  launches at 80 s and 200 s. Those are the earliest the level's own wave clock and energy allow (worked out on the stage).
  Old -> new: **one drone 798 -> 598, two drones 1504 -> 951.** The plan has 844 -> 621 and 1590 -> 995, so the new income
  is 3.7% and 4.4% below the plan (inside 10%). My trip is longer (7.54 s against 7.1 s in the plan). I didn't separate the
  causes.
- **Level 10 is deferred:** there is only the parity row above. The live runs stopped at about 300 s (183 and 268 coins):
  **don't use them.** One ended with a console error. I didn't find its cause (the Unity log has no exception outside
  the tests). Find it before you use `rM7b1c_harvest.sh`.

## Called creatures: one rule (`Levels/CalledRoads.cs`)

- If a boss walks its own route, nothing changes: what it calls takes the rest of that route. The same goes when an act
  holds it on the stretch of road that its route follows. Flyers never change.
- Otherwise a walker joins the nearest open road, **no further along than where the boss will join, and at least 1.4
  cells (`Enemy.BlockadeStopDistance`, now public) in front of every gate the boss had not passed when it left its road.**
  On another road, it has at least as far to go as the boss and still has every gate there ahead of it. Standing and fallen
  gates count alike.
- `Enemy.ReturnsTo` is where the boss will join. These acts set it: the rig entrance, both kinds of burrow, pool dives, the
  pool entrance and the walk back. If it isn't known, the boss's own place counts.
- **Callers:** `SpawnMinion` (calls and split), `SpawnEscort` (an act never moves a level boss, so nothing changes), crack
  creatures, and egg hatchlings (with the limits their mother had when she laid them). Not changed: spore pods (they don't
  walk) and the Shattered's shards (parts of the boss that each take their own road, by design).
- **Crack creatures can't appear in the current game** (read in the code): they need a burrow while the boss is enraged, and
  it only becomes enraged after its last burrow. Older than this round and not changed.
- **Known limit** (read in the code): if a boss leaves one road and will join another that shares its next waypoint, its
  progress on the first road counts on the second. A gate there could then wrongly count as passed. A creature
  still never joins further along than the boss will.

**Live, before (`stageB`) and after.** `rM7b1c_called.sh`, Medium, seeded, waves off, no guns, 4500 frames (90 s), logged
every fifth frame. Each run was done once, without and with driven burrows. The "after" runs were made before the harvest
patch and the removal of spot 1. The code of the rule hasn't changed since, apart from one comment.

| | Before | After |
| --- | --- | --- |
| Level 20, call at 15 s (5 Skitters; boss under the ground at (4.1,13.4)) | 18-20 s off the road, join it at 68, skip gates 27, 40 and 53, bite the base | join at 12, reach gate 1, gone there by 27 s |
| Level 20, base at the end (both runs) | **46.7%** | **100%** |
| Level 6, call at 15 s (a Gravemaw spawned by hand) | cross-country, past gates 61 and 67 without stopping; don't reach the base | join at 4, held at gate 1 |
| Level 6, base at the end (without / with driven burrows) | 100% / 80.7% | 100% / 82.9% |
| Arena, call at 15 s | cross-country, past gates 60 and 66 without stopping | join at 4, held at gate 1 |
| Arena, base at the end (without / with driven burrows) | 55.6% / 100% | 56.7% / 100% |

- **In all six pairs the boss's state, place and road progress match on every logged frame** (900 per run). Gate and base
  damage first differ after the first call (frames 1225 to 1895). I didn't trace each difference to its attacker.
- **The second call with driven burrows on level 6 also changes** (at 45 s, boss underground with progress 74.5, past gate
  3): the Skitters join at 69 instead of 76. They still reach the base.
- **Arena:** it is Shard Ridge (level 3), with its roads and gates, so the rule applies. One call at 75 s still comes out
  behind the gates (road 106). The boss had already got past them with its own quicksand dive, from road 33 to 102.
  That dive is older and wasn't changed. **The other five arena bosses were not run live.** A test on real data checks the
  rule's limits on the four other arena maps and on the arena's own level. That each act sets `ReturnsTo` is only
  read in the code. Also not run: other difficulties, forced rage and the hatchlings.
- **Level 6's own waves have no Gravemaw.** Their bosses are PackAlpha, CoreWisp and StormMatriarch, and an act never moves
  those three. So the bot game can't show the fix. **Medium seed 1, sensible bot, multiple 1, one game each:** old and new
  both won 18/18, with base 700/700, 18 guns built, 12 upgrades, 20 coins left and pressure 0.4014. So level 6 got neither
  easier nor harder. The new record also says 232 harvested.
- **One other field differs between the two records: gate damage per wave (field 21),** on 5 waves and by at most 0.0003.
  The total added up per gate is the same (478.6485). **The cause is inferred:** the field subtracts float sums of all the
  gates' health. The gate list comes from `FindObjectsByType<Tower>()`, which doesn't guarantee an order. In `ulp.py` I
  replayed made-up bites on five gates, and the order alone changes the total by 0.0003. The order wasn't logged in these
  two games, so this isn't proven for them. I didn't change the probe.

## Bot record

`Harvested` (the coins the purse got) and the money at the start of the last wave are **at the end of the note**:
`; harvested 232 last wave purse 59`, or `none` if the bot never reached the last wave. No field moves. The old and new
level 6 records both have 30 fields, and `pressure_report.py` and `pressure_wins.py` load both. The values I compared match
(result, coins and last purse; pressure in the report only). I didn't run the other readers. `RoundM7cRecordTests` (PlayMode)
passed 2 of 2 in clone w1. Through the Pipeline (`run_tests`) it found **0 tests**. That isn't a pass.

## Spot 1

- **Removed from level 20:** spot (3,8), its rock (1.6,10.2) and six closed cells: (1,9) (1,11) (2,9) (2,10) (2,11) (3,10).
  Only those eight entries are gone from the asset. The other rocks and cells are unchanged, and a test holds the landings
  at road 14, 24 and 64. A test also holds the return at (6,15), road 14, with its rock. In the "after" runs, which were
  made before the removal, it stood at (6.50,15.00). **No Gravemaw was run live after the removal.**
- **Spot indexes:** the cameo and the quakes use cells. The return and the last burrow go by road position. Only the look
  used the index, for how far each rock and its stakes are turned. It now counts from 1, so the other three keep their
  turn (read in the code, no new stills). The tests are listed below. **`rM7b1_four.sh` still has the old indexes:** use
  `SPOTS="0 1 2"`. The same goes for any other tool that passes a spot index to `rM7b1_force.cs`.
- **Boss ground:** only (1,10) `Open` -> `Fragile` and (3,11) `Open` -> `Rock`. Their two decor pieces are back (19 -> 21
  formations). Both cells are as they were before M7b-1.
- **Ledger:** 0 of those 4620 dump lines changed.

## Files and assets

- **New:** `Balance/HarvestRule.cs`, `Drones/OreSeam.cs`, `Levels/CalledRoads.cs`, `Tests/EditMode/RoundM7cTests.cs` and
  `Tests/PlayMode/RoundM7cRecordTests.cs`, with their `.meta` files.
- **Changed scripts:**
  - `Balance/`: `BalanceRules`, `CampaignModel`, `PlanEvaluator`, `Ledger` (one field and a comment; the formula is the old one)
  - `Bosses/`: `BroodKeeper`, `BurrowSignature`, `BurrowSpotView`, `ContinentBossBrain`, `HuntSignature`
  - `Drones/`: `Drone`, `DroneView`, `DroneWorld`, and `Game.Drones.asmdef`, which **now references `Game.Balance`** (as
    Combat and Levels do)
  - `Levels/`: `BalanceLedger`, `DroneController`, `EnemySpawner`, `OffRoadRoute`
  - Others: `Economy/Wallet`, `Enemies/Enemy`, `UI/BaseMenuView`, `UI/UpgradeScreen`, `Editor/LevelSpecs/LevelSpecs.Crystal.18_20`
- **Text:** `en.ui_menus.txt`. **Bot:** `BotRun`, `PressureProbeTests`.
- **Changed and put back (byte-identical to the start):** `FinaleModel`, `KillPurse`, `BalanceModelTests`, `RoundM4fTests`.
- **Changed assets (3):** `Level_C1_20.asset`, `Level_C1_20_albedo.png` and `Level_C1_20_emission.png`. The `Dlg_*` files have
  new dates but the same hashes.
- **Regen, run once:** `stage.sh run ApplyRoundM7b1c.cs ApplyRoundM7b1c.Run` = `ApplyCampaignLevels("C1_20")` and
  `ApplyLookVariants("C1_20")`. I ran it **after** the ledger had its old term back. It takes about 35 s and solves every
  level.

## Tests (EditMode unless it says otherwise)

41 classes in two batches of 10 and two of 11. 40 have no red now, and `CalibrationFitTests` was skipped. `RoundM7cTests`
passed 27 of 27, in the first and the last batch.

- **One red on the way:** `RoundM7bTests.TheValidator_TakesTheRocks_AndRefusesMisplacedOnes` still had the old spot
  indexes. I fixed them and reran the class: 31 of 31. There are no other reds in these classes.
- **`CalibrationFitTests` is NOT a pass:** 0 of 1, skipped. It still **overwrote `calibration.txt` and
  `calibration_waves.txt`** with a new fit. I put both back from my copy (byte-identical). What it wrote is in
  `rM7b1c\calibration_from_test\`. **Save both files before your full run, because it will happen again.** The calibration is
  still stale.
- `drone_lens.txt` changed (72 lines, from the new rule and trip time). The two ledger text files didn't. `Round83Tests`
  takes about 4.5 minutes.
- After the batches, only the card text and the PlayMode record test changed. I reran `LocalisationTests` (22 of 22).
- **Not run:** the full list, `PlanSearchTests`, and PlayMode apart from the record test and the two bot games. I didn't
  check the stored plans against the plan model's new income.

**FLAG, existing tests edited:**
1. `RoundM7bTests`: there are three spots now, so indexes and counts move down by one, and the validator cases still aim at
   the same spots. The mine test keeps its old start (road 3) as a fixed number. One check of the return changed, from "a
   spot before the share is passed over" to "the return lies at or past the share". The old check is now in
   `RoundM7cTests`, on a copy of the level with a spot at (3,8).
2. `Round88tTests.TheFreeHarvester_BringsLighterLoads` compared with `MineDepletionLoad` (10). That rule is gone, so the test
   now holds the 10 itself.
3. `DroneLensTests.Mined` (it feeds a report) now uses the shared function. That also shortens its trip (1 cell less each
   way).

## Tools (from the stage)

- **`rM7b1c_called.sh <chunks of 250 frames>`** (`NODE=19|5|arena`, `BOSS`, `DRIVE=1`, `RAGE=1`, `GUNS`, `NAME`). Read the log
  with `rM7b1c_called.py <log>`. **`RAGE=1` and the new `rM7b1c_arena.cs` (for `NODE=arena`) were added after the runs
  above and have never been run.** `rM7b1c\called_runs.sh` made those runs. `rM7b1c\bosses_runs.sh` (the other five
  arena bosses and the rage runs) is written but not run. The reader calls a gate skipped if the creature never came
  within 2 cells of it. If a boss dived past the gates first, the reader wrongly says "skipped" (as for the arena call at
  75 s).
- **`rM7b1c_solve.cs`** runs the wave solve in memory and lists the Easy floors. **Run it before and after any change that
  can reach the ledger, and compare the two files.** Don't judge by its count of waves that differ from the stored ones:
  the old code has those too (level 17 Easy, for example: 6 of 34). I didn't look into why. The regen still left all 20
  wave files with their old hashes.
- `rM7b1c_dump.cs` writes the ledger's money, pressures and Easy floors. Compare with `rM7b1c_dump.py <before> <after>`.
- `rM7b1c_card.sh` makes the card stills, and `ApplyRoundM7b1c.cs` is the regen. `rM7b1c_harvest.sh` is not reliable (see
  above).
- In `rM7b1c\`: `cmpboss.py`, `income.py`, `ulp.py`, `tests.sh` and `bots.sh`.
- Big bash heredocs failed to parse twice here, and then nothing in that command ran. Write larger files another way.

## Deferred or open

- **For the curator:** the ledger and the Easy waves of 12 and 17; 420 per level or 140 x nodes.
- **Deferred:** the live income runs; level 10 income; the plan's bot games on levels 10 and 17; arena runs for the other
  five bosses, the hatchlings and the forced rage; a still of the floating amount.
- **Older, not changed:** crack creatures can't appear, and the arena's quicksand dive passes the gates. `Tools/BalanceLab`
  was already out of step with the project (it sets `LevelFacts.MineStock`, which no longer exists).

---

# Round S5 M7b-1b (2026-11-29): the return to the road comes up at a known rock

**State.** Stage only: no copy-back, no commit, no `Docs/` edit, no regeneration. It compiles and both stage editors are
stopped. All 694 data assets, including the waves, have the hashes they had at the start. Remco's saves were not touched.
Evidence is in `C:\Users\remco\TowerDefenseWorkers\rM7b1b\` (stills in `report\`, M7b-1's files in `before\`).
The M7b-1 handover is below. I corrected the parts that no longer hold.

## Why 13.4 (measured live with `rM7b1b_why.cs`, and read in the code)

The total is right, but the 6 is not 0.08 x 75. `RoadPoint` takes the share of the waypoint **index**: 0.08 x 10 = 0.8,
rounded to waypoint 1, the corner (6,8) at road 6.00. That both give 6 is a coincidence on this road. Nothing is free straight
ahead of the corner, so it searches the next leg from 4 cells on: it comes up at (6,11), road 10.00, and the clip carries
it 3.45 to road 13.45. The log has it at 13.4. Point 10's rule is not affected. The old path still uses the index.

## What changed

- `BurrowLandings.TryReturn(share)`: the first landing at or past share x road **length**, in front of the first gate.
  It uses `_returnToRoadShare`; there is no new value. On level 20 that is spot 2, (6,15), at **road 14.0** (not 13; M7b-1's
  table was wrong). Without spots it returns nothing and the old code runs.
- `BurrowSignature`: `BurrowToSpot` is split into `PlanToSpot` and `BurrowTo`. The return uses both, with the same rise,
  walk and window. **My choices:** it throws no gun, keeps its 2.5x speed, and a mine doesn't stop it. All three are as
  before. A mine lengthens the window to 6.5 s (measured with a direct blast, not a real mine).
- The cue is now raised after planning, in the same frame, so a trip that can't happen is no longer announced. That also
  fixes ordinary burrows.
- If no line is found, it logs `[Boss] ... no line to the rock of (6, 15)` and uses the old dive. This happened live with
  337 guns and gate 1 fallen: no rock was announced, no window opened, it stood at (6.1,14.4), and the old gap of 3.45
  came back. The old code still marks the nearest rock as burst there.

## Window rules (`BurrowWindows`, new)

It keeps three things apart: which window was last, how far that was broken, and `Offered` (only after an ordinary burrow).
**The return window counts for the next ordinary burrow only.** Otherwise its broken value would stay until a new window
opens, and one broken return window would cancel every burrow. A window after an ordinary burrow keeps its value, as
before, **so breaking that window still cancels all later burrows, not just the next.** I left that: it also keeps the last
burrow inside the gates. It's a question for the curator.

**On level 20 a partial hit changes nothing.** From road 14 to 18, spot 3 is 10 to 6 cells ahead, and every shortened reach
(18, 14, 10) still holds it. Only a broken window (398 damage with the current bar) changes the next burrow.

## Live on level 20 (frames of 0.02 s)

| | Before (M7b-1) | After |
| --- | --- | --- |
| Stands on the road at | (6.1,14.4), road 13.4 | (6.5,15), road 14.0 |
| Spawn to the first road frame | 843 frames, 16.9 s (B 848) | 1004, 20.1 s (B 1009) |
| Hittable frames before that | 328 | 454 |
| Return rise: frames / hittable | 116 / 99 | 116 / 99 |
| Window | none | 126 frames (2.5 s) |
| Largest gap, drawn body to aim point (rise / window) | 3.45 / - | 0.12 / 0.03 |

- The frames are the same for both fights before the road, except the B trip. Total hittable frames: A 5486 -> 5451 (cut
  off at 120 s), B 1350 -> 1285 (it dies sooner).
- Every frame was logged and drawn with the game camera, without guns and with the B guns plus gate 1 fallen. Each run has
  225 hittable frames in the rise and window. Body pixels: at least 1156 / 1174 in the rise and 2428 / 2459 in the window.
  There is no jump. In the gun run's stills I saw no shot miss the boss. The shots and the blast just before it
  can be hit (around frame 777) fall among small creatures at its rock. Those are the Skitters below; the targets weren't logged.
- The cue names (6,15) as the dive begins (frame 323-324), with 3 s as its length, and the rock bursts on the first
  hittable frame. The whole warning is about 9 s.
- **Guns in its way (real placement check):** none of the five cells on its middle line takes a gun. Cells (3,13), (3,16),
  (5,13) and (5,16) do, and its flank reaches them (half width 1.1). As it faces east, its head also covers the guns in
  column 8 (see `3_return_close_guns.png`). Both are visual overlaps, shared with M7b-1's rise at spot 2. Nothing stands
  on its path. In the gun run, a cannon stood at (5,16).

## The 5.6 damage

**Spencer.** In the no-gun run, all 5.6 in the window in front of gate 1 came from `Game.Hero.Commander.StrikeOnce` (his
blade, seven hits of 0.8). It has no damage source, so the tool reads the call stack. It counts, so I changed nothing.
Read in the code: everything that calls `Hits.Deal` in a level is a gun or its effect, a path object, Spencer or his
abilities. No boss effect or minion does. **His 5.6 also keeps the last burrow inside the gates.** The return
window without guns took 0 damage: he wasn't there.

## Spot 1, (3,8)

Nothing in a fight uses it: it is at road 3, before the return share (road 6). No quake or cue uses it either: the one quake
with a cell uses (22,16), the cameo uses (10,22), and the other quakes have no cell. It is still drawn as a dormant rock
with stakes, has its own closed cells, and is checked by the validator. The briefing says "build where it comes up", so
**this rock misleads the player.** I didn't move or remove it.

## Level 6 and the arena (stage against `stageB`, both rerun, same seed, 0 and 10 guns)

Three of the four cases had 0 different game frames on the first run (level 6 without guns, the arena with 0 and 10).
**Level 6 with 10 guns did not:** 2501 against 2500 frames, and 1375 different lines. The boss was logged one frame earlier.
Shifted by one frame, 306 lines still differ: gun health in 285, boss health in 21 and one last digit of x. No
other field does. I reran that case three times on the same stage code: **0 of 2500 frames differ, all three times.** M7b-1's
own logs also match `stageB`. So I read the odd run as a tool start that was one frame off, not as a code difference, but I
didn't find what caused that frame. With the first of those reruns, 0 of 10,034 frames differ in all four cases.
Lesson: if the first position differs, rerun the case. Don't only shift it.

## Fights A and B (same seed, guns and bar 9956; each run twice, 0 different game lines; a check, not tuning)

| | A before | A after | B before | B after |
| --- | --- | --- | --- | --- |
| Return window, damage | none | 0 | none | **903** (broken, at 398) |
| Ordinary burrows / windows | 0 / 0 | 0 / 0 | 1 / 1 (793 damage in it) | **0 / 0** |
| End | alive, 120 s, cut off at road 61.6 | the same | dead on gate 1 (road 27) | **dead at road 18.7** |
| Lived from spawn (from the first road frame) | 120 (103.1) | 120 (99.9) | 43.1 (26.2) | 36.8 (16.6) |
| Damage dealt | 4107 | 4107 | 9956 | 9956 |

- **B's ordinary burrow is gone.** It broke the return window, so the first burrow was cancelled at road 16.2, which is the
  rule. The second came due at road 18.5, and spot 3 needs 18.0 or less. The third had nothing in reach either.
- **A's guns don't reach spot 2,** so it never hits the new window. Its first quarter falls past gate 1, where no spot is in reach.
- Neither set has an ordinary burrow with a window, or a last burrow past the gates. Two gun sets prove nothing about
  Remco's game. **But point 10 doesn't reliably show the ordinary burrow:** a defence strong enough to take the
  first quarter before road 18 can also break the return window. What every fight now shows, as long as a line exists,
  is the rise out of the rock and its window.

## Found, not changed: creatures called before it joins the road skip the whole defence

**Older than this round; measured in both codes.** Until it joins the road, the boss still has the route from the rig to
the base. `GravemawCall` (first at 15 s, 5 Skitters) uses it (`SpawnMinion` -> `RemainingRoute`). The Skitters run from
the rock straight across the map to the road's end, past every gate. On level 20 they were at x = 33-36 in both codes
(in the new code they start at x 4-5). On `stageB`, level 6 shows the same cross-country route (two in the list were off the road).
Whether they reach the base, and what they do to it, was not checked. A fix changes level 6 and the arena, so the curator has to decide.

**For M7b-2:** count that damage separately, so it isn't blamed on the boss. In waves-off fights, the Skitters near
(16.7,5.8) aren't the boss's. They stood there in every level 20 list, so they were on the field before it came.

## Files, tests, tools

- **New:** `Bosses/BurrowWindows.cs` (and `.meta`). **Changed:** `Bosses/BurrowSignature.cs`, `Levels/BurrowLandings.cs`,
  `Tests/EditMode/RoundM7bTests.cs`. No other script or test differs from M7b-1.
- **Tests:** 20 classes in two batches of 10, **205 of 205** on the final code: RoundM6, M6c, M6d, M7a and M7b, and the
  burrow, boss, level, threat, S5 follow-up and environment classes. RoundM7bTests went from 17 to 31. **No existing test
  was edited.** While writing the new ones I corrected two of my own expectations: road 14, not 13, and spots for the shortening.
  Not run: the full list, the ledger, the bots and PlayMode.
- **Tools:** `rM7b1b_return.sh` (the return: `GUNS`, `WALL`, `FALL`, `PICS`, `STRIKE`, `WHY`, `CELLS`, `OTHERS`), `rM7b1b_why.cs`,
  `rM7b1b_cells.cs` and `rM7b1b_others.cs`. `rM7b1_log.cs` now logs who dealt the damage (`by`) and the cues (`ann`, `up`)
  after the `#`. In `rM7b1b/`: `win.py` (windows and sources), `stage_runs.sh`, `stageB_runs.sh` and `rerun.sh`.
  `stageB` also has `rM7b1b_return.sh` and `rM7b1b_others.cs`. `rM7b1_guns_arg.txt` now holds set B.
- **Stills:** `1_return_rise_bare.png`, `2_return_rise_guns_gate1_fallen.png` and `3_return_close_guns.png`.
- **Not checked:** a real mine, higher speeds, a build, the low profile, the real wave 60 and Psycho.

---

# Round S5 M7b-1 handover (2026-11-29), for M7b-2

**State.** Everything is in the stage only: no copy-back, no commit, no `Docs/` edit. It compiles. Both stage editors are
stopped. Never run `stage.sh make` again. No health, money, harvest, wave or difficulty value was changed; all 20
`Waves_*.asset` files have their old hashes. `stageB` holds the project's code (M7a), plus this round's tools. Remco's
saves were not touched. Evidence: `C:\Users\remco\TowerDefenseWorkers\rM7b1\` (stills in `report\`).

## What changed

1. **One landing rule** (`Levels/BurrowLandings`, `BurrowLanding`, `RoadLine`). For every burrow to a known spot, the boss
   stands on the middle of its own road where the road passes the spot. If that is within `BurrowPower.GateClearance`
   (3 cells, new) of a gate, on either side, it stands in front of that gate instead. It uses the level's gates, so
   standing and fallen gates count the same. Guns play no part. The plan (`BurrowSpots.Of`), the way to the landing and
   the throw all use this landing. The cue keeps the spot's own road point as its key (the same place on level 20).
   A mine that stops the trip uses the same rule (`StandNear`).
2. **An ordinary burrow no longer passes a gate** (`BurrowTarget.Plan(nextGateProgress)`). Read in the code: from road
   43 to 59 it could pick the spot behind gate 3. Only the last burrow may pass (D6; `windowOffered` is unchanged).
3. **One position** (`Bosses/BurrowRise`, `BurrowSignature.BurrowToSpot / RiseOntoRoad`). The trip now ends at the rock. The clip
   carries the game position, then the boss walks onto the road. `EnemyView.Displace` and `ShownPosition` are gone. The
   view takes the clip's own travel out of the pose (`PlayScripted(carried: true)`, `ModelClipPlayer.TravelOf`). The travel is
   baked data: `ModelClip._travel`, 97 values, from `BossTravelBaker` (also called by the creature build).
   `GateClearance` 3, `OntoRoadSeconds` 0.9 (M7a's constant, now data) and `OntoRoadSpeed` 3 are code defaults; the asset
   has no line for them. A way too long for 0.9 s (only after a mine) is walked before the window opens.
4. **The missing body was real.** See below. Fixed with `LoopUnder`, `HandOverTravel` and a guard in `PoseBrace` (view only).
5. **Rocks are gameplay data.** `LevelValidator` checks them (`CheckBurrowRocks`, `CheckBurrowLandings`).
6. **Harvest drone stream:** `LevelSession.OreStream` (3) -> `DroneController` -> `DroneWorld.OreDraws`. One stream per
   level, shared by its harvest drones. Seeded games with a harvest drone can change.

The crack line to a known spot draws from `UnityEngine.Random` again, as before M7a. Nothing in the game reads that
stream for harvest any more.

## Landings, level 20 (measured live; old values from `rM7a_spots.cs`, rerun this round)

| Spot | Old breakout -> stand | New rock -> stand (road) |
| --- | --- | --- |
| (3,8) | (7,8) -> (10,8), off the road | (1.6,10.2) -> (3,7.5) (3) |
| (6,15) | (6,19) -> (6,22) | (4,14.5) -> (6.5,15) (14; corrected by M7b-1b, was 13) |
| (10,22) | (14,22) -> (17,22), **behind gate 1** | (8.3,24.3) -> (10,21.5) (24; gate 1 is at 27) |
| (37,16) | (37,12) -> (37,9), off the road | (39.3,16) -> (36.5,16) (64; corrected by M7b-1b, was 65; behind every gate) |

The way from each rock to its stand crosses only road and closed cells. All four spots were also forced live with no guns.
With 337 guns and gate 1 fallen, the first three landed in the same places. **The fourth found no line to dive along and
used the existing fallback (roar, walk on).** The EditMode test covers the landing and a crack line to all four, with and
without guns and with gate 1 standing and fallen; it doesn't run the dive itself.

## Timings (frames of 0.02 s, known spots)

| | Before | After |
| --- | --- | --- |
| Rise (Surfacing) | 116 | 116 |
| of which it can be hit | 99 | 99 (the first 17 are under the ground, as before) |
| Window | 126 | 126 (326 after a mine, 2.5 + 4 s) |
| Largest gap, drawn body to aim point (rise / window) | 3.65 / 3.04 (spot 3), 4.26 / 3.50 (spot 4) | 0.12 / 0.03 |
| Spine height, lowest in the window | -0.53 (under the road) | 0.47 |
| Third mine strike: rise before its window | not run | 173 frames, 156 hittable (it walks 2.5 cells back round the gate first) |

Trips change because they end at the rock: 110 -> 97 frames in the run without guns, 404 -> 175 in fight B (8.06 ->
3.48 s underground). **The throw** takes the gun nearest to where the boss is at the throw moment, within the same
4 cells (before: within 4 cells of the spot cell). Three live throws started from the cell where it is drawn, at 1.17,
1.31 and 2.10 cells from the gun. So the set of guns it can throw is different: it's now those near the rock.

**Not changed, on purpose:** the rig entrance and (without known spots, or in its fallback) the return dive share their
code with level 6 and the arena. They have no window. Their body is still drawn up to 3.45 ahead of the aim point for 57
hittable frames (1.1 s) each. On level 20 that is now only the rig entrance (M7b-1b) and the fallback. Gate climbs have gaps of 2.6 to 4.0 too. **Guns still visibly miss there.**

## The missing body (real, live game camera, normal culling)

- Old code: the body's 2,700 pixels drop to 35 (11 after the return dive). For one frame it is drawn up to 3.5 ahead.
  Then it is under the road and comes back over about 9 frames. This happens after every breakout, so also on level 6 and
  in the arena (measured there in the frame logs, not in pictures).
- Cause 1: a held clip that has ended has no fade-out left, so `StopOnce` cuts it at once. What showed was the
  `BurrowTravel` loop under it. Now Idle is put under the clip first. Cause 2: the position jumped a frame before the pose did.
- Cause 3, found with this round's tool: `IsBesieging` stays as it was while a mechanic directs the boss, so a half-wound
  blow pose stayed on. Pitched nose down, the rise sank 0.95 under the road (58 pixels). My tool had let the boss
  attack the gate. Read in the code, not reproduced: a boss hitting Spencer as a threshold comes due can get there too.
- After: 900 drawn hittable frames over the four spots, with at least 886 body pixels in the rise and 2,130 in the window. The
  cameo is clean on 176 frames, but that was without the focus moment: the real wave-29 moment was not run.

## Level 6 and the arena

`rM7b1/same.sh`: the same session seed on both codes, waves off, no harvest drone, with 0 and 10 guns on each level. The
game fields of **0 of 10,034 frames differ** (position, heading, concealment, progress, health, window, gun health, throws; 3
throws in each gun run). This was run on the final code. Only the view differs (the fixes above).

## Sanity fight (not tuning; `rM7b1_fight.sh`, Medium, bar 9956.25, same guns and seed, waves off)

`rM6c_boss.sh` can't set a bar or a session seed, and it logs no frames, so it was not run itself: `rM7b1_fight.sh` is the
same fight with those three. Both runs are cut off at 120 s (6000 frames).

| | Set A (12 guns, 1 upgrade) | Set B before | Set B after |
| --- | --- | --- | --- |
| Spot burrow | none (roars) | stands at (17.4,22), behind gate 1 | stands at (10,21.5) |
| End | alive at 0.82 of the road, same before and after | **alive** at 0.91 | **dead** on gate 1, at 0.36 |
| Seconds from spawn (from its return to the road) | 120 (105.5), cut off | 120 (105.4), cut off | 43.1 (28.5) |
| Damage dealt | 4107 | 4644 | 9956 |
| Damage in the window | no window | 278 | 791 (398 breaks it) |
| Cells past gate 1 (road 27) | 34.6 | 41.1 | 0 |

Set A never uses the changed code, so it says nothing about it. I then picked set B (26 guns, 2 upgrades) on one condition,
fixed before I saw any old-code result: it must burrow to spot 3 on the new code. It met that on the first try. The new-code
fights were run twice and repeat exactly; the old-code ones were run once. **With set B the fight is clearly easier.** Two gun
sets don't show what Remco's game would be like, and nothing here shows why his boss died so fast.

## For the measurements of M7b-2

- **The last burrow past the gates will be rare.** It needs an untouched window, and the landing in front of gate 1 is in
  its kill zone. Even without guns Spencer's blade dealt 5.6 damage in that window (M7b-1b), and the last burrow
  was cancelled. In the old run without guns the window was behind gate 1, nothing hit it, and it passed the gates.
- **Spots, after M7b-1b:** spot 2 (road 14) is where it returns. Spot 1 (road 3) can't be used. The first one an ordinary
  burrow can take is spot 3 (road 24), and it must be due before road 18. Spot 4 is at 64. The sanity fight above is
  the old return: use the M7b-1b one.
- M6c's bars (9956 / 22899) were measured on the old landing.
- **Ledger:** only level 20 changed. Hard wave 60 1.57 -> 1.53, Psycho wave 60 2.35 -> 2.39, Psycho wave 48 1.46 -> 1.41 (cap
  1.40), wave 53 1.93 -> 1.92: back to the values from before M7a. 20 wave lines differ in all, the others by 0.02 at
  most. Eleven monoculture lines differ, all on level 20. The bot was not replayed.
- **Boss ground:** level 19 is identical. On level 20, (10,6) and (8,5) go `Open` -> `Fragile` (as before M7a), (1,10) `Fragile`
  -> `Open` and (3,11) `Rock` -> `Open`. The decor on those last two is gone; both cells stay closed to guns.
- **Closed cells:** 16, as before. Now (1,9) (1,11) (2,9) (2,10) (2,11) (3,10), (3,14) (3,15) (4,13..16) (5,14) (5,15), (8,23)
  (9,23). Rock 4 closes none. The nearest to a gate is 4.12 cells. M7a's 16 are open again.
- The calibration was already stale (the generator warned).

## Files

- **New:** `Levels/RoadLine.cs`, `BurrowLanding.cs`, `BurrowLandings.cs`; `Bosses/BurrowRise.cs`;
  `Editor/BlenderModels/BossTravelBaker.cs`; `Tests/EditMode/RoundM7bTests.cs` (and their `.meta` files).
- **Changed scripts:** `Boot/LevelBootstrapper`; `Bosses/` `BossClip`, `BossRoutes` (`CrackBeyondField`), `BurrowSignature`,
  `BurrowSpots`, `BurrowSpotView`, `BurrowTarget`, `WeakPointView`; `Core/ModelArt/` `ModelClip`, `ModelClipPlayer`; `Drones/`
  `Drone`, `DroneWorld`; `Enemies/` `BurrowPower`, `EnemyView`; `Levels/` `DroneController`, `LevelDefinition`, `LevelSession`,
  `LevelValidator`; `Editor/` `BlenderArtBuilder`, `CampaignLevelSpec`, `LevelSpecs.Crystal.18_20`; tests `BurrowTargetTests`,
  `RoundM7aTests`.
- **Changed assets (4):** `Data/Art/Gravemaw.asset` (`_travel`), `Data/Levels/Level_C1_20.asset`, `Level_C1_20_albedo.png`,
  `Level_C1_20_emission.png`. Tools: the two ledger files, the `rM7b1_*` tools, and the argument files `frames_arg`,
  `r88c_cam_arg` and `rM4e_gate_arg` (run state only).
- **Regen, run twice (the second after the rocks moved):** `stage.sh run ApplyRoundM7b1.cs ApplyRoundM7b1.Run` = `BossTravelBaker.Bake(Gravemaw)`,
  `ApplyCampaignLevels("C1_20")`, `ApplyLookVariants("C1_20")`. The other M7a steps (landmarks, span shoulders) don't
  apply to level 20. No new text keys.

## Tests

31 classes in three batches of 10, 11 and 10, after the last code edit: **306 of 306**. These are the burrow, boss, level, layout, environment, decor,
creature, clip, drone and ledger classes, RoundM6, M6c, M6d, M7a and M7b, and Round88b (threat), 88r and 88t. Not run:
the full list (yours), and the PlayMode tests.

**FLAG, existing tests edited:**
1. `BurrowTargetTests.AnOrdinaryBurrow_MayAlsoCarryItPastAGate_AndSaysSo` pinned the old plan. It is now
   `..._NeverCarriesItPastTheNextGate`, by point 0. The new parameter defaults to infinity, so other callers are unchanged.
2. `RoundM7aTests.ABossTakenOffTheField_IsNoLongerShownBesideItsPlace` was removed: it tested `Displace`, which is gone.

## Tools (from the stage, `TD_STAGE_GRAPHICS=1 stage.sh start`; one graphics editor at a time)

- `rM7b1_four.sh`: forces each spot. `SPOTS="0 1 2 3"`, `WALL=1`, `FALL=1`, `STRIKE=45`, `PICS=1` (live frames), `NAME`.
- `rM7b1_boss.sh <guns> <chunks>`: logs every frame. `NODE=5|arena|19`, `GATE`, `PICS=1`, `NODRIVE=1`. `rM7b1_arena.cs` enters the arena.
- `rM7b1_fight.sh <chunks>`: copy `rM7b1_guns_A.txt` or `_B.txt` over `rM7b1_guns_arg.txt` first. `rM7b1_bar.cs` sets the bar
  and can be changed to a very large one for point 3.
- `rM7b1_rocks.sh` (stills and cameo), `rM7b1_clip.cs` (bones of a clip). Outside the stage, in `rM7b1/`: `an.py` (log summary),
  `cmp.py` with `same.sh` (level 6 and arena), `px.py` (pixels), `place.py` (first search for rock cells), `tests.sh`.
- `PICS=1` chunks can report a 5 s pipeline timeout while the editor finishes the work. Check the log, not the message.
- Stopping a background task doesn't stop its child shells. Stop those by script name.

## Not checked, or checked before the last edit

- The last code edit only affects a way too long for 0.9 s, which needs a mine. After it, I reran the bare and strike runs,
  both fights, the level 6 and arena replay, and the tests. I did not rerun the picture runs, the 337-gun run or the cameo
  run. They did run on the final rocks and with the pose fix.
- Not run: higher game speeds, a player build, the low quality profile, a real mine, and the fallback without a rock (EditMode
  only). The strike was a direct blast through the tool.
- (Fixed in M7b-1b: `SurfaceAnnounced` is now only raised when the dive is possible.)
- While a boss is in an act, `PathProgress` and `DistanceToGoal` keep their old values, so guns still rank it as if it were
  where it dived. This is older than this round and was not changed. Range, aiming and hits use its position.
