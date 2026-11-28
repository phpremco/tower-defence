# Round S5 M4d handover (2026-11-28)

Read `rM4d_status_section.md` first, then `rM4c_status_section.md`, `rM4b_status_section.md` and `rM4_status_section.md`.

- **State.** Rounds M4, M4b, M4c and M4d were copied back from the stage into the project (`stage.sh back`, after
  `editor_status` on the open editor said playMode "stopped"). Nothing committed. The stage still holds the same
  files; `stage.sh make` is safe again once the project has been checked. **Project files to delete: none.**
- Remco's save untouched (MD5 79247f8af6604d72dbb86397d34306a4 at the start and the end). The stage editor is stopped.
- **Done this round**: Ironback's two preview tests are green by data (`WaveScriptSpec.LeanGroundFloor`, new, 0 by
  default; Ironback Medium 1, with `RoundM4dTests`); Longshot Mesa's scalar 1.7 -> 1.3 with Hard walkers 0.7 and early
  boss 0.8; Basalt Gate's scalar 1.2 -> 1.3; the boss ladder re-laid (Hollow Strata's Medium boss 8019 -> 6155); the
  re-stamp; 109 EditMode classes green.
- **For the curator to confirm**: the new field and the two test edits that read it (`Round88mTests` expected share,
  `Round88nTests` `LeanGround`); Mesa at 1.3 where the ruling said "try 1.45" (1.45 lost Hard twice at walkers 0.7).
- **Tools of this round**: `Scripts/rM4d_ironback_lab.cs` with `rM4d_ironback_lab_arg.txt` (a line is
  "name difficulty=floor ..."; counts the leaning waves of Ironback that break the three preview rules). Outside the
  project, in `TowerDefenseWorkers/rM4d/`: `regen.sh`, `play.sh`, `cycle.sh`, `setshare.py`, `tests.sh`, `classes.txt`
  (109 classes), `ladder_*.out`, `records/`, `tests_all.out`, `restamp.out`, `diff_before_copy_back.txt`.
- **The skilled bot has no plan for levels 11-14**: Psycho was read with the sensible bot.
- **Open, the looks (M4b's ruling 5, not started)**: Basalt Gate's road tint, Hollow Strata's sinkhole rim (the
  sinkhole does not show), the landmark lights (`LandmarkBuilder.AddLight`), Longshot Mesa's rose (its mesas do not
  read as high ground), Basalt Gate against Thousand Steps, the `c111`-`c114` stills, the play stills and the contact
  sheet. Basalt Gate's map changed in M4b (the middle run on row 8) and Longshot Mesa has a rift: the M4 stills of
  both are stale. Start the stage editor with `TD_STAGE_GRAPHICS=1` for stills.
- **Open, the causeway (ruling 6)**: not tried; level 8 is in M4's state (`ApplyRoundM4Causeway.cs`).
- **Open, small**: `Dlg_L14_Boss`, the Lichenhide's Codex row, the HUD's road countdown still, COMMANDS.md (the apply
  scripts, `rM4_stills.sh`). `Dlg_L12_Whiteout` may still speak of plate on the quiet track: read it against wave 20.
- **Open, balance**: Basalt Gate's Hard still untouched (900 x3) at scalar 1.3; Psycho of 13 and 14 with a skilled
  plan (lost on 16 of 28 and 19 of 34 by the sensible bot); Easy of 11-14 not played; Medium a step easy on 11, 13, 14.
- **Not written to Docs/**: `rM4d_status_section.md`, `rM4c_status_section.md`, `rM4b_status_section.md` and M4's two.
- **Never run** `PlanSearchTests`, the full generator, the full EditMode suite or "Tools/Generate/Localisation Tables".
