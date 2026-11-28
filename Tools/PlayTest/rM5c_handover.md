# Round S5 M5c handover (2026-11-28)

Read `rM5c_status_section.md` first, then `rM5b_handover.md` for what came before.

- **State.** Nothing committed. The stage editor is stopped (it ran with `TD_STAGE_GRAPHICS=1`). Copy-back: last line.
- **This round**: looks of levels 15 and 17 (theme data in `LevelSpecs.Crystal.15_17.cs`), the steam puffs
  (`LiquidLifeBuilder`), the Psycho last bosses of 16 and 17 and the Psycho walkers of 15, the stills, Delta E, the
  guard, the tests.
- **The stall**: the first agent stopped at 15:26 with `Round65Tests:` open. Not a hang of that class (12/12 in
  23 s): every Unity process on the machine ended at that minute and the Hub restarted at 15:27 (the open editor
  dates from 15:28). The stage's log ends in "IPC stream failed to read".
- **`S5_decisions.md`**: the project's copy was newer than the stage's (Remco's answers of 2026-11-28, written
  after the stage was made). `stage.sh back` copies whatever differs, so the stage's older copy would have
  overwritten it. The second agent copied the project's file into the stage first. **Rule for later rounds: before
  `stage.sh back`, list the files the project holds newer than the stage** (robocopy project -> stage with `/L`).
- **Remco's save**: its MD5 differs from the round's start (`rM5c/saves_md5_start.txt` vs `saves_md5_resume.txt`);
  it changed between 15:26 and 22:25, while no stage process ran. The stage has its own product name and cannot
  write it; Remco played.
- **Open for the curator** (FLAGGED):
  1. Ember Shelf Psycho went from "won, 149 left" (M5b) to lost on the last wave with `EmberLastBoss` Psycho 1.94.
  2. Level 15 Psycho is a cliff again: swept at walkers 1.8, lost on wave 30 of 32 at 1.85. One seed.
  3. Ember Shelf's nearest look is Longshot Mesa, Delta E 9.2.
  4. Regrow chevrons, acid film on bar and chip, and the vein's `_Half` / `_Empty` pieces: stills taken, verdict not
     written down by the first agent, not judged by the second.
  5. The calibration stamp was not looked at this round; wave data of 15-17 moved, so treat it as stale.
- **Still open from M5b**: the Fire Larva's description names the Cinder Matriarch; `Docs/STATUS.md` 538-539 and
  `Docs/BALANCE.md` 592 describe the ore stock; levels 15 and 16 a step easy on Medium and Hard.

## Tools

`TowerDefenseWorkers/rM5c/`: `tests.sh @classes.txt` (123 classes), `batch_00..06` (the second half in tens),
`tests_final.out`, `play.sh <name> <units>`, `play_p1..p4.out` (walkers 1.9, 1.7, 1.8, 1.85), `play_final.out`,
`contact.py`, `c1_contact.png`, `delta_e.txt`, `stills_*.out`. In the stage: `Tools/PlayTest/rM5c_stills.sh crust|mine`
with `rM5c_harvester.cs` and `rM5c_drone.cs`.

**Never run** `stage.sh make` before the copy-back is confirmed below, `PlanSearchTests`, the full generator, the
full EditMode suite or "Tools/Generate/Localisation Tables".

**Tests**: 123 classes one by one, 1215 passed, 0 failed, 53 known skips; stage console 0 errors.

**Copied back to the project on 2026-11-28 about 22:35 (the open editor was stopped). Project files to delete: none.**
