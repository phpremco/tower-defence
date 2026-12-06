# Round S5 M7b-2 handover (2026-11-29), covering M7b-1, M7b-1b and M7b-1c too

**State. NOT copied back, no commit, no `Docs/` edit.** Everything of the four M7b rounds is in the stage only. The stage
compiles (0 errors, 0 warnings in the compiler output), its editor is stopped, no clone editor runs. The full test list is
green. **The copy-back is blocked by ruling 19: LOW loses to the Medium Gravemaw bar of 9956 in the fight tool** (and HIGH
too, by 65 hit points). The curator decides the bar; after that the copy-back is one short step (below). Never run
`stage.sh make`. Remco's saves were not read or touched (the scripts' own MD5 guard aside). The numbers and tables are in
`rM7b2_status_section.md`; this file is what the next agent needs to act. The earlier handovers stay valid:
`rM7b1c_handover.md` (it holds M7b-1b's and M7b-1's below it) and `rM7b1c\harvest_api.md`.

## What the curator has to decide (the block)

Fight tool, Remco's 19 cells, waves off, seeded, measured:

| Bar | HIGH (his upgrades, all guns level 3) | LOW (the bot's upgrades, ten guns level 1) |
| --- | --- | --- |
| 9956 (today's, ruling 19's floor) | **loses**: 9891 dealt, the base falls at 144.9 s on the road clock with 65 left | **loses**: 6609 dealt, the base falls with 3347 left (run twice, identical) |
| 7622 (the rule's own number) | wins at 29.5 s on the road clock, in front of gate 1, base whole | wins at 32.4 s, climbing down from gate 1, base whole |

The bot's full game of level 20 Medium (lifted waves, real wave 60, bar 9956) wins 60/60 with the base whole and kills the
boss in 46.6 s from spawn, in front of gate 1. `DrillFinaleBoss` was **not** changed: `{ 0.3, 0.25, 0.4, 0.6 }`.

- To keep 9956: nothing to regen. Copy back as the stage is.
- To take another Medium bar `B`: `DrillFinaleBoss[1] = B / 39825` in `LevelSpecs.Crystal.18_20.cs`, compile, one regen
  (`stage.sh run ApplyRoundM7b2.cs ApplyRoundM7b2.Run`, about 90 s). Then `md5sum -c ../rM7b2/md5_final.txt` from the stage
  must name `Waves_C1_20.asset` only, and a plain `diff` against `rM7b2\regen2\Waves\Waves_C1_20.asset` (the waves as they
  are now) must show the `_continentBossHealth` line of Medium's wave 60 only. Then
  confirm with `SET=LOW BAR=<B> bash Tools/PlayTest/rM7b2_fight.sh 60` twice and `SET=HIGH` once, replay
  `19:1:sensible:1`, and rerun `WaveFormulaTests`, `RoundM6cTests`, `RoundM6dTests`, `RoundM7bTests`, `RoundM7b2Tests` and the
  finale classes.

## The copy-back, when it is allowed

1. `python -I rM7b2\cmp_project.py` (read-only): today 83 files only in the stage, 64 differ, **0 where the project's copy
   is newer**, 7 only in the project (all `Tools/PlayTest/__pycache__/*.pyc`). The lists: `rM7b2\report\cmp_project_final.txt`.
   Run it again right before: Remco or another agent may have touched the project since.
2. Run-state files: `frames_arg.txt`, `r88c_cam_arg.txt`, `rM4e_gate_arg.txt` and `rM6d_dump_arg.txt` were reset to the
   project's bytes. New run-state files of these rounds go along (`rM7b1_*arg.txt`, `rM7b1c_*_arg.txt`, `rM7b2_guns_arg.txt`,
   `rM7b2_bar_arg.txt`, `rM7b2_player_arg.txt`): harmless. No `.log` and no `Plans_old_*` file is in the list.
   `ProjectSettings.asset` is not under `Assets` or `Tools`, so `stage.sh back` leaves it.
3. Removed or renamed by these rounds: **no file.** (M7b-1 removed one test method and `EnemyView.Displace`, not a file.)
4. `unity command editor_status` of the main editor must say `"playMode":"stopped"` right before `stage.sh back` and before
   every later editor action. Then `recompile`, `recompile_status`, `console --level error`, `console --level warning`:
   expected 0 and 0, CS0618 in `BalanceProbeTests.cs` the one allowed warning. Note: `stage.sh compile` itself sends
   `unity command refresh`, which this CLI no longer has, and that writes one console **error** ("No command named
   'refresh'"). Don't use `stage.sh compile` on the main editor and don't read that line as a game error.

## What M7b-2 changed in the stage

- **Code:** `Balance/BalanceRules.cs` (`RampLengthWaves`, `RampLengthPower`, `RampLengthPowerFor`), `Balance/WaveFormula.cs`
  (`Lifts`, `Lift`), `Balance/WaveSolver.cs` (the lift in `Solve`), `Balance/InputHash.cs` (the lift; every level's input
  hash moves, the calibration was stale already and was not re-stamped), `Editor/LevelSpecs/LevelSpecs.Crystal.11_14.cs`
  (wave 24's stampede per difficulty), `Editor/LevelSpecs/LevelSpecs.Crystal.18_20.cs` (three stampedes, the two
  one-wave troops of level 20, `DrillWalkers` `{ 1, 1, 0.8, 1.1 }`).
- **Tests:** `Tests/EditMode/RoundM7b2Tests.cs` (new, 5 tests, with its `.meta` made by Unity), `WaveFormulaTests.cs` (one
  line, flagged).
- **Data (regen run twice: `ApplyRoundM7b2.cs` = `ApplyCampaignLevels("C1_13", "C1_18", "C1_19", "C1_20")`):**
  `Waves_C1_13`, `_18`, `_19`, `_20`, `Level_C1_13.asset` (serialisation defaults only), `Level_C1_20.asset`
  (`_balanceTargetScale`). Nothing else of 1529 hashed files.
- **Report files the tests rewrote:** `balance_ledger.txt`, `monoculture_ledger.txt`, `drone_lens.txt`, `finale_balance.txt`,
  `finale_boss_share.txt`. `calibration.txt` and `calibration_waves.txt` are byte-identical to before.
- **Tools (new):** `rM7b2_fight.sh`, `rM7b2_seedload.cs` (the player's upgrades in memory: `KEEP`, `BOT` or `SET Id=n ...
  perk:Id`), `rM7b2_upgrades.cs` (logs the upgrades in use and what they do to each gun), `rM7b2_guns.cs`, `rM7b2_bar.cs`,
  `rM7b2_guns_HIGH.txt`, `rM7b2_guns_LOW.txt`, `rM7b2_state.cs` (time scale, outcome, base, creatures),
  `rM7b2_harvest_repro.sh`, `Scripts/ApplyRoundM7b2.cs`. Outside the stage, in `rM7b2\`: `apply_edits.py` (the edits as
  applied), `waves_diff.py` (per-wave diff with the expectation), `fightlog.py` and `timeline.py` (fight logs),
  `cmp_project.py`, `play.sh`, `tests.sh`, `classes_all.txt`, `backup\` (every edited file as it was), `backup_full\` (all
  `Data` and `Art/Terrain` of before the regen), `regen1\Waves` (after the first regen).

## Facts the next round needs

- **The stage's play session has no permanent upgrades at all** (a plain save). Every earlier Gravemaw fight ran like that.
  Use `PLAYER=` of `rM7b2_fight.sh` to set them.
- **`rM7b1c_harvest.sh` loses the level at 292 s on level 20**: wave 1's 13 creatures are on the field when it switches the
  waves off, and nothing shoots them. Give it guns or kill them before it is used for income.
- **The console error of M7b-1c was not reproduced** in three seeded runs with one and two harvest drones (0 errors, 0
  warnings). An unknown Pipeline command (as `stage.sh compile`'s `refresh`) writes exactly one console error; M7b-1c's
  run overlapped its own compile and tests. Likely that, not proven.
- **A real bar is weaker for the player than a huge one in this tool**: a threshold that comes due while the boss straddles
  gate 1 calls it off the gate after one loop (3.2 s instead of the 21.5 s it takes to break it), and it walks on behind
  the standing gate. Don't size a bar from a huge-bar run alone.
- **No ordinary burrow happened in any of the six fights**: the thresholds came due between road 18.4 and 24.6, past the
  last place (road 18) from which spot 2 (road 24) is still ahead. Each became a roar.
- The reader calls a fight dead when its log ends inside a chunk of 150 frames. A lost level ends the log too: read the
  `end:` line of the `.out` (outcome and base) with it. HIGH and LOW at 9956 are losses, not kills.
- Bot units are `node:difficulty:policy:seed` with node = level - 1 and the policy `sensible`: `19:1:sensible:1` is level
  20 Medium. `rM7b2\play.sh <name> <units>` runs two clones; `MULT=1.15,1.3` for the headroom runs.
- `Waves_C1_13.asset` now carries `_continentBossHealth: 0` on every wave (the field's default; the file was older than the
  field). `waves_diff.py` ignores that line.
- Level 20's first stampede uses pack 5, not the prep's 4 (pack 4 failed the lean rule on Medium's wave 34) nor its first
  fallback 3 (three small packs).

> **Corrected by M7b-4 and M7b-5:** Rollers written to a nest on levels 7-20 come in at the road start (no spawn-origins
> asset), so the nest joins named in point 2 don't happen in the game. Level 18's wave 33 stampede was withdrawn.

## Not done, in the order I would do it

1. The curator's bar decision, then the copy-back.
2. One still of each stampede (13 w24, 18 w33, 19 w33, 20 w34, 20 w47), with where the pack comes out. For level 19 the
   code and data say the ravine nest joins the long road 8 cells from its start, before all three gates; for level 18
   the channel's nest lies between two legs of the road, one of them behind two gates (read, never looked at).
3. Level 20 Medium at x1.15 and x1.3 (`MULT=1.15,1.3 bash rM7b2/play.sh head "19:1:sensible:1"`), then Psycho, Hard on 18
   and 19, Medium on 10, 13 and 17.
4. Level 18 Medium is at the cliff for the bot (base 173.6 of 800, 800 in M6d). The fallback is 12 Rollers on wave 33.
5. `DrillWalkers` Hard: 0.8 wins with the base whole and 901 gate damage; a share between 0.8 and 0.97 is open.
6. Easy's bar by the rule (0.63 x Medium), once Medium is settled.

## Processes

Started and stopped by me: the stage's graphics editor (started once, pid 119984, stopped with `stage.sh stop`), and two clone editors per bot pair, which `pressure.sh` closed itself. Left running: nothing of mine. Not
touched: the main editor, its import workers, Unity Hub, `unity.exe serve`.
