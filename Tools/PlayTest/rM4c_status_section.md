<!-- Round S5 M4c: this text belongs at the end of Docs/STATUS.md (after the S5 M4b section). The agent may not write Docs/. -->

## Round S5 M4c: the boss ladder and Hard of levels 11-14; Ironback's rows still red (2026-11-28)

Not committed. **M4, M4b and M4c are in the stage and were NOT copied back**: two test methods are still red, both on
Ironback Pass's preview rows (section 2), the item the curator's ruling told this round to stop on. Everything else is
green and the stage is one `stage.sh back` from the project. Levels 1-10 are byte-identical (wave and level assets,
MD5, `Level_C1_08.asset` excepted as in M4) and the guard equals M4b run for run.

### 1. The curator's rulings

| Ruling | Outcome |
| --- | --- |
| 1. M4b's flagged test edits accepted | The five `FLAGGED, S5 M4b` comments read `Curator-approved 2026-11-28 (S5 M4b)`. |
| 2. Ironback: bind the plate to one road | Tried, does not hold; reverted. Numbers in section 2. **Still red, stopped.** |
| 3. Boss ladder and Hard together | Green. A new per-level lever, `WaveScriptSpec.LastBossShare` (section 3); Hard walker shares lowered (section 4). |
| 4. Re-stamp, every class one by one | Re-stamped (inputs d5241613, current). 108 classes: 106 green, 2 red (section 5). |
| 5. Copy back | **Not done**: the two red tests. |

### 2. Ironback Pass, the preview's heavy row (still red)

`Round88mTests.TheStoredWaves_NameTheirHeavyRoad_AndThePreviewReadsIt` (Medium wave 10: 220 against 264) and
`Round88nTests.ThePreviewsRows_CountTheFlyersOverTheirFront` (Medium raid of wave 24: 560 against 706).

A road field on `TroopSpec` was written (0 = dealt as before, so levels 1-10 stayed identical; a bound troop counted
in its road's share of a leaning wave) and every placement was read with a lab script over the 75 leaning waves of the
level, four difficulties, against the three rules the two test classes hold (the heavy front has more than half the
threat; its share within 0.08 on a wave of 20 bodies; its row at least 0.9 of the other):

| Placement | Leaning waves that break a rule |
| --- | --- |
| No troop bound (as built) | **3** (Medium 10, 21 and the raid of 24; all "row") |
| Bulwarks on the long road | 10 |
| Bulwarks and Cragbacks on the long road | 26 |
| Bulwarks on the track | 20 |
| Bulwarks and Cragbacks on the track | 38 |
| Cragbacks on the long road | 16 |
| The loose Skitters on the track | 8 |
| The loose Skitters on the track, Bulwarks on the long road | 16 |
| The Prowler packs on the track | 2 (Medium 10 "row", Medium 21 "share": 0.70 against 0.538) |

Why no placement can pass: the three waves have one plated body that is about half the wave's threat (wave 10: one
Cragback, 15.7 of 29.4; wave 21 and the raid of 24: one Bulwark, 48.6 of 93.6 and of 90.2) and lean on the track,
whose share on Medium is 53.8 %. The plate on the long road leaves the track under half the threat (45.0 of 93.6); the
plate on the track fills the track's share alone and the row it draws (a Bulwark 560, a Cragback 220) is shorter than
the Skitters' on the long road. A deal that passes exists (the plate on the track with four to seven Skitters more
than the track is owed: 56 % of the threat, inside the 0.08), but the dealer deals by threat only and no troop's
placement produces it. The lever and its binding were taken out of the stage again (the field would be dead code);
both and the lab script are kept in `TowerDefenseWorkers/rM4c/ironback_road_lever/` (`rM4c/ironback_lab1.out` has
every breaking wave with its groups).

Choices for the curator, none of them tried: (a) the dealer of a leaning wave tops up the heavy front with loose
bodies when its row would be the shorter one, within the share's slack (an engine rule; it should not fire on levels
1-10, whose rows hold); (b) a wave does not lean on a front whose own lean is under some share (Medium on the track is
3.8 points over even); (c) the bar in threat, or a wider slack, both ruled out for this round.

### 3. The boss ladder: `WaveScriptSpec.LastBossShare`

`EarlyBossShare` does not touch a level's last boss and the formula had no per-level share, so the ruling's "per-level
boss lever" is a new optional field: the share of its formula bar a level's last boss walks in with, per difficulty,
1 by default (levels 1-10 write none; `RoundM4cTests`, 2 tests). The floor is not moved. `WaveSolver` and
`WaveFormulaTests` (the expected formula bar) read it. Shares (`LevelSpecs.Crystal.11_14.cs`) and the last bosses:

| Level | Share E / M / H / P | Last boss E / M / H / P (was) |
| --- | --- | --- |
| 10 Thousand Steps | none | 2648 / 3987 / 4612 / 13873 |
| 11 Basalt Gate | 1 / 1 / 1 / 1.92 | 2822 / 4838 / 4916 / **13926** (9437) |
| 12 Ironback Pass | 1 / 1 / 1.03 / 1.8 | 2994 / 5337 / **5375** (5219) / **11784** (9292) |
| 13 Longshot Mesa | 1 / 1 / 1.45 / 1 | 4115 / 8040 / **8006** (6076) / 15684 |
| 14 Hollow Strata | 1.23 / 1.68 / 1.37 / 1.81 | **4109** (3340) / **8019** (4771) / **7978** (5822) / **13220** (7586) |

