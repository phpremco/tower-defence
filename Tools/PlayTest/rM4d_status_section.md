<!-- Round S5 M4d: this text belongs at the end of Docs/STATUS.md (after the S5 M4c section). The agent may not write Docs/. -->

## Round S5 M4d: Ironback's preview rows by data, Longshot Mesa's scalar and the boss ladder; M4 to M4d copied back (2026-11-28)

Not committed. Rounds M4, M4b, M4c and M4d were copied from the stage into the project at the end of this round (see
the handover for the moment and the check). Levels 1-10 are byte-identical (wave and level assets, MD5,
`Level_C1_08.asset` excepted as in M4) and the guard equals M4c run for run.

### 1. Ironback Pass, the preview's heavy row: green, by data

No existing spec field could do it: a front's share of the lean is the ratio of the grounds as built
(`FrontGround`, 26 against 69, held to the map by `Round88mTests` within 2 cells) times the shared `FrontLean`. The
fallback (a threshold under which a wave does not lean) was not usable either: Medium swarms on levels 1-10 lean
2.5 to 3.6 points over even, less than Ironback's 3.8, so any threshold that catches Ironback changes levels 1-10.

So one optional per-level field was added, 0 by default: `WaveScriptSpec.LeanGroundFloor` (per difficulty, the least
share of the difficulty's lean any front of the level takes; `WaveGrammar.LeanGround`). Ironback Pass writes
`{ 0, 1, 0, 0 }`: on Medium the track takes the whole lean, 60 % instead of 53.8 %. Hard (57.5 %) and Psycho (61.3 %)
held the rule and are as built. The lab (`Scripts/rM4d_ironback_lab.cs`, `TowerDefenseWorkers/rM4d/ironback_lab1.out`)
over the 75 leaning waves: as built 3 break, floor 0.6 one breaks (the raid of 24), floor 0.8 and 1 none.

Test edits that follow the field (no slack widened, the preview bar untouched): `Round88mTests` reads the expected
share as `max(ratio, the level's floor)`; `Round88nTests` reads `LeanGround` where it read `GroundShare`. New:
`RoundM4dTests` (2: the field's reading; levels 1-10 write none, Ironback's track leans in full on Medium only).
`Round88mTests` 7/7 and `Round88nTests` 9/9.

### 2. Scalars, shares and the boss ladder

`wave_tuning.txt`: C1_11 1.2 -> **1.3**, C1_13 1.7 -> **1.3** (1.45 was tried first: Hard at walkers 0.7 and early boss
0.9 won seed 1 and was lost on waves 19 and 18 on seeds 2 and 3; the Core Wisp's bar sits on its floor, so only the
scalar brings it down). C1_12 1.8 and C1_14 1.6 as they were.

| Lever (`LevelSpecs.Crystal.11_14.cs`) | Was | Now |
| --- | --- | --- |
| `MesaWalkers` Hard | 0.45 | 0.7 |
| `MesaEarlyBoss` Hard | 0.65 | 0.8 (the Core Wisp 2585; 0.9 was lost twice at scalar 1.45) |
| `BasaltLastBoss` E/M/H/P | 1 / 1 / 1 / 1.92 | 1 / 1 / **1.07** / 1.92 (Hard under its own Medium floor otherwise) |
| `IronbackLastBoss` | 1 / 1 / 1.03 / 1.8 | 1 / 1 / 1.03 / **1.94** (Basalt Gate's Psycho floor rose with its scalar) |
| `MesaLastBoss` | 1 / 1 / 1.45 / 1 | 1 / 1 / **1.12** / **1.83** (Psycho: its floor fell under Ironback's ladder bar) |
| `StrataLastBoss` | 1.23 / 1.68 / 1.37 / 1.81 | **1 / 1.29 / 1.07 / 1.74** |

Last bosses, E / M / H / P (M4c's in brackets where changed; `TowerDefenseWorkers/rM4d/ladder_c.out`):

| Level | Last boss |
| --- | --- |
| 10 Thousand Steps | 2648 / 3987 / 4612 / 13873 |
| 11 Basalt Gate | 2821 / 5241 (4838) / 5260 (4916) / 14977 (13926) |
| 12 Ironback Pass | 2994 / 5337 / 5375 / 12697 (11784) |
| 13 Longshot Mesa | 3167 (4115) / 6148 (8040) / 6185 (8006) / 14910 (15684) |
| 14 Hollow Strata | 3340 (4109) / 6155 (8019) / 6234 (7978) / 12711 (13220) |

Hollow Strata's Medium boss is 6155 where its formula gives 4774: what is left of the raise is Longshot Mesa's Medium
floor (6149, on the formula's 4526) and under it Ironback's (5336). `WaveFormulaTests` 11/11.

### 3. Balance: sensible bot, x1, final data (records in `TowerDefenseWorkers/rM4d/records/`)

| Level | Medium s1 / s2 / s3 (base 800) | Hard s1 / s2 / s3 (base 900) | Psycho s1 (base 1000) |
| --- | --- | --- | --- |
| 11 Basalt Gate (1.3) | 800 / 800 / 800: right, a step easy | 900 / 900 / 900: still a step easy | won 854 (was 989): right for this bot, not a clean sweep |
| 12 Ironback Pass | 800 / 735 / 800: right | 900 / 900 / 900: right (the cliff is at walkers 0.75) | lost on wave 30 of 30 (boss 12697): right |
| 13 Longshot Mesa (1.3) | 800 / 800 / 800: right, a step easy | 900 / 839 / 833: right | lost on wave 16 of 28: hard, past half |
| 14 Hollow Strata | 800 / 800 / 800: right, a step easy | 829 / 900 / 900: right | lost on wave 19 of 34: hard, past half |

Ironback's Medium was replayed with the full lean on the track (seeds 1-3 won) and its Hard seeds 1-3 (won; Hard's
waves are not touched by the floor). The skilled bot still has no plan for 11-14 (no plan search), so Psycho is the
sensible bot's reading. Easy was not played.

Guard (x1, seeds 1-3, `pressure_rM4d_final_records.txt`): Shard Ridge Medium 700 700 700, Hard lost / 668 / 668, Prism
Causeway Medium 782 800 782, Sparkfield Hard 900 900 900: M4c's run for run.

### 4. Tests

EditMode, 109 classes one by one (`TowerDefenseWorkers/rM4d/tests_all.out`): all green (`TowerParityTests` 51 known
skips, `Round66Tests` and `CombatRulesTests` 1 skip each), run after the re-stamp. Calibration re-stamped after the last
regenerate (inputs d5241613, current); the assets of 11-14 and of 1-10 are byte-identical before and after it. After the
test run only comments were edited (`LevelSpecs.Crystal.11_14.cs`, `WaveScript.cs`); the stage compiled again with no
error. The PlayMode test assembly was rebuilt in that compile with no error; the console held only the Pipeline's own
"No command named 'refresh'" (the known CS0618 of `BalanceProbeTests.cs` did not print: the compiler's output for that
assembly was taken from its cache).

### 5. Not done

- The looks (M4b's ruling 5) and the causeway (ruling 6): not in scope, see the handover.
- Basalt Gate's Hard is still won with the base untouched at scalar 1.3 (the ruling asked the scalar and Medium only).
- Psycho with a skilled plan on 11-14; Easy on 11-14; a finer Medium rung (Medium never loses base on 11, 13, 14).

Remco's save: MD5 79247f8af6604d72dbb86397d34306a4 at the start and at the end.
