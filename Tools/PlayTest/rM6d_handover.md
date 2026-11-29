# Round S5 M6d handover (2026-11-29)

Read `rM6d_status_section.md` first, then `rM6c_handover.md` for the round it follows.

- **State.** Nothing committed. **Copied back** on 2026-11-29 at 04:05; the main editor recompiled clean (0 errors, 0
  warnings). Remco's saves untouched. The stage editor and every worker clone are
  stopped at the end of the round.
- **This round**: the one red test of M6c, `Round83Tests.AWavesPressure_NeverFalls_AsItsCreaturesGrowTougher`, is
  green. The fault was the ledger's price of the Acid Sprayer's film on a stream that carries creatures of earlier
  waves (status section 1); the fix is `WaveLoad.FilmBody` (section 2). No data moved: all 694 `Data` assets are
  byte-identical after the regen, the seven games of M6c replay field for field, M6c's verdicts stand.
- **Changed files**: `Assets/_Project/Scripts/Balance/WaveLoad.cs`, `Assets/_Project/Scripts/Balance/Ledger.cs`,
  `Assets/Tests/EditMode/Round83Tests.cs` (a `[Timeout]`, FLAGGED), new `Assets/Tests/EditMode/RoundM6dTests.cs`
  (4 tests; two of them fail without the fix), the round's tools under `Tools/PlayTest/` (`rM6d_*`,
  `Scripts/rM6d_lab.cs`, `Scripts/rM6d_dump.cs`, `pressure_rM6d_g1*`). The regen re-saved 72 more files with the
  same bytes (terrain textures, dialogues, the three level assets): `stage.sh diff` lists them by date, their
  content equals the project's (`rM6d/cmp.py`).
- **FLAGGED** (status section 5): the `[Timeout]` on the Round83 walk; the rule is a convention that under-credits
  a sprayer far above the plan; `Leak.AddTower` still reads the film on the wave's own body; the ledger does not cap
  the bodies a stack of sprayers films; the seven games ran on five clones.
- **Not done**: everything M6c left (Easy and Psycho of the finale, a skilled plan for 18-20, seeds 2 and 3, the
  boss barks and texts); the playbook's two lines on regrowers and plate (section 3 "The ledger misprices packs that
  regrow", "Waves (M6c)") still tell composers to keep the kinds apart, which is no longer needed for the test.

## Lessons for the playbook

- **A falling pressure is a capacity that grows faster than the health it is credited against.** Do not start
  from the creatures the falling waves share; dump one falling wave over its multiplier with what every bought gun
  deals (`rM6d_lab.cs`, well under a minute). Molten Stair Psycho w38: the stream went 23.9k -> 137k while one sprayer went 1.3k
  -> 32k, and 20.0k of the stream was carried health that never moved. "A regrower and plate" was the trigger, not
  the fault: the regrower made the purse buy sprayers, the slow plated creatures were the carried health.
- **A weapon that deals a share of a body must be priced on the health it is credited against.** The film was
  priced on the wave's own body and credited against the stream with its carried part. Any rule of the form
  "capacity in step with the stream, share fixed on the planned wave" is monotone; anything read on the wave's own
  creatures alone is not, once earlier waves leave creatures on the road. The same holds for a future weapon of
  this kind (a percentage beam, an execute).
- **Regrowers and plate may share a wave again.** The rule "keep them apart until the ledger is fixed" is done
  with: Round83's walk is green on levels 18-20 as composed.
- **The wave solve does not read the ledger's pressure.** A change to `Ledger` or `WaveLoad` pricing cannot move a
  stored wave: the multipliers come from the formula, the scalars and the shares (the one ledger read is the Easy
  raid floor's kill money). Proof this round: 21 readings moved by up to +125 %, 694 data files byte-identical after
  the regen. So a ledger fix needs no re-solve and no replay for the data's sake; replay only because the probe bot
  reads the ledger (`Ledger.PressureOf`), and seven games showed it played the same.
- **Before re-solving, dump the ledger's reading of every stored wave before and after** (`rM6d_dump.cs`, one hash
  a level, under two minutes): it shows which levels a ledger change reaches without writing an asset. The first fix tried here
  reached levels 16 and 17 (28 waves) and was dropped on that dump alone.
- **A monotone fix can still be the wrong size.** Pricing the film on the whole stream (carried creatures at their
  own size) is monotone and reads as physics, but it made the plan buy 20 to 29 sprayers wherever heavy creatures
  were carried and moved 143 waves on five levels by -66 % to +47 %. Prefer the fix that leaves the planned wave's
  reading and the purchase alone.
- **A test that walked only as far as its first failure may not fit its time once it is green.** Round83's walk
  ran 180 s to the first fall on level 18 and needs a little over three minutes (the class takes 253 to 271 s) for all twenty levels: check the runtime
  of a looping test when its last red goes.
- **`pressure.sh` takes every free clone** (`workers.sh count`) unless `PR_WORKERS` is set. M6c's `play.sh` got
  three only because three were free. Set `PR_WORKERS` in a round's `play.sh` (done in `rM6d/play.sh`).
- **`stage.sh diff` lists by date, not by content.** After a regen it shows every re-saved asset; compare bytes
  (`rM6d/cmp.py`) before reading it as a change.

## Tools

`TowerDefenseWorkers/rM6d/`: `run.sh <file> <entry>` (a stage script, its result printed), `regen.sh <label>` (as
rM6c's; md5 against `md5_before.txt`, all 694 `Data` assets at the start of this round), `play.sh <name> "<units>"`
(three clones), `tests.sh` (`@b1.txt`, `@classes.txt` = 127 classes), `cmp.py` (the stage against the project by
content), `dump_before.txt` / `dump_after.txt` / `dump_wholestream.txt` (the ledger's reading of every stored wave:
before, with the fix, with the rejected fix), `tests_*.out`, `play_g1.out`, `traces/`. In the stage:
`Tools/PlayTest/Scripts/rM6d_lab.cs` (+ `rM6d_lab_arg.txt`: "C1_18 3 38" = level, difficulty, wave) and
`rM6d_dump.cs` (+ `rM6d_dump_arg.txt`: the file to write). `rM6c_falls.cs` only reports a fall at the stored
multiplier's own step; the test walks all fifteen, so use `RoundM6dTests` or the lab for a single wave.

**Never run** `PlanSearchTests`, the full generator, the full EditMode suite in one run or
"Tools/Generate/Localisation Tables".

**Tests**: 127 classes one by one, 1248 passed, 0 failed, 53 known skips (1301). Compile clean; stage console 0 errors
after the run.

**Copied back (2026-11-29 04:05): the full list green on the stage (127 classes, 1248 passed, 0 failed, 53 skipped).
Project files newer than the stage in Assets, Tools, ProjectSettings before the copy (robocopy /E /L /XO /XX): none.
Project files to delete: none. Main editor after `recompile`: compiled, console 0 errors, 0 warnings. Not committed.**
