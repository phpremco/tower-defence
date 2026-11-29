<!-- Round S5 M6c: belongs at the end of Docs/STATUS.md, after round M6b. The agent may not write Docs/. -->

## Round S5 M6c: the Gravemaw's finale is a fight, levels 18-20 balanced (2026-11-29)

Not committed and **not copied back**: one test is still red (section 4, `Round83Tests`, the ledger's reading of
waves that hold a Lichenhide and a Bulwark). Changed data against the start of the round: `Level_C1_18`,
`Level_C1_20`, `Waves_C1_18`, `Waves_C1_19`, `Waves_C1_20` only (levels 1-17 byte-identical, `md5_before.txt`).
The curator's rulings on M6b's three test edits (accepted) stand as they were.

### 1. The Gravemaw at Drillhead Prime

M6 read "the bar is 122k and cannot be beaten". The traces say something else: the boss never reached the road's
start. Three faults, found in this order.

1. **The dive from the rig to the road's start failed on this map** (`BurrowSignature`). The return point
   (`ReturnToRoadShare` 0.08 of the road's waypoints) is the first corner, (6,8); a road cell on a turn carries the
   direction of the leg into it, so every cell searched "ahead" lay off the road, the dive was not planned, and the
   boss roared and **walked from the rig to the nearest road, which is the road's end by the base**, with all its
   health (M6: "still standing at 0.97 of the road", no gun ever fired at it). Fix: when the search ahead fails, the
   leg that leaves the turn is searched (`RoadLeg.LeavingNearest`), and when no line clear of the guns is found at
   all (Psycho, 106 guns) it goes straight under them (`PlanStraightReturn`): the dive from the rig never falls back
   on walking. Watched in the stage with 0, 44 and 422 guns built (`rM6c_boss.sh`, `rM6c_wall.cs`): it comes up on
   the first leg and walks the road. The old search is tried first, so a map on which it worked plays as before.
2. **Its bar was wave 60's.** A continent boss took its wave's health multiplier, which is the walkers' (1.23 / 1.63 /
   1.11 / 1.72 on wave 60 at scalar 1.8): 65k on Medium, 63k on Hard, 141k on Psycho (not 122k), and it moved every
   time the walkers were tuned. Now a level writes the boss its own multiplier per difficulty
   (`WaveScriptSpec.FinaleBossHealth` -> `WaveDefinition.ContinentBossHealth`, read by `EnemySpawner`, the ledger's
   `WaveLoad` and `FinaleModel`). None written (0) leaves the boss on its wave's multiplier.
3. **The last burrow passed the gates although no window had ever opened.** The guns begin to bite when the boss has
   passed the last rock in front of the first gate, so its burrows at 75 % and 50 % found no spot ahead and were
   cancelled; no weak-point window opened; at 25 % it went under every gate to the rock by the base, where the bot
   has nothing (Medium at 15930: 3900 left, base lost). That is the scripted breach D6 rules out. Now the last
   burrow passes the gates only when a window was offered and left alone (`BurrowTarget.Plan(..., windowOffered)`).

