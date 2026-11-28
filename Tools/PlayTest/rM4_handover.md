# Round S5 M4 handover (2026-11-28)

Read `rM4_status_section.md` (what was merged and imported, the looks, the checks, the open points) and
`rM4_level_guide_section.md`. **Stopped at the context limit with red tests; NOT copied back.**

- **State. The stage holds the whole round and the project has none of it: do NOT run `stage.sh make` (it would wipe
  the round) before `stage.sh back`.** The list of changed files is `TowerDefenseWorkers/rM4/diff_not_copied_back.txt`.
- **Why not copied back**: 21 tests in 12 classes are red for levels 11-14 (`rM4/tests_all.out`, list in the status
  section, 6): rule tests that now read the four new levels, and lists that pin "only levels 9 and 10". Levels 1-10
  are untouched by them. Fix or rule on those, then copy back.
- Nothing committed. Save untouched (MD5 79247f8af6604d72dbb86397d34306a4).
  The stage keeps its junction `stage/ArtSource`; its editor was started with `TD_STAGE_GRAPHICS=1` (stills).
- **Targeted steps**: `stage.sh run ApplyRoundM4.cs ApplyRoundM4.Run` (levels 11-14: theme, level, map, landmark, bake,
  map site, story, scans, waves solved, start money, look variants, landmarks on the variant sets; safe to run again),
  `ApplyRoundM4Causeway.cs ApplyRoundM4Causeway.Run` (level 8's flooded shoulders and bake), `ApplyRoundM3.cs` (the
  sprayer's numbers and the combat rules), then `r88b_restamp.sh <label>` when the input hash moved (move its
  `Tools/PlayTest/r88b_<label>.log` out of the project afterwards).
- **Levels 15-20**: still `LevelSpecs.CrystalDrafted` (specs v2 merged, compile, not generated). `Crystal11To14` is in
  `LevelSpecs.Crystal`. The Lichenhide still has no Codex row (level 15's round).
- **Dated known outlier, not red**: `RailgunDuelAssetTests.TheDuels_Hold_PerCoin(2)`, five Oozers, sprayer 0.73 of the
  Tesla with every permanent upgrade (the ruled multiplier on the film's rate). A decision; numbers in the test's comment.
- **Never run `PlanSearchTests` as a check.**
- **Tools**: `rM4_stills.sh <node...>` (overview + play still per node; `CROPS="10 11"` adds landmark, gate and base
  crops; `DEBUG=1` prints `rM4_debug.cs`), `rM4_marks.cs`, `rM4_debug.cs`, `Scripts/rM4_film_whatif.cs` (the level-3
  sprayer at other shares and ceilings). Records: `pressure_rM4_smoke_records.txt`, `pressure_rM4_guard_records.txt`.
- **Outside the project**: `TowerDefenseWorkers/rM4/` (`ed.py`, `e1_specs.py` .. `e6_causeway.py`, `apply*.out`,
  `restamp.out`, `tests_all.out`, `guard.out`, `smoke.out`, `md5_wl_before.txt`, `Level_C1_08_before.asset`,
  `c1_contact.png`, `new_overviews.png`, `new_crops1.png`, `new_look2.png`, `look3.png`); stills in `stage/Logs/rM4/`.
- **Project files to delete**: none from this round.
- **Not written to Docs/**: `rM4_status_section.md`, `rM4_level_guide_section.md`. COMMANDS.md wants the two apply
  scripts and `rM4_stills.sh`.
- **Next**: the looks' open points (Hollow Strata's sinkhole does not show, Longshot Mesa's mesas do not read as high
  ground, Basalt Gate against Thousand Steps), the ladders of 11-14 (Basalt Gate and Hollow Strata are lost on Medium at
  the first-guess scalar), then levels 15-17.
