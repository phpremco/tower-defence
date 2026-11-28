<!-- Round S5 C4: this text belongs at the end of Docs/STATUS.md (after the S5 C3 section). The agent may not write Docs/. -->

## Round S5 C4: Whistling Narrows (24 waves) and Prism Causeway (28) made long and balanced; Hard set on the sensible bot on levels 7-10 (2026-11-27)

Not committed. All work in the stage, copied back once at the end. Bot 5, x1, seeds 1-3, the sensible bot and every
searched plan of the final data (`pressure_rC4_final_records.txt`, assembled from the last step of each cell; the
ladder is `pressure_rC4_lad1_records.txt`).

### 0. After Remco's play (curator's rulings during the round)

- **Sparkfield Hard, "dies in wave 21 almost every time".** Wave 21 on Hard is a swarm: 86 Skitters and 36 Wisps in
  17 s, between a raid (19), a plain wave of 74 bodies (20) and the heavy wave of 22 (7 Cragbacks, 11 Prowlers, 41
  Skitters). It carries no boss: the HUD reads BOSS whenever a boss is alive (`LevelController`: `BossesAlive > 0`),
  so the **Core Wisp of wave 14 was still alive seven waves later** (it walked in on 1.12 of its bar) and everything
  from 15 on stacked behind it. Changed: Hard walkers 1.3 -> **1.0**, Core Wisp 1.12 -> **1.0**, waves 19-22 on Hard
  at **0.7 of their crowd** (new lever, below). Result: the sensible bot whole on every seed; two plans of four whole,
  two lose (waves 22-26). Verdict: right for the human's stand-in (easy for the bot).
- **Thousand Steps Hard** (same spirit): walkers 2.3 -> **1.5**, Roller King 2.0 -> **1.6**. Sensible 3/3 with 93, 98,
  90 % of the base; three plans of four whole. Verdict: right.
- **Thousand Steps Medium** ("pretty easy; a small fraction more"): Medium walkers 1.0 -> **1.08**
  (`StepsMediumNudge`). Sensible 3/3 with 95, 100, 96 % (was 99, 97, 97); three plans of five whole. Verdict: right.
- Psycho on both levels is untouched (C3's data: the best plan wins every seed) and was not replayed.
- **Rule from now on (curator): Hard is calibrated on the sensible bot (the human's stand-in), not on the best plan.**

### 1. The long levels 7 and 8

- **Whistling Narrows, 24 waves** (was 15): rhythm `RPPHRPPRPHRPPPPRHPRHRPHP` (build-up, a first peak at 10-11, plain
  waves 12-14, a late climb), the Pack Alpha at **12** (Hard, Psycho), **the rear rift's stampede at 15** (it opens the
  second half, after the rebuild), raids at 9 and 18 (22 from Medium, 6 from Hard, 14 on Psycho), the Roller King at 24.
- **Prism Causeway, 28 waves** (was 17): rhythm `PRPPHRPPPRHPPPPRPPHRPPHRPPHP`, the Roller King at **14** (Hard,
  Psycho), **the Tidebats' rise at 18** (the north-only wave), raids at 9 and 22 (26 from Medium, 6 from Hard, 20 on
  Psycho), the Pack Alpha at 28. Opening budget 12 -> 14 (a leaning wave of 14 Skitters could not be dealt unevenly);
  the heavy wave 11 carries no default rift group (it stood alone after 17 s of silence, which the grammar forbids).
- Two bosses at most on every difficulty; the default rift surprises are spread by the grammar's spacing; wave preview
  green; energy: every run ended with at most one drone of each kind.
- Constants in `LevelSpecs` (`NarrowsWaves`, `NarrowsEarlyBossWave`, `NarrowsStampedeWave`, `Causeway...`); RoundATests
  and RoundBTests read them.

### 2. Result per cell (sensible bot / best searched plan; base left in % per seed, or the wave of the loss)

