# Round S5 M7b-5 handover (2026-11-30): level 18's wave 33 back to M6d's, more seeds, tests, copy-back

**State.** Written just before the copy-back. How it went is in the round's report to the curator and in
`TowerDefenseWorkers\rM7b5\report\`. No commit and no `Docs/` edit. All M7b rounds, the games, the flagged tests and the open
points are in `rM7b5_status_section.md` (for the end of `Docs/STATUS.md`).

## What this round changed

- `LevelSpecs.Crystal.18_20.cs`: level 18's three wave 33 stampede lines and their constant are gone. **The level 18 stampede was
  withdrawn on every difficulty** (ruling 34). The comment on level 19's stampede now says it comes in at the road start.
- `ApplyRoundM7b4.cs` ran again for C1_18. Only `Waves_C1_18.asset` changed under Assets, Packages and ProjectSettings. It is
  byte-identical to the project's and to the `old33` overlay (MD5 `b93079c7d2fd872ed29960071b9f9d74`).
- Tools: that script's comment, correction notes in `rM7b2_status_section.md` and `rM7b2_handover.md`, the
  `pressure_rM7b5_*` record files (one per game) and this file with the status section. No test was edited.

## Boss code check (ruling 37)

`rM7b2\ready` with `rM7b3\report\code.diff` applied equals the stage's `Scripts/Bosses` byte for byte (`.meta` files
aside). Under Assets, the stage differs from `ready` only in those 11 changed scripts, two new files (`GateBurrow.cs` and
`RoundM7b3Tests.cs`) with their `.meta` files, the level spec and `Waves_C1_18.asset`. The level 20 asset and
waves, the boss and enemy data and the balance rules are the same files. So M7b-3's fights count and were not replayed.
List: `rM7b5\report\boss_check.txt`.

## For the next round

- Game records: `Tools/PlayTest/pressure_rM7b5_<game>_records.txt`, one game each. Traces and logs: `rM7b5\traces\`.
  `rM7b5\play1.sh <clone> <name> <unit> [overlay]` plays one game, `lane.sh` several on one clone, and `games.py` summarises them.
- `rM7b5\tests.sh` reads the console after every class. `logwarn.py` lists every warning in the editor log with the test that
  caused it. **The Pipeline's console gives only the last 2000 entries** (`"returned"` and `counts`). The full count is in
  `groundTruth` (`consoleErrors`, `consoleWarnings`). Read that one, after the last class.
- `r73_playmode_worker.sh` reads the MD5 of Remco's save, and only `pressure.sh` and `workers.sh` are allowed to. So
  `rM7b5\rec.sh` runs PlayMode tests in a clone without reading the save. Check first that the clone equals the stage.
- `pressure.sh` on three clones at once can log "Failed to start Pipeline Server: only one usage of each socket address"
  in a clone. That is the Pipeline package, not the game.
- `stage.sh back` doesn't delete files. These rounds renamed or removed no file.

## Not done

The deferred runs and the nest fault (see the status section). Level 18 Hard was not replayed on the wave as it is now.