Two things the ruling did not name: Basalt Gate's Psycho raise put Ironback's Psycho under it (a split map's boss is
read over 0.85), so Ironback's Psycho share is 1.8 as well; and Longshot Mesa's Hard boss had to rise to its Medium
floor, which Hollow Strata's Hard then has to match. The raises on Hollow Strata are large (Medium +68 %) because
Longshot Mesa's floors are the outlier (its Medium walkers walk in at up to x4.9): its scalar would be the gentler
lever if the curator prefers smaller bosses on 14.

### 4. Balance: sensible bot, x1 (records in `TowerDefenseWorkers/rM4c/records/`, guard in `pressure_rM4c_guard_records.txt`)

Hard is a cliff on these levels: a run ends with the base untouched or lost in the middle, with almost nothing
between. The rungs of Hard's walker share (`WalkerShare`), seeds 1 / 2 / 3, base of 900:

| Level | Rungs | Final | Hard at the final value |
| --- | --- | --- | --- |
| 11 Basalt Gate | not touched (1) | 1 | won 900 / 900 / 900: a step easy |
| 12 Ironback Pass | 1 lost w16; 0.8 lost w17; 0.75 lost w18 / 900 / 863; 0.7 won | **0.7** | won 900 / 900 / 900: right, the cliff is at 0.75 |
| 13 Longshot Mesa | 1, 0.8, 0.7 lost on seed 1; 0.65 lost x3; 0.6 won / lost w19 / not run; 0.55 won / lost w19 / lost w18 | **0.45**, early boss 0.65 | won 900 / 900 / 900: right or a step easy |
| 14 Hollow Strata | 1 lost w19; 0.8 lost w20; 0.6 lost w21; 0.45 won; 0.52 won x3 (900) | **0.56** | won 829 / 900 / 900: right |

Longshot Mesa's losses on seeds 2 and 3 were the Core Wisp of wave 12, alive behind the crowd at the gates until wave
18 (Glass Meadows' pattern of round B); its bar sat on its floor, so the walkers had to come down with its share
(`MesaEarlyBoss`, Hard 0.65; the boss is 2166, was 4811). Ironback and Hollow Strata were lost on the early boss's wave
with Bulwarks at the base: the bot builds Pulse Rifles, Cannons and Rockets and no gun against plate.

Medium, seed 1, after the last lever that touches Medium (base of 800): 11 won 800, 12 won 800, 13 won 800, 14 won 800
(with the Hive Queen at 8019). Right, each perhaps a step easy, as in M4b.

Psycho, seed 1, base of 1000. **The skilled bot has no recorded plan for levels 11-14** (the plan search was not run,
as ordered), so these are the sensible bot's runs, the weaker player:

| Level | Psycho | Reading |
| --- | --- | --- |
| 11 Basalt Gate | won 1000 at walkers 1.4 and at 1.8; won 989 at **2.05** (final) | too easy; tuned (absurd: base never touched). 2.05 is the most the floor allows under the boss's bar; the level's scalar (1.2) is the real lever |
| 12 Ironback Pass | lost on wave 30 of 30, on the Crystal Warlord (11784) | right for this bot; watch the boss's share of 1.8 with a skilled plan |
| 13 Longshot Mesa | lost on wave 16 of 28 | hard, not absurd (past half); not tuned |
| 14 Hollow Strata | lost on wave 19 of 34 | hard, not absurd (past half); not tuned |

Guard (x1, seeds 1-3): Shard Ridge Medium 700 700 700, Hard lost / 668 / 668, Prism Causeway Medium 782 800 782,
Sparkfield Hard 900 900 900: M4b's run for run.

### 5. Tests

EditMode, 108 classes one by one (`TowerDefenseWorkers/rM4c/tests_all.out`): 106 green (`TowerParityTests` 51 known
skips, `Round66Tests` and `CombatRulesTests` 1 skip each), **2 red with one test each** (section 2). `WaveFormulaTests`
11 of 11. New: `RoundM4cTests` (2). The stage compiled with no error and no warning in the editor's log over the
round; the console held only the Pipeline's own "No command named 'refresh'". The PlayMode test assembly was not
recompiled, so its known CS0618 was not re-read. Calibration re-stamped after the last regenerate (inputs d5241613,
current); the assets of 11-14 are byte-identical before and after it. One comment in `LevelSpecs.Crystal.11_14.cs`
was edited after the last compile.

### 6. Not done

- Ironback's two rows (section 2), and therefore the copy back.
- The looks (M4b's ruling 5) and the causeway (ruling 6): not in this round's scope, see the handover.
- Psycho with a skilled plan on 11-14; Easy was not played.

Remco's save: MD5 79247f8af6604d72dbb86397d34306a4 at the start and at the end.