| Cell | Whistling Narrows (24) | Verdict | Prism Causeway (28) | Verdict |
| --- | --- | --- | --- | --- |
| Easy | 100 100 100 / plans whole | right (comfortable) | 100 100 100 / plans whole | right (comfortable) |
| Medium | 100 100 100 / plans whole | right, easy side (cliff: a seed lost at scalar 1.5) | 98 100 98 / no plan wins (waves 8-9) | right |
| Hard | 98 96 98 / plans whole | right (set on the sensible bot; easy for a plan) | 97 94 100 / 100, w19, 100 | right |
| Psycho | w16 w16 w16 / one plan 3/3 whole, two 2/3 | right | 89 81 65 / 68 96 100, a second plan 29-86 | right (easy side for the plain bot) |

Order for the sensible bot (seeds won, then base): Narrows 3, 3, 3 (96-98 %), 0; Causeway 3, 3 (98-100), 3 (94-100),
3 (65-89). Psycho gun wear per skilled run: Narrows 1130-1510, Causeway 560-980 (under Shard Ridge's ~1640).

### 3. Levers (final)

| | Scalar | `WalkerShare` E/M/H/P | `EarlyBossShare` H/P | Other |
| --- | --- | --- | --- | --- |
| Whistling Narrows | 1.3 -> **1.47** | 1 / 1 / 1.33 / 1.38 | Pack Alpha (12) 0.8 / 1.25 | raids x1.5 on Medium and Hard (`AirRaidScale`) |
| Prism Causeway | 1.05 -> **1.85** | 1 / 1 / 0.85 / 1.25 | Roller King (14) 0.7 / 1 | Hard waves 13-18 at 0.6 of their crowd; first raid at 9 |
| Sparkfield | 1.5 | 1 / 1 / **1.0** / 1.6 | Core Wisp (14) **1.0** / 1.5 | Hard waves 19-22 at 0.7 of their crowd |
| Thousand Steps | 2.1 | 1 / **1.08** / **1.5** / 2.6 | Roller King (18) **1.6** / 1.85 | |

Start money unchanged everywhere (no re-stamp needed); `DifficultyScale` untouched; levels 1-6 untouched (assets by MD5).

**New lever: `WaveScriptSpec.Crowd`** (`CrowdSpec`, `WaveScripts.Crowd(from, to, minDifficulty, maxDifficulty, share)`):
a stretch of waves spends a share of its budget on some difficulties. Fewer heads (and their kill money), the same
health per creature; bosses are not bought from the budget. General (any level), written in the spec, `RoundC4Tests`.

### 4. The steps

- **Ladder** (sensible, scalars 1.3 / 1.05): Narrows Medium whole at x1, lost at x1.25 (waves 16-20); Hard held x1.5,
  lost x1.75 at wave 15; Psycho whole x1, 1/3 at x1.25; Easy to x2. Causeway Medium whole to x1.5, 98-100 % at x1.75,
  lost x2; Hard 1-2 seeds lost at wave 18 at every multiple (the Roller King); Psycho held x1.5.
- **s1** 1.45 / 1.85: Narrows whole everywhere; Causeway Medium 100, 99, 99; Hard sensible 1/3 (King), plans whole.
- **s2** Narrows 1.55, Hard 1.4 with the Pack Alpha on 1.0, Psycho 1.3 / 1.25: Medium 98, w19, 100 and every plan lost
  in wave 24; Hard nothing wins (wave 15); Psycho sensible 0/3, plans whole.
- **s3** Narrows 1.5, Hard 1.25 / 0.8: Medium 99, w19, 100; Hard all whole. Causeway Hard 0.85 with 15-18 at 0.7:
  sensible 100, w19, 100. Sparkfield and Thousand Steps Hard as shipped.
- **s4** Narrows 1.47, Hard 1.33: all whole. Causeway with the first raid at 9 (was 12): Hard w18, 98, 100; Psycho
  1.1: sensible 76-86 %. Thousand Steps Medium 1.08.
- **s5** Narrows raids x1.5: Hard 98, 96, 98. Causeway Hard 13-18 at 0.6: 97, 94, 100; Psycho 1.25.

Findings:
- **Whistling Narrows is a cliff on walkers** (Medium: whole at 1.47, a seed and every plan lost at 1.5; Hard the same
  between 1.33 and 1.4 of walkers): the raids are what takes base without ending a run there.
- **Prism Causeway Hard was all or nothing on the Roller King**: a run in which the King passed the north bridgeheads
  (reach 0.92 in wave 14) lost the base in wave 18, every other run kept it whole. Its bar is at its floor; thinning
  its own wave and the four behind it is what moved the cell. With the raid at 12 the bot sold a ground gun in wave 13
  to pay for the base's sky gun, one wave before the King.
- **The searched plans of Prism Causeway Medium all fall in waves 8-9**; the search is weak on the island map.
- **Tesla on levels 7 and 8**: `_availableTowers` of both levels holds the Tesla (the reward of level 8), and the bots
  build it there (since round B). A first-time player does not own it on 7 or 8. Not changed; a decision for the curator.

### 5. Length rule (proposal only, nothing applied)

| Level | Waves | x | Scalar | x | Scalar x / waves x |
| --- | --- | --- | --- | --- | --- |
| Whistling Narrows | 15 -> 24 | 1.60 | 1.3 -> 1.47 | 1.13 | 0.71 |
| Prism Causeway | 17 -> 28 | 1.65 | 1.05 -> 1.85 | 1.76 | 1.07 |
| Sparkfield | 16 -> 26 | 1.63 | 0.8 -> 1.5 | 1.88 | 1.15 |
| Thousand Steps | 20 -> 36 | 1.80 | 1.25 -> 2.1 | 1.68 | 0.93 |

Three of four lie within 15 % of "the scalar grows with the wave count" (mean 1.05); Whistling Narrows does not (0.71:
its short level already kept the base whole for the plain player at every scalar tried in round B, so 1.3 was not a
measured Medium point, and the map is a cliff). **Proposal: first guess for a lengthened level = old scalar x (new
waves / old waves), then the ladder**; not a factor to ship unmeasured (spread 0.71-1.15).

### 6. Run length (x1, sensible bot, Medium, game time, no early calls)

Whistling Narrows **12.4 minutes** (24 waves, 31 s a wave), Prism Causeway **12.3 minutes** (28 waves, 26 s a wave).
For reference at this data: Sparkfield Hard 9.0, Thousand Steps Medium 18.7, Hard 19.8.

### Checks

- Stage compiled clean (the known CS0618 only). EditMode on the stage: RoundC4Tests 3/3 (new), RoundC2Tests 5/5,
  RoundCTests 12/12, RoundBTests 14/14, RoundATests 11/11, WaveGrammarTests 34/34, WaveFormulaTests 11/11,
  Round88bWaveTests 4/4, Round88hTests 8/8, Round88mTests 7/7, Round88nTests 9/9, Round88dTests 6/6, WavePreviewTests
  14/14, Continent1ContentTests 11/11, Round88bThreatTests 16/16, ContinentEconomyTests 6/6.
- Tests changed with a dated, flagged line: `RoundC2Tests` (levels 7-10 write a walker share; Thousand Steps Medium
  1.08; Sparkfield Hard's mean health may be 0.9 of Medium's).
- Bot runs: 144 (ladder) + 96 + 42 + 36 + 39 + 39 + 57 + 18 + 27 + 30 + 12. Remco's save read 7f803531... until he
  played during the round (the curator's developer switch); it changed while the open editor was in Play Mode and
  reads 79247f8af6604d72dbb86397d34306a4 since 22:08, the same after every later batch. No tool of this round writes
  there (the stage and the clones have product names of their own).
- `skilled_picks.txt`: levels 7 and 8 (eight lines), Sparkfield Hard, Thousand Steps Medium and Hard replaced.
  `start_money_pins.txt`: six dated lines re-describe the unchanged sums of 7, 8 (Hard, Psycho), 9 and 10 (Hard).

### Open

1. Tesla offered on levels 7 and 8 (above).
2. Whistling Narrows Medium keeps the base whole for the plain bot (cliff); Hard there is easy for a searched plan.
3. Prism Causeway Medium has no winning searched plan; Hard has one plan only.
4. Sparkfield Hard is whole for the sensible bot (the curator asked 3/3 with some loss): the next step up would be the
   crowd share 0.7 -> 0.85, not health. Sparkfield and Thousand Steps Psycho were not replayed (their data is unchanged).
5. Row D.
