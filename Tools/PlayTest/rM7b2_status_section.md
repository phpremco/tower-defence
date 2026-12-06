<!-- Rounds S5 M7b-1, M7b-1b, M7b-1c and M7b-2: belongs at the end of Docs/STATUS.md, after round M7a. The agents may not write Docs/. -->

## Rounds S5 M7b-1 to M7b-2: the Gravemaw's landing, harvest, the length lift, Roller stampedes (2026-11-29)

Not committed. **NOT copied back.** Everything of the four rounds is in the stage only
(`C:\Users\remco\TowerDefenseWorkers\stage`). The stage compiles with 0 errors and 0 warnings and the full test list is
green, but ruling 19's confirmation failed: in the fight tool the LOW gun set loses to the Medium Gravemaw bar of 9956,
so the curator decides before anything reaches the project (rulings 19 and 23). Evidence:
`TowerDefenseWorkers\rM7b1\`, `rM7b1b\`, `rM7b1c\` and `rM7b2\report\`. Words: **measured** = run in the stage or on a
clone, **calculated** = from stored data by a script, **read** = read in the code or data, **not checked** = neither.

### 1. What the four rounds changed

| Round | Change | State |
| --- | --- | --- |
| M7b-1 | One landing rule for every burrow to a known spot (`BurrowLandings`, `RoadLine`): on the road, in front of the next gate. One position for the boss (the trip ends at its rock, the clip carries the game position; `EnemyView.Displace` is gone). The missing body after a breakout is fixed. Rocks are validated level data. The harvest drone has its own random stream | accepted (rulings 10-13) |
| M7b-1b | The return to the road after the rig entrance comes up at a known rock (level 20: (6,15), road 14) with a rise and a weak-point window. `BurrowWindows` keeps the return window apart: it never permits the last burrow past the gates | accepted (ruling "after M7b-1b") |
| M7b-1c | Creatures a boss calls join a real road, no further than the boss will and in front of every gate it had not passed (`CalledRoads`). The harvest rule: 420 book coins of rich ore per level in full loads of 6, then loads of 3 (`HarvestRule`, `OreSeam`); the floating amount shows what the purse got; the drone card says "Deeper ore, smaller loads.". The bot record carries `harvested` and the purse at the start of the last wave. Spot 1 (3,8) of level 20 is removed | accepted (ruling 24) |
| M7b-2 | The length lift, the walker shares of level 20, five Roller stampedes, one regen of levels 13, 18, 19 and 20 (and a second for one pack size), the Gravemaw measured, four bot games, the full test list | this section |

Known and flagged, unchanged: the wave ledger keeps its old ore term (ruling 22: with the new income the solve would
deal other Easy waves on levels 12 and 17), so ledger money is not the new harvest income. `InputHash` holds the lift
but not `RichOre` and `DeepLoad`: no ore rule was ever in the hash (`MineYield`, `MineDepletionShare` and `HarvestLoad`
are not), so they were left out the same way. The calibration stamp was stale and still is; it was not re-stamped.

### 2. The length lift (ruling 2)

`BalanceRules.RampLengthWaves = 45`, `RampLengthPower = { 0.75, 1.5, 1.5, 0.75 }`, `WaveFormula.Lifts / Lift`, applied in
`WaveSolver.Solve` after the ceiling, behind a branch, and not to an air raid:
`lift = (waves / 45) ^ (power x phase)` for a level longer than 45 waves, exactly 1 otherwise. Only levels 19 (50 waves)
and 20 (60) are longer. Level 20 Medium and Hard: x1.11 at a quarter, x1.24 at half, x1.38 at three quarters, x1.54 on
the last wave; level 19: x1.17 at the end; Easy and Psycho take half the power (x1.24 and x1.08 at the end).

Walker shares with it (ruling 21, first tries, not tuned): `DrillWalkers` Hard 0.97 -> 0.8, Psycho 1.25 -> 1.1.
`KestrelWalkers` unchanged.

**Stored waves that changed (measured: `rM7b2\waves_diff.py` against the copies of before; the expectation was written
first, `report\expected_waves.md`): 413 waves, none unexpected.**

| File | Changed | As expected? |
| --- | --- | --- |
| `Waves_C1_01..12`, `14..17` | nothing, byte-identical | yes |
| `Waves_C1_13` | wave 24 on Medium and Hard (Rollers). Every wave also gained the line `_continentBossHealth: 0` | the line is the default of a field the file was written before (M6c); no value moved. Not foreseen, explained |
| `Waves_C1_18` | wave 33 on Medium, Hard and Psycho | yes; Easy and waves 36, 38, 39 untouched |
| `Waves_C1_19` | Easy 46, Medium 45, Hard 44, Psycho 43 of 50 waves: the multiplier x lift; wave 1 and every raid identical; the groups of wave 33; the level bosses' `_bossHealthScale` falls as the multiplier rises | yes |
| `Waves_C1_20` Easy, Medium | 56 and 55 of 60: x lift; wave 1 and the raids identical; the groups of waves 34 and 47 | yes |
| `Waves_C1_20` Hard | all 60: x 0.8247 (the share) and x lift off a raid | yes (the prep's "raids identical" no longer holds with ruling 21's share) |
| `Waves_C1_20` Psycho | 59 of 60: x 0.88 and x lift. Wave 36 is the same to three decimals: share x lift = 1.0002 there | yes |
| `Level_C1_20.asset` | `_balanceTargetScale` Hard 1.746 -> 1.44, Psycho 2.25 -> 1.98 | yes (the share is recorded there) |
| `Level_C1_13.asset` | new default fields (`_burrowRocks: []`, `FlowAtlas`, `FlowSpeed: 0`, `_spans: []`), the dead `_mineStock` gone | serialisation only, explained |

Wave 60's `_continentBossHealth` (the Gravemaw's own multiplier) did not move. No other data, prefab, settings or
terrain file changed (1529 hashed files; `rM7b2\md5_before_all.txt`).

**Boss ladder (measured, `report\ladder_1.out` against M6d's):** no level boss bar moved beyond the rounding of its
stored scale (8 lines differ by 1 to 3 hit points). No floor binds: Kestrel Drop Medium's floor rose to 4153 against a
bar of 4690, Drillhead Psycho's Warlord 6109 against 7665.

**Real ratio per block (calculated from the stored waves, `report\blocks_after.txt`; health per coin earned so far:
start, kills and one harvester under the new rule; the Roller waves are in it):**

| | 0-10 % | 10-25 % | 25-50 % | 50-75 % | 75-90 % | 90-100 % |
| --- | --- | --- | --- | --- | --- | --- |
| 20 Easy | 0.49 | 0.46 | 0.65 | 0.70 | 0.98 | 1.07 |
| 20 Medium (before: 0.78 0.72 0.98 1.02 1.27 1.43) | 0.79 | 0.77 | 1.16 | 1.32 | 1.82 | 2.23 |
| 20 Hard, share 0.8 | 0.52 | 0.50 | 0.66 | 0.76 | 1.07 | 1.25 |
| 20 Psycho, share 1.1 | 0.45 | 0.58 | 0.84 | 1.14 | 1.64 | 1.87 |
| 19 Easy | 0.61 | 0.54 | 0.66 | 0.94 | 1.22 | 1.15 |
| 19 Medium | 1.00 | 0.87 | 1.12 | 1.63 | 2.13 | 2.05 |
| 19 Hard | 0.82 | 0.72 | 0.72 | 1.02 | 1.36 | 1.59 |
| 19 Psycho | 0.68 | 0.75 | 0.86 | 1.55 | 2.22 | 2.55 |
| for scale: 17 Medium / 18 Medium | 0.76 / 1.10 | 0.62 / 0.91 | 1.17 / 1.34 | 2.09 / 2.57 | 2.41 / 2.79 | 2.28 / 2.51 |

### 3. Roller stampedes (ruling 18)

> **Corrected by M7b-4 and M7b-5 (measured live on Medium):** levels 7-20 have no spawn-origins asset, so Rollers written
> to a nest (13 w24, 18 w26, 19 w33) come in at the **road start**, in front of every gate, not out of the nest. The
> nest lines and the "How" column below are what the data asks for, not what the game does. Level 18's wave 33 stampede
> was **withdrawn** in M7b-5 (ruling 34): that wave is M6d's again on every difficulty.

Stored counts (measured in the data). As played they are times the difficulty's count multiplier (0.9 / 1 / 1.3 / 1.65).

| Wave | Easy | Medium | Hard | Psycho | How |
| --- | --- | --- | --- | --- | --- |
| 13 w24 | 6 (as it was) | 10 | 8 | 6 (as it was) | written surprise out of the mesa's rift; one more Roller walks in the front |
| 18 w33 | none (unchanged) | 16 | 12 | 10 | written surprise out of the lava channel, in place of that wave's bats |
| 19 w33 | 12 | 12 | 9 | 7 | written surprise out of the ravine nest (35,5) |
| 20 w34 | 9 | 9 | 9 | 9 | a one-wave troop, pack 5: Easy and Medium 5 on one road and 4 on the other; Hard and Psycho 2 + 3 on one road, 4 on the other |
| 20 w47 | 16 | 16 | 14 | 14 | a one-wave troop, pack 4: Medium 9 on one road, 7 on the other |

- **Deviation from the prep (flag):** with pack 4 the nine Rollers of Medium's wave 34 left the leaning road under
  half of the wave (27.2 of 56.9 points, `rM6c_packs.cs`). Packs of 2, 3, 5, 6 and 9 all pass. The prep's first fallback
  was 3, which deals 3 + 4 + 2; I took 5 because it keeps Easy and Medium at two packs, one a road, as designed. That
  cost the second regen (only wave 34 of level 20 changed in it). Wave 47 stays at pack 4.
- **Level 19's nest (read in the code and the data, no still):** the ravine nest is at (35,5). A nest's creature makes
  for the nearest road cell (`OffRoadRoute.Build`), here the first leg of the long road at about (35,1), 8 cells from
  its start. The three gates of that road, (9,9), (15,9) and (21,9), all lie further along. Not seen in a still.
- **Level 18 (read, not seen):** the channel's nest (21,15) lies as far from the first leg (y 19) as from the third
  (y 11), where gates (37,11) and (31,11) are already behind. The stampede of wave 26 uses the same nest since M6, so
  this is not new, but nobody has looked at where it joins.
- **Stills: none taken this round.** One per stampede is owed (the pack is visible, it comes from the planned place).

### 4. The Gravemaw (ruling 3, ruling 19)

Tool: `Tools/PlayTest/rM7b2_fight.sh` (level 20 Medium, waves off, session seed 7 and `UnityEngine.Random` seed 7,
Remco's 19 cells and kinds from his log, nothing driven). Logs and the reader's output: `rM7b2\report\fights\`,
`rM7b2\fightlog.py`, `rM7b2\timeline.py`. All 19 guns were built, none refused.

**Permanent upgrades (measured, logged by `rM7b2_upgrades.cs` in every fight).** The stage's own session carries
**none**: every fight of M7b-1 and M7b-1b ran on a plain save. Set in memory through the probe's own in-memory
`ProgressService` (no save file):

| Set | Guns | Upgrades | Proof on the guns that stand (book -> as fired) |
| --- | --- | --- | --- |
| plain (stage) | all level 3 | none | Pulse Rifle 10 damage, range 4, interval 0.167; Cannon 118.26; gates 500; base 600 |
| HIGH | all 19 at level 3 | Remco's: PulseRifle Damage/Range/FireRate 4/4/4, Cannon Damage 3 and Range 1, BlockadeHealth 2, Base_Weapon 1, Perk_QuickReload | Pulse Rifle 10 -> 14, range 4 -> 4.8, interval 0.167 -> 0.119 (60 -> 117.6 a second); Cannon 118.26 -> 153.74, range 4 -> 4.2; gates 700; base 600 |
| LOW | first nine at level 3, ten at level 1 | the bot games' player of level 20 Medium (`ProbePlayer.StateFor`): Damage 2, Range 2, FireRate 1 on all seven gun kinds, BaseHealth 2, BlockadeHealth 2, Hero_Damage 2, Hero_Health 2, three perks | Pulse Rifle 10 -> 12, range 4 -> 4.4, interval 0.167 -> 0.152; Cannon L3 118.26 -> 141.91; Railgun L1 40 -> 48; gates 700; base 800 |

**Clock:** "road clock" = seconds from the first frame the boss is in state `Road` and can be hit (20.06 s after spawn
in every fight, at road 14.0). The return rise and its window (4.5 s, hittable) come before it and are in the damage.

| Fight (measured) | Bar | End | From spawn / road clock | Where | Dealt | Windows | Base |
| --- | --- | --- | --- | --- | --- | --- | --- |
| HIGH, huge | 400 000 | alive at 180 s | - | climbing the base's gate | 11 638: 11 584 before gate 1, flat from 50 s on | return window 191 | 5 of 600 |
| LOW, huge | 400 000 | level lost at 180 s | - | at the base | 9528, flat from 53 s on | return window 96 | 0 of 800 |
| **HIGH, 9956 (the anchor)** | 9956 | **the base fell with 65 of its bar left** | 165.0 / 144.9 | at the base, road 75 | 9891: 9519 before gate 1 (35 s), 372 after | return window 191 of 398, not broken | **0 of 600** |
| **LOW, 9956** (twice, 0 of 8434 frames differ) | 9956 | **the base fell with 3347 left** | 168.7 / 148.6 | at the base | 6609: 6369 before gate 1 (33 s) | return window 96, not broken | **0 of 800** |
| LOW, 7622 | 7622 | dead | 52.5 / 32.4 | road 24.5, coming down from gate 1 | all | return window 96 of 305 | 800 of 800 |
| HIGH, 7622 | 7622 | dead | 49.6 / 29.5 | road 23.8, in front of gate 1 | all | return window 191 of 305 | 600 of 600 |

Damage on the road clock (10 s steps): HIGH at 9956: 268, 2114, 4404, 7096, 9562, then flat to 120 s, 9891 at the
end. LOW at 9956: 192, 1625, 3474, 5515, 6513, 6609, flat. In every fight: three times under the ground, all of them
the rig entrance and the return; **no ordinary burrow, no window after one, no last burrow past the gates, no gun
thrown.**

What the fights say:

- **The rule gives 7622, under the floor.** `B = min(HIGH's damage 75 s on the road clock, 0.8 x LOW's damage when it
  passes gate 3) = min(11 596, 0.8 x 9528) = 7622`. Under HIGH's 60 s mark too (11 596): both targets can't be met.
  Ruling 19's floor then says 9956. **LOW loses to 9956, and so does HIGH, by 65 hit points.** By rulings 19 and 23
  that blocks the copy-back.
- **HIGH at 9956 takes 144.9 s and loses. That is over 45 s: the fight setup is weaker than Remco's real game** (he
  said his boss died almost at once on a gate, on the old landing). Nothing here is his 60-90 s. The tool has no
  crowd, and also no Spencer in the fight, no drones, no path objects and no coins spent during the fight; only seven
  of his 19 guns reach the north road, all before gate 1.
- **Why the huge bar reads higher than the real one (measured in the timelines, the exit read in
  `ContinentBossBrain.Straddling`):** with 400 000 no threshold comes due, and the boss lies on gate 1 for 21.5 s
  until it falls, inside his guns (5297 damage there). With a real bar a threshold comes due while it straddles the
  gate, "its mechanic calls it away" at the end of the loop, and it climbs down behind the standing gate after 3.2 s.
  It then roars at road 31 (no spot in reach) and walks on. So a due burrow that finds no spot works as a short cut over
  gate 1. Open design point.
- **The signature shows once.** With his guns every threshold came due between road 18.4 and 24.6, and an ordinary
  burrow needs a spot ahead before road 18. All of them became a roar. What a fight shows is the return rise and its
  window (not broken at 9956 by either set: 191 and 96 of 398). Open design point (ruling "for M7b-2").
- **At 7622 both sets kill it in front of gate 1** in about 30 s on the road clock. LOW has little room there: it dies
  while it climbs down from gate 1, about 2.4 s before it would stand behind it.

**Second check, the full bot game (ruling 20; measured, seed 1, sensible bot, lifted waves, bar 9956):** won 60 of
60, base 800 of 800. Boss lines: "Gravemaw 9956 hp died at 0.31 of the road after 46.6 s; first gate not reached" (26.5 s
on the road clock, at the rock in front of gate 1). The bot stands 57 guns against Remco's 19 and holds its first kill
zone on that road. So neither the boss nor the crowd decided wave 60 for the bot.

**Bars as they stand (`DrillFinaleBoss` unchanged, `{ 0.3, 0.25, 0.4, 0.6 }`):**

| | Bar | Status |
| --- | --- | --- |
| Easy | 6500 | not measured. The rule (0.63 x Medium) says 6272; not applied while Medium is open |
| Medium | 9956 | the floor of ruling 19. **Not confirmed:** LOW and HIGH lose to it in the fight tool, the bot's full game beats it |
| Hard | 22 899 | kept (never under today's without a measured loss to the boss). The rule (1.4 x Medium) says 13 939. The bot's full Hard game beat it: "died at 0.31 of the road after 46.8 s". No fight with a human layout |
| Psycho | 49 283 | kept, not measured |

### 5. Bot games (measured; seed 1, sensible bot, multiple 1, two clones; node = level - 1)

| Unit | Result | Base | Purse at the last wave | Harvested | Reading |
| --- | --- | --- | --- | --- | --- |
| 20 Medium (`19:1:sensible:1`) | won 60/60 | 800/800 | 17 | 650 | too easy for the bot: gates lost 385 hit points in all 60 waves, the base 7.2 on each of waves 45 and 55. 59 guns, 69 upgrades |
| 20 Hard (`19:2:sensible:1`), share 0.8 | won 60/60 | 900/900 | 11 | 764 | too easy for the bot: gates lost 901 in all, gun wear 3219. A step easy; the fallback 0.72 is not needed, a higher share may be |
| 19 Medium (`18:1:sensible:1`) | won 50/50 | 426.5/800 | 19 | 478 | right: 441.5 in M6d. The base lost 10.8 on wave 12 and 373.5 on wave 50, where the Storm Matriarch died at the end of the road |
| 18 Medium (`17:1:sensible:1`) | won 40/40 | **173.6/800** | 11 | 362 | at the cliff: 800/800 in M6d. The gates took 5396, from the new stampede's wave on (33: 228, 34: 695, 35: 497, 36: 650, 39: 1486); the base lost 626 on wave 40. Not lost, so the fallback (12 Rollers) was not applied |

- The games are not like for like with M6d's: the harvest rule, the drone's own random stream, the rocks' closed
  cells and the called creatures all changed the seeded game since. Level 20 Medium's gates took 975 in M6d and 385
  now, with tougher waves; the first difference is on waves 3 to 9, which the lift hardly touches. The cause among
  those changes was not separated.
- What the bot can't show: a human layout at the Gravemaw (the bot's 57 guns kill it before gate 1), whether the lift
  is felt by a player who sweeps the level with 19 guns, and anything about feel.
- No exception and no `LogError` in the four clone logs.

### 6. The console error of M7b-1c's live income run (ruling 25)

- **Not reproduced.** Level 20 Medium, seeded, two harvest drones; then one drone and two drones in one editor session,
  as M7b-1c ran it: 0 console errors and 0 warnings every time (`report\harvest_repro*.out`). Its text is in no log: the
  stage's editor log was overwritten by the next start.
- **Why those runs "stopped at about 300 s" (measured):** the tool switches the waves off when wave 1's 13 creatures
  are already on the field. Without guns they bring the base down: outcome `Lost` at 292 s, the result screen stops
  the time scale and the tool's clock. So `rM7b1c_harvest.sh` can't measure a level's income as it is.
- **A tool that does write exactly one console error (measured):** `stage.sh compile` sends `unity command refresh`,
  which this CLI version doesn't have; the Pipeline logs "ExecuteCommandByName: No command named 'refresh' is
  available" as an error. M7b-1c's run (20:21 to 21:01 by the file times) overlapped its own code edit of 20:49, a
  regen at 20:52 and test batches. **Likely the cause, not proven.**
- Fallback of the ruling: the seeded two-drone games above, and the bot's full level 20 games with a harvest drone
  (Medium and Hard): clean.

### 7. Tests

EditMode, one class per call, on the final data and code. `classes.txt` (127 classes): **1248 passed, 0 failed, 53
known skips** (TowerParityTests 51, Round66Tests 1, CombatRulesTests 1): every class has the count of the M6d and M7a
baseline. `RoundM7aTests` 18 of 18 (19 in M7a: M7b-1 removed the test of `Displace`, flagged there), `RoundM7bTests`
31 of 31, `RoundM7cTests` 27 of 27, `RoundM7b2Tests` 5 of 5, and M7a's nine other classes 37 of 37. In all 1366
passed, 0 failed, 53 skipped. `PlanSearchTests` and PlayMode were not run (the four bot games are PlayMode runs).

- `calibration.txt` and `calibration_waves.txt` are byte-identical to before the run (`CalibrationFitTests` is not in
  the list and was not run). The tests rewrote these report files with the new data: `balance_ledger.txt`,
  `monoculture_ledger.txt`, `drone_lens.txt`, `finale_balance.txt`, `finale_boss_share.txt`.
- **FLAG, one existing test edited:** `WaveFormulaTests.EveryStoredWave_WalksInOnTheFormula` recomputes a stored wave
  from the formula; it now applies the same `WaveFormula.Lift` on a wave that is not a raid (one line). The prep's
  second edit (`Round88bWaveTests`) was not needed: the class is green without it and was left alone.
- New: `RoundM7b2Tests` (5): no lift at 45 waves or fewer, exactly 1; the lift by phase and the plan's numbers; a wave
  on the ceiling keeps the whole lift (a pure case, in place of the prep's count of capped waves); the solve lifts
  every ground wave of a long level, no raid and no shorter level; the lift is in the input hash (a real test, the
  prep's stub is gone).
- All earlier flags stand: `BurrowTargetTests` (M7b-1), `RoundM7aTests` (M7b-1), `RoundM7bTests`, `Round88tTests`,
  `DroneLensTests` (M7b-1c).

### 8. Open

- **For the curator, blocking:** the Medium bar. Keep 9956 (Remco beat it on the old landing; the bot's full game
  beats it; his own guns alone do not, by 65 hit points with everything at level 3) or take the tool's 7622 (both sets
  win in front of gate 1, LOW without room, about 30 s on the road clock). Either way Remco judges the finale.
- The short cut over gate 1 and the single showing of the signature (section 4).
- Level 18 Medium at the cliff for the bot with the second stampede.
- Level 20 Medium and Hard still easy for the bot after the lift.
- Deferred runs: Psycho; Hard on 18 and 19; Medium on 10, 13 and 17 (harvest); level 20 Medium at x1.15 and x1.3;
  seeds 2 and 3; a still of each stampede; fights on Easy, Hard and Psycho; the other five arena bosses and the
  hatchlings (M7b-1c); a still of the floating amount; the live income of levels 10 and 20 (the tool has to keep
  the base alive first).
- Only Remco can judge: whether level 20 Medium is now hard enough late, the finale, the stampedes' feel, the new
  harvest pace.