Also: **the throw on a known spot** (S5 decisions, 2026-11-28: "keeps its tower throw when surfacing at a known
spot") was not built: on a level with spots the burrow had no target. It now throws the gun nearest the rock within
`BurrowPower.SpotThrowReach` (4 cells, the combat rules' boss reach; never a gate or a base turret). That is the
Gravemaw's threat to the guns as a level boss (`Round88bThreatTests`, section 5).

**The numbers** (`DrillFinaleBoss`, sensible bot, seed 1). Bar = (26550 + 13275) x difficulty health x own
multiplier x boss share:

| | Easy | Medium | Hard | Psycho |
| --- | --- | --- | --- | --- |
| before (wave 60's multiplier) | 26.6k | 65.0k | 63.4k | 141.4k |
| own multiplier | 0.3 | 0.25 | 0.4 | 0.6 |
| bar now | 6.5k | 9956 | 22899 | 49.3k |
| as played | not played | fell at 0.32 of the road, 44 s, base whole | fell at 0.32, 46-49 s, base whole | the bot loses to the walkers before wave 60 |

How they were found: at 15.9k / 31.5k (0.4 / 0.55, with the gate-passing burrow) and at 17.9k / 37.2k (0.45 / 0.65,
without it) both difficulties lost: the bot took 9k-12k off the bar on Medium and about 25k on Hard while the boss
walked the first gate's kill zone (0.16 to 0.5 of the north road), and nothing of the bot's stands beyond it. At
9956 / 22899 the first burrow comes in time to carry it to the rock in front of the first gate, where it stands
exposed in the middle of the guns and falls. So the fight is **near the bot's limit although it reads as a clean
kill**: about 10 % under what the kill zone can deal. The outcome is all or nothing (the boss dies or takes the base).
The bars rest on the sensible bot, which builds rifles and guards only the first half of the north road; a human
who builds for the boss has room. Easy and Psycho are set by proportion, not measured.

**Level 6 / the boss arena is unchanged.** The Gravemaw is in no wave of levels 1-19 (only `Waves_C1_20` and
`BossArena.asset` name it); the arena builds its waves in code (`BossArenaDefinition.WavesFor`), which writes no own
multiplier, so the boss takes the arena's 2.5 as before (`RoundM6cTests.AContinentBoss_TakesItsOwnMultiplier_...`
holds that for every arena boss). The arena field has no burrow spots, so neither the throw on a spot nor the
window rule runs there, and the return dive tries the old search first. Before and after: 26550 + 13275 at x2.5 on
Medium = 99563, the same code path; `finale_probe.txt` (Gravemaw holds x1.52 on Medium) is untouched.

**The finale model and report.** The stand-in field of `ContinentFinaleTests` is the last real level, which is now
Drillhead Prime itself: for the Gravemaw the table is the real finale. `FinaleModel.Judge` reads the boss alone at
the wave's own multiplier where the level writes one (it was the arena's 1). A boss of another continent borrowed
onto that wave is still judged at its arena's. New test `TheGravemaw_IsJudgedOnDrillheadPrime_AtItsOwnMultiplierPer
Difficulty`. `finale_balance.txt` after the run: Gravemaw boss alone 0.19 / 0.24 / 0.38 / 0.61 against caps 1.00 / 1.15 / 1.25 /
1.35 ("boss alone under a plain wave": the ledger counts every gun on the field, the bot's guns stand on two roads).
The solver still sizes wave 60's escorts against the boss at the wave's multiplier (not changed: it only thins the
escorts more than needed).

### 2. Balance (sensible bot, seed 1, x1; `pressure_rM6c_f1_records.txt`, traces in `TowerDefenseWorkers/rM6c/traces/`)

| Level | Medium s1 | Hard s1 | Psycho s1 |
| --- | --- | --- | --- |
| 18 Molten Stair | **a step easy**: won, 800 of 800 (a cliff: lost on wave 40 at walker share 1) | **a step easy**: won, 900 of 900 (a cliff: lost on wave 36 at 1.6) | - |
| 19 Kestrel Drop | **right**: won, 441 of 800 | **right**: won, 820 of 900 | - |
| 20 Drillhead Prime | **right at the boss, a step easy before it**: won, 800 of 800 (760 before the boss); the Gravemaw (9956) fell at 0.32 of the road after 44 s | **a step easy**: won, 900 of 900; the Gravemaw (22899) fell at 0.32 after 46 s | **right for the bar**: lost on wave 53 of 60 (base 1000 of 1000 until wave 50, 412 after 53); it never meets the boss |

Bosses of the final run: Roller King 7756 (Medium) died at 0.39 of the road after 45 s, 8982 (Hard) at 0.38 after
40 s; Storm Matriarch 4692 (Medium) after 132 s, 5371 (Hard) after 102 s, both at the base.

What moved:

- **18 Molten Stair.** M6's "Medium lost only to the Roller King" was wrong: on wave 40 every gate was down and
  the base at 147 of 800 before the King reached the first gate (198 Fire Larvae and 18 Bulwarks at the base). It
  is a walker cliff: `StairWalkers` Medium 1 -> **0.95** (base whole at 0.95 and 0.9, lost on wave 40 at 1). The
  King stays at 7756 (ladder) and dies at 0.39 of the road. Hard 1.35 -> **1.55**: base whole at 1.35 and 1.55,
  lost on wave 36 at 1.6, 33 at 1.65, 31 at 1.75, 30 at 2. Hard's walkers are 24 % lighter than Medium's at share 1
  (difficulty scale 1.074 against 1.634) with 1.3 times the heads and 1.5 times the money; share 1.55 gives Hard
  Medium's threat per coin. The scalar stays 1.65.
- **19 Kestrel Drop.** Medium unchanged and right. Hard's last boss follows the ladder behind Molten Stair's Hard
  King (8982 on its floor): `KestrelLastBoss` Hard 1.07 -> **1.22** (5371; read as 8952).
- **20 Drillhead Prime.** The boss (section 1). `DrillWalkers` Hard 0.85 -> **0.97** (base whole at 0.85, 0.92 and
  0.97). Wave composition (section 3).

Earlier rungs: `pressure_rM6c_d1` (the entrance fix alone), `_p1` to `_p5`.

### 3. Drillhead Prime's leaning waves (`Round88mTests`)

The two reds M6b unmasked were the first of more: the tests stop at their first failure. Scanned over every leaning
wave of the level with `Tools/PlayTest/Scripts/rM6c_packs.cs` (it reads both of the tests' rules on the composed
waves; 0 failures on levels 3, 12 and 19): ten waves failed at Skitter packs of six, nine at eight. One Bulwark is a
third to a half of a wave at the composer's multiplier of one, so a wave could only be dealt one Bulwark too many or
too few. In data, level 20 only: Skitter packs 8 -> **5**, Lichenhide in packs of **2** (waves 31-40), the third
climb's Bulwarks weight 1.3 -> **1.5**, the fifth climb's Bulwarks 1.3 -> **1.0** and Fire Larvae 2 -> **2.2**.
0 failures.

### 4. The scalar-per-length rule (`Round83Tests`, FLAGGED)

Not only Molten Stair was under the floor: Kestrel Drop (2.0 over 50 waves = 0.64) and Drillhead Prime (1.8 over 60
= 0.48) were too, hidden behind the first failure. The rule (scalar x 16 / waves) overshoots on long levels, as the
playbook says. `BalanceRules.LevelScalarWavesMost` = **36**: a longer level is credited as 36 waves (the longest the
rule was accepted on, Thousand Steps). The three read 0.73 / 0.89 / 0.8; levels 1-17 read as before.

**`AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher` is still red, and wider than reported.** The test stops at
its first failure (C1_18 Hard wave 31, since M6). Listed in full with `Tools/PlayTest/Scripts/rM6c_falls.cs`, at
the stored multiplier, both lenses: **18** Hard wave 31, Psycho waves 38 and 39; **19** Psycho waves 44, 48 and 49;
**20** Psycho waves 52, 54, 56, 58 and 59. Levels 15 and 17 have none. On these waves the ground pressure falls
over the whole range of the multiplier (18 Psycho wave 38: 1.02 at x0.1 down to 0.27 at x2.7), so it is the ledger,
not a hair of the purse. Molten Stair's four hold a Lichenhide and a Bulwark (dumped), and those of 19 and 20 lie
in the acts whose roster holds both (43-50 and 51-60; not dumped per wave): with either kind left out of Molten
Stair's waves (in memory, `rM6c_falls_arg.txt` "C1_18 Lichenhide" or "C1_18 Bulwark") no wave falls. This is the
playbook's "the ledger misprices packs that regrow", now with its trigger: **a regrower and plate in one wave**. Not
fixed: it needs the ledger (`WaveLoad` / `Ledger.Evaluate`, how the regrown body and the plate share the kill
time), not level data, and three levels' rosters rest on the two kinds together. Until then these waves' solved
multipliers are suspect too (the solver reads the same pressure).

### 5. FLAGGED for the curator

1. **`Round88bThreatTests.EveryLevelBoss_HurtsATowerAtTheBossReach_AndItsDataSaysSo`** (test edit, dated comment):
   a continent boss in a campaign level is held to the boss reach by its mechanic's data (the burrower: its throw
   costs health, reaches a gun `BossReach` cells from a known spot, and `BurrowTarget.NearestWithin` picks that gun);
   another signature in a campaign level fails until its rule is written there.
2. **`BalanceRules.LevelScalarWavesMost` = 36** (rule change, section 4).
3. **The throw on a known spot and the window rule for the last burrow** are behaviour of the level-20 fight that
   was specified (decisions of 2026-11-28, D6) but not built or not reachable; built here because the finale could
   not be balanced without them. `Dlg`/Codex texts were not touched.
4. **The Gravemaw's bars are small** next to its arena health (9956 on Medium against 99.6k in the arena) because
   they are measured on the sensible bot on the real level. If Remco finds the finale short, raise
   `DrillFinaleBoss` (one number per difficulty; nothing else moves with it).
5. Medium on 18 and Hard on 18 and 20 keep their base whole ("a step easy"): both are cliffs within 3-5 % of the walker share.
6. Calibration: stale (new waves on 18-20), not re-stamped: the round's tools hold no re-stamp, and re-stamping would
   not make it true.

### 6. Small view check

`RouteCrustView` (Ember Shelf) does not have `RouteSpanView`'s wave-0 fault. That fault needs a road that is open
from wave 1 (at wave 0 it reads as one wave from "opening"); the crust's road opens on wave 17, so at wave 0 the
next change is 17 waves off and `Nearness` is 0. Nothing changed.

### 7. Tests

`TowerDefenseWorkers/rM6c/tests.sh @classes.txt`, 126 classes one by one on the stage (the 125 of M6 and
`RoundM6cTests`; `tests_final.out`, 2026-11-29): **1243 passed, 1 failed, 53 skipped** of 1297 (the known skips:
TowerParityTests 51, Round66Tests 1, CombatRulesTests 1). The one red is
`Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher` (section 4): **not copied back** because of it.
Green again after being red in M6b: `Round83Tests.ALevelsScalar_LiesNearOne`, `Round88bThreatTests`,
`Round88mTests` (7 of 7). New: `RoundM6cTests` (7 tests), `ContinentFinaleTests.TheGravemaw_IsJudgedOnDrillheadPrime_
AtItsOwnMultiplierPerDifficulty`. Batches before it: `tests_b2.out`, `tests_b3.out`.

Compile clean (no CS warning or error in the stage's log). Stage console after the run: 0 errors; the warnings are
`OnValidate` messages of assets the tests build in memory. During the Play Mode sessions of `rM6c_boss.sh` the
headless stage (no graphics device) logs render-texture errors; they are the stage's, not the game's.

Test edits this round: `Round88bThreatTests` (FLAGGED, section 5), `ContinentFinaleTests` and `FinaleProbeTests`
(`SpecsWithBoss`: a boss of another continent borrowed onto Drillhead Prime's last wave is judged at its arena's
multiplier), `classes.txt` (+ `RoundM6cTests`). No pin was loosened; a lever added for Molten Stair's boss
(`LastBossFieldShare`, with its edits to `WaveFormulaTests`) was taken out again when the trace showed the boss was
not the cause.
