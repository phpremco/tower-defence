# Round S5 M4e handover (2026-11-28)

Read `rM4e_status_section.md` first, then `rM4d_handover.md`.

- **State.** **NOT copied back: the open editor was in Play Mode (Remco playing) at the end of the round and for the
  eight minutes waited after it.** The stage holds the whole round and the project has none of it: do NOT run
  `stage.sh make` (it would wipe the round). To finish: `cd <stage> && bash Tools/PlayTest/stage.sh back` once
  `unity command editor_status` on the open editor says playMode "stopped" (the script checks that itself). The
  changed files are in `TowerDefenseWorkers/rM4e/diff_before_copy_back.txt` (plus dialogue assets and LayoutLab's
  bin/obj, which differ by date only).
- Remco's save was not touched by this round, but **its MD5 moved**: progress.json 79247f8af6604d72dbb86397d34306a4 at
  the start, 90770df91c5c958837f0da1488c1cab5 at 10:16 and 37014bdbe08ec773d767a840561d7cb8 at 10:30, written by the open editor while Remco
  played (the stage and the clones have product names and save folders of their own). The stage editor is stopped. Nothing committed. **Project files to delete: none.**
- **New data fields**: `LookSpec.RoadLayer`, `RoadLift`, `PlainProps`; `LandmarkSpec.GlowStrength`, `GlowRadius`,
  `GlowRing`, `EmissionGain` (the `Light*` fields are gone); `VisualTheme._plainProps`; `LevelLandmark.Glow*`,
  `EmissionGain`. `GlowDecal.PlaceRing` is new. Test class `RoundM4eTests`.
- **Tools**: `rM4e_stills.sh` (overview with crops, and `PLAY=1` a real play still: guns through the placement path
  round gate `GATE`, waves on, HUD), `rM4e_towers.cs`, `rM4e_creatures.cs`, `rM4e_uncull.cs` (stills only: the
  instancer culls against the game camera, a moved still camera lost every group outside the game's view).
  Outside the project, `TowerDefenseWorkers/rM4e/`: `contact.py` (sheet + Delta E), `play.sh`, `tests.sh`, `e*.py`
  (the edits), `tests_all.out`, `play_*.out`, `diff_before_copy_back.txt`, `c1_contact.png`, `c108_try_waterside_decks.png`.
- **Regenerate 11-14**: `stage.sh run ApplyRoundM4.cs ApplyRoundM4.Run` (about 100 s; waves solved again, identical
  when the specs' gameplay is).
- **Open**: status section, 4. From M4d and still open: the small items (`Dlg_L14_Boss`, Lichenhide's Codex row, the
  HUD's road countdown still, COMMANDS.md), Psycho of 13 and 14, Easy of 11-14, the status sections not yet in Docs/.
- **Never run** `PlanSearchTests`, the full generator, the full EditMode suite or "Tools/Generate/Localisation Tables".
