<!-- Round S5 M6d: belongs at the end of Docs/STATUS.md, after round M6c. The agent may not write Docs/. -->

## Round S5 M6d: the ledger's film no longer outgrows the stream (2026-11-29)

Not committed. **Copied back** to the project on 2026-11-29 at 04:05 (`stage.sh back`, the main editor stopped): the full
list is green. The main editor recompiled clean: console 0 errors, 0 warnings.

One fault in the ledger, one fix, no data moved: every `Data` asset is byte-identical after the regen
(`TowerDefenseWorkers/rM6d/md5_before.txt`, 694 files), and the seven games of M6c replay to the same numbers.

### 1. The fault

`Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher` fell on eleven waves of levels 18 to 20. Taken
apart with `Tools/PlayTest/Scripts/rM6d_lab.cs` (Molten Stair Psycho wave 38: the load and every bought gun over
the multiplier):

| multiplier | stream | of which carried | 14 sprayers, each | ground pressure |
| --- | --- | --- | --- | --- |
| x0.1 | 23901 | 19995 | 1321 | 1.02 |
| x0.3 | 31713 | 19995 | 3723 | 0.55 |
| x1 | 59054 | 19995 | 12131 | 0.34 |
| x3 | 137172 | 19995 | 32260 | 0.30 |

It is not the regrown body (`RegrowFactor`) and not the plate's share of the kill time: both scale with the wave.
It is **the Acid Sprayer's film on a stream that carries creatures of earlier waves**. A film eats a share of a
body a second, so `Ledger.Capacity` priced it on the wave's own mean body, which grows with the wave's health
multiplier; the capacity was then credited against the whole stream, of which the carried part
(`KillPurse.Carried`, a third to four fifths of the stream here) does not grow. The film outgrew what it was
credited against, and the pressure fell as the health rose. Why "a regrower and plate in one wave": the Lichenhide
(a big soft body, bigger still with its regrowth) is what makes the ledger's purse buy sprayers instead of cannons
(14 of 16 guns on that wave), and the slow plated Bulwarks of the waves before are the carried health (checked on
this wave: carried 19995; M6c's finding that leaving either kind out removes every fall fits both halves, the
second half was not dumped per creature).

### 2. The fix

`WaveLoad.FilmBody` (new) is the body `Ledger.Capacity` reads for the film: the wave's own mean body, and with
carried creatures on the road the planned mean body grown by as much as the stream as a whole has grown over its
plan (`WaveLoad.OverPlan`, the wave's multiplier; one on the book load of round 83). The film's share of the stream
is therefore the planned wave's, whatever the multiplier, as the purchase already is: its work grows in step with
the health it is credited against and no faster, so the pressure cannot fall (film work over stream health is
constant, every other gun's falls or stays). Without carried creatures, and on the planned wave itself, the reading
is the old one to the bit; the purchase (decided on the plan) does not move on any wave of the campaign.

Files: `Scripts/Balance/WaveLoad.cs` (`OverPlan`, `FilmBody`), `Scripts/Balance/Ledger.cs` (one line in `Capacity`).

A second reading was built first and rejected: the film on the whole stream with the carried creatures at their
own size (the mean over own and carried heads, `KillPurse` counting the heads). It is monotone too, but it credits
the film a soft body on carried creatures that are mostly plate if they are the Bulwarks (28 % body), and the plan then buys 20 to 29
sprayers wherever heavy creatures are carried: 7 waves of level 16, 21 of level 17, 53 / 37 / 25 of levels 18 to
20 read differently, by -66 % to +47 %, with another purchase on every one (`rM6d/dump_wholestream.txt`).

### 3. What the fix moves

`Tools/PlayTest/Scripts/rM6d_dump.cs` writes the ledger's reading of every stored wave (20 levels, 4 difficulties,
both human lenses: 4600 lines with ground and air pressure and the purchase), taken before and after
(`rM6d/dump_before.txt`, `dump_after.txt`):

- **Levels 1 to 16: identical**, every line.
- **Level 17: two waves read differently**, same purchase: Hard wave 20 0.7192 -> 0.7190, Psycho wave 34 0.518 ->
  0.551 (+6 %). Both are waves the purse answered with sprayers while creatures were carried.
- **Levels 18 to 20: 19 waves**, same purchase, none lighter (the film was over-credited above the plan):
  18 Medium w26 +20 %, Hard w31 +49 %, Psycho w31 +33 %, w38 +125 % (0.34 -> 0.76), w39 +32 %; 19 Psycho w41 +0.4 %,
  w44 +107 %, w48 +48 %, w49 +67 %; 20 wave 60 on Easy / Medium / Hard +0.5 % / +3 % / 0 %, Psycho w52 +37 %, w53
  +19 %, w54 +35 %, w55 +9 %, w56 +23 %, w58 +10 %, w59 +16 %. No air pressure moved.

**The stored waves do not move at all.** The regen of 18-20 (`rM6d/regen.sh`, which solves the whole campaign)
left all 694 `Data` assets byte-identical, levels 18 to 20 included. The wave solve does not read the ledger's
pressure: the multipliers come from the formula, the scalars and the shares, and the only ledger read in the solve
is the Easy raid floor's kill money (`CampaignModel.EasyRaidFloor`), which did not move. So M6c's "these waves'
solved multipliers are suspect too" does not hold, nothing was re-solved in fact, and levels 1-17 were never at
risk. What the 21 readings do move is the ledger's own reports and the probe bot's view of the wave ahead
(`Ledger.PressureOf` on the same loads).

### 4. The seven games (sensible bot, seed 1, x1; `pressure_rM6d_g1_records.txt`, traces in `rM6d/traces/`)

| Level | Medium s1 | Hard s1 | Psycho s1 |
| --- | --- | --- | --- |
| 18 Molten Stair | won, 800 of 800 (M6c: 800) | won, 900 of 900 (900) | - |
| 19 Kestrel Drop | won, 441 of 800 (441) | won, 820 of 900 (820) | - |
| 20 Drillhead Prime | won, 800 of 800 (800) | won, 900 of 900 (900) | lost on wave 53 of 60 (wave 53) |

Every record equals M6c's field for field (waves, base, stars, play seconds, guns, money): the bot plays the same
game, so M6c's verdicts and its reading of the bosses stand as they are (the Gravemaw's fall at 0.32 of the road
was not read again from the traces). No lever was touched.

