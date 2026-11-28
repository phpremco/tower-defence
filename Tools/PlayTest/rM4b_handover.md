# Round S5 M4b handover (2026-11-28)

Read `rM4b_status_section.md` first (what was ruled, what was done, what is still red and why), then `rM4_handover.md`
and `rM4_status_section.md` (the round this one finishes). **Stopped at the context limit. NOT copied back: four test
methods are still red and the looks and the causeway were not started.**

- **State. The stage holds rounds M4 and M4b and the project has neither: do NOT run `stage.sh make` (it would wipe
  both) before `stage.sh back`.** Changed files: `TowerDefenseWorkers/rM4b/diff_not_copied_back.txt`.
- Nothing committed. Remco's save untouched (MD5 79247f8af6604d72dbb86397d34306a4 at the start and the end).
  The stage editor was started with `TD_STAGE_GRAPHICS=1` and stopped at the end; the stage keeps its junction
  `stage/ArtSource`.
- **Still red** (`TowerDefenseWorkers/rM4b/tests_all.out`; details and levers in the status section, 5):
  1. `WaveFormulaTests` x2: the boss ladder of 11 to 14 (floors of 13, Psycho of 11 against 10). Needs the ladder.
  2. `Round88mTests.TheStoredWaves...` and `Round88nTests.ThePreviewsRows...`: Ironback Pass, a lone Bulwark on the
     small front of a leaning wave. Needs a ruling or an engine lever (a troop bound to one road).
- **Flagged test edits the curator must confirm** (each carries a dated `FLAGGED, S5 M4b` comment): the two-front lean
  rules skip a map of three fronts (`Round88mTests.SplitSpecs`, two loops of `Round88nTests`), `RoundATests` skips a
  map of three fronts (the flip mirrors two roads), `WaveGrammarTests` reads "its surprise is the level's event" on a
  map of one road only. New: `RoundM4bTests` (the lean on three fronts).
- **Targeted steps**, all safe to run again: `stage.sh run ApplyRoundM4.cs ApplyRoundM4.Run` (levels 11-14 from their
  specs, waves solved, about 100 s), `ApplyRound88bThreat.cs ApplyRound88bThreat.Run` (the boss volleys),
  `ApplyRoundM3.cs ApplyRoundM3.Run` (the sprayer and the combat rules), then `r88b_restamp.sh <label>` (about 3 min;
  move `Tools/PlayTest/r88b_<label>.log` out of the project afterwards).
- **Tools of this round**: `Scripts/rM4b_wave_dump.cs` with `rM4b_wave_dump_arg.txt` ("C1_13 1" prints the health
  multiplier of every Medium wave, "C1_12 1 21 24" the groups of waves per road). LayoutLab:
  `"<Unity>/Editor/Data/DotNetSdk/dotnet.exe" run --project Tools/LayoutLab -- all | map C1_11 | flip C1_13 | lint`
  answers a layout question in seconds; use it before every regenerate.
- **Bot runs** (worker clones, the stage editor is not needed):
  `PR_POLICIES=sensible PR_SEEDS=1,2,3 PR_MULTIPLES=1 PR_RECORDS=Tools/PlayTest/pressure_rM4b_<name>_records.txt bash Tools/PlayTest/pressure.sh "10,11,12,13" "1"`
  (nodes 10 to 13 are levels 11 to 14; 12 units take about 6 minutes on 5 clones). Read a records file with
  `grep ^prun <file> | cut -d'|' -f2-11`.
- **Scalars now** (`wave_tuning.txt`): C1_11 1.2 (was 1.45), C1_12 1.8, C1_13 1.7, C1_14 1.6 (was 2.05).
- **Outside the project**: `TowerDefenseWorkers/rM4b/` (`b1_specs.py` .. `b6_ironback.py`: the exact edits, `ed.py`,
  `apply*.out`, `restamp*.out`, `tests_all.out`, `guard.out`, `smoke.out`, `hard.out`, `film.out`, `md5_wl_now.txt`).
- **Project files to delete**: none.
- **Not written to Docs/**: `rM4b_status_section.md` (and M4's two sections).
- **Next, in this order**: (1) the curator's word on the flagged edits and on Ironback's rows; (2) the boss ladder
  of 11-14 together with the scalars (status section, 5 and 6); (3) the looks of ruling 5 (11's road tint, 14's
  sinkhole rim, landmark lights, 13's rose, the stills and the contact sheet) and the causeway of ruling 6, none of
  which was started; (4) full test run, guard, copy back.
