# Round S5 M4c handover (2026-11-28)

Read `rM4c_status_section.md` first, then `rM4b_status_section.md` and `rM4_status_section.md`. **NOT copied back:
two test methods are red, both Ironback Pass's preview rows, where the curator's ruling said to stop.**

- **State. The stage holds rounds M4, M4b and M4c and the project has none of them: do NOT run `stage.sh make` (it
  would wipe all three) before `stage.sh back`.** Changed files: `TowerDefenseWorkers/rM4c/diff_not_copied_back.txt`.
- Nothing committed. Remco's save untouched (MD5 79247f8af6604d72dbb86397d34306a4 at the start and the end). The
  stage editor is stopped; it was run without graphics this round (start it with `TD_STAGE_GRAPHICS=1` for stills).
- **Still red**: `Round88mTests.TheStoredWaves_NameTheirHeavyRoad_AndThePreviewReadsIt` and
  `Round88nTests.ThePreviewsRows_CountTheFlyersOverTheirFront`, three Medium waves of Ironback Pass (10, 21, the raid
  of 24). A troop bound to a road makes it worse (3 breaking waves become 10 to 38); the lever was reverted. It needs
  the curator's word on an engine rule (status section, 2). The tried lever, its lab script and the numbers:
  `TowerDefenseWorkers/rM4c/ironback_road_lever/` and `rM4c/ironback_lab1.out`; `rM4c/c1_engine.py` shows the edits
  (it also holds the `LastBossShare` edits that are already in the stage, so do not run it as it is) and
  `c2_revert_road.py` took the road lever out.
- **To copy back once the curator accepts or fixes the two reds**: `unity command editor_status` on the main editor
  must say playMode "stopped", then `bash Tools/PlayTest/stage.sh back` from the stage. **Project files to delete
  after it: none.**
- **Done this round**: the boss ladder (`WaveScriptSpec.LastBossShare`, new, with `RoundM4cTests`), Hard's walker
  shares on 12, 13 and 14 (0.7 / 0.45 / 0.56) and Longshot Mesa's early boss on Hard (0.65), Basalt Gate's Psycho
  walkers (2.05), the flagged comments, the re-stamp. `wave_tuning.txt` is as M4b left it (1.2 / 1.8 / 1.7 / 1.6).
- **Tools of this round**: `Scripts/rM4c_boss_ladder.cs` (every stored level boss: bar, formula, share, floor, the
  ladder's bar; `stage.sh run rM4c_boss_ladder.cs rM4cBossLadder.Run`). Outside the project, in
  `TowerDefenseWorkers/rM4c/`: `regen.sh <label>` (compile, `ApplyRoundM4`, ladder, MD5 of 1-10), `play.sh <name>
  <units>` (bot runs with traces; a unit is `node:difficulty:policy:seed`, nodes 10-13 are levels 11-14),
  `cycle.sh` (one rung: `setshare.py`, regen, play), `tests.sh`, `classes.txt` (the 107 classes; add `RoundM4cTests`).
  A rung takes about 8 minutes. The rungs' records are in `rM4c/records/`.
- **The skilled bot has no plan for levels 11-14** (`pskip ... no recorded strategy for this cell`): Psycho was read
  with the sensible bot. A skilled reading needs the plan search, which this round was told not to run.
- **Open from M4b, for the next round (not started)**:
  - Ruling 5, the looks: Basalt Gate's road tint, Hollow Strata's sinkhole rim (the sinkhole does not show), the
    landmark lights (`LandmarkBuilder.AddLight`), Longshot Mesa's rose (its mesas do not read as high ground), Basalt
    Gate against Thousand Steps, the `c111`-`c114` stills, the play stills and the contact sheet. Basalt Gate's map
    changed in M4b (the middle run on row 8) and Longshot Mesa has a rift: the M4 stills of both are stale.
  - Ruling 6, the causeway: not tried; level 8 is in M4's state (`ApplyRoundM4Causeway.cs`).
  - `Dlg_L14_Boss`, the Lichenhide's Codex row, the HUD's road countdown still, COMMANDS.md (the apply scripts,
    `rM4_stills.sh`). `Dlg_L12_Whiteout` may still speak of plate on the quiet track: read it against wave 20.
- **Open from this round**: the size of Hollow Strata's bosses (status section, 3), Basalt Gate a step easy on every
  difficulty (scalar 1.2), Psycho of 13 and 14 with a skilled plan, a finer Medium rung.
- **Not written to Docs/**: `rM4c_status_section.md`, `rM4b_status_section.md` and M4's two sections.
- **Never run** `PlanSearchTests`, the full generator, the full EditMode suite or "Tools/Generate/Localisation Tables".