### 5. FLAGGED for the curator

1. **`Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher` carries `[Timeout(1800000)]`** (test edit,
   dated comment; no assertion touched). Since M6 the walk stopped at Molten Stair's first falling wave; whole
   again, with the 150 waves of levels 18-20, it runs a little over three minutes (the class takes 253 to 271 s) on the stage against NUnit's default of 180 s.
2. **The rule is a convention, and conservative above the plan.** The true film (own bodies at the wave's health,
   carried bodies at theirs) is not monotone in a single ratio of health over capacity. The fix under-credits a
   sprayer on a wave far above its plan with much carried health (Molten Stair Psycho w38 reads 0.76 where it read
   0.34); a wave without carried creatures is untouched. Nothing in the solve reads it.
3. **`Leak.AddTower` prices the film on the wave's own mean body too** (the plan model and the calibration fit).
   Left as it was: it never walks a multiplier, and changing it moves every evaluated plan with a sprayer.
4. **The ledger does not cap the bodies a stack of sprayers keeps under film** (each of 14 sprayers is credited the
   bodies it can mark by itself, on a wave of 60). That is why the purse buys only sprayers on these waves. Not touched.
5. **The seven games ran on five clones**, not three: `pressure.sh` takes `workers.sh count` unless `PR_WORKERS`
   is set, and M6c's `play.sh` (copied) does not set it. The main editor was stopped at the time. `rM6d/play.sh`
   now passes `PR_WORKERS=3`.
6. Calibration: stale as before (not re-stamped). Everything M6c flagged stands.

### 6. Tests

`TowerDefenseWorkers/rM6d/tests.sh @classes.txt`, 127 classes one by one on the stage (the 126 of M6c and
`RoundM6dTests`; `tests_final.out`, 2026-11-29): **1248 passed, 0 failed, 53 skipped** of 1301 (the known skips:
TowerParityTests 51, Round66Tests 1, CombatRulesTests 1). Green again: `Round83Tests` 6 of 6 (253 s for the class).
New: `RoundM6dTests` (4 tests: the film's body with and without carried creatures, its share of the stream over the
multiplier, a hand-made wave of a regrower and plate answered with sprayers behind slow tanks, and the eleven waves
that fell; the last two fail with the fix taken out of `Ledger.Capacity`). Batch before it: `tests_b1.out`
(RoundM6d, Round83, BalanceModel, WaveFormula, WaveGrammar, Round88m, ContinentFinale, RoundM6, RoundM6c,
ConditionRule, Round88bThreat), then `tests_r83.out`.

Compile clean (no CS warning or error in the stage's log). Stage console after the run: 0 errors, 6 warnings
(`OnValidate` messages of assets the tests build in memory).

Test edits this round: the `[Timeout]` on Round83's walk (FLAGGED, section 5), `classes.txt` (+ `RoundM6dTests`).
No pin was loosened.

Reports the tests rewrote (they read the ledger): `balance_ledger.txt`, `monoculture_ledger.txt` (the sprayer-only
rows of levels 17-20), `finale_balance.txt` and `finale_boss_share.txt` (the wave readings on Drillhead Prime, the
finale's field: Gravemaw Easy wave 0.38 -> 0.42; scales, boss-alone figures and verdicts as they were).
