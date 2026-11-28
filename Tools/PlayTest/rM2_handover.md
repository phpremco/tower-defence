# Round S5 M2 handover (2026-11-28)

Read `rM2_status_section.md` (what was built and imported, the checks, the open points). **Stopped at the context
limit with the open points listed there; nothing half-written.**

- **State.** Stage copied back once at the end. Nothing committed. Remco's save untouched (MD5
  79247f8af6604d72dbb86397d34306a4). The stage has a junction `stage/ArtSource` -> the project's `ArtSource` (the
  Blender sync reads it; `stage.sh make` does not touch it).
- **Targeted steps** (stage, in this order): `stage.sh run ApplyRoundM2Data.cs ApplyRoundM2Data.Run`,
  `ApplyRoundM2Art.cs ApplyRoundM2Art.Run`, `ApplyRoundM2Env.cs ApplyRoundM2Env.Run`. The Lichenhide's voice came from
  `ApplySounds.cs`, which also reset the library's gains to 1 and rewrote 28 enemy assets in the stage: those were
  put back from the project, only `Voice_Lichenhide.asset` and the Lichenhide's reference were kept. **Do not run
  ApplySounds in the stage without putting `SfxLibrary.asset` back.**
- **ArtSource**: `Exports/_staging/` is gone (copied, verified, removed; list in
  `TowerDefenseWorkers/rM2/staging_deleted.txt`). `Exports/Mercer`, `Gravemaw`, `Gadget_RAT` and two `.blend` files
  changed in the working tree.
- **Levels 11-20**: still `LevelSpecs.CrystalDrafted`. Their rewards and the Lichenhide now exist, so the teasers of
  15 no longer fail for a missing asset (the `TODO(unity)` comments in `LevelSpecs.Crystal.15_17.cs` are stale).
  Next: move them into `Crystal`, `ApplyCampaignLevels`, then `ApplyLookVariants` and `RebuildLandmarks("C1")`.
- **Known red**: `Round87Tests...TheLaserCostsNoMoreThanThePriceRuleAllows` (cause and three options in the status
  section, 4). `ClosedLoopAcceptanceTests` not run (stale measurement, as before).
- **First to look at**: the rosettes (status, Open 1) with `rM2_stills.sh lichen` and `rM2_shed_probe.cs`; then the
  stills not taken (`rM2_stills.sh slash pod gravemaw l8`).
- **Tools**: `rM2_stills.sh` (scenes l8, l10, hud, lichen, acid, slash, pod, gravemaw), `rM2_scene.cs`, `rM2_shot.cs`
  (a still with an aim), `rM2_laser.cs`, `rM2_shed_probe.cs`. Records: `pressure_rM2_guard_records.txt`.
- **Outside the project**: `TowerDefenseWorkers/rM2/` (`ed.py`, `e1_data.py` .. `e15.py`, `loc.py`, `md5_before.txt`,
  `md5_now.txt`, `guard.out`, `stills/`).
- **Project files to delete**: none from this round. `Tools/PlayTest/rM2_arg.txt` is an argument file (harmless).
- **Not written to Docs/**: `rM2_status_section.md`. COMMANDS.md wants the three steps above and `rM2_stills.sh`.
