# Round S5 M3 handover (2026-11-28)

Read `rM3_status_section.md`. **Finished; nothing half-written.**

- **State.** Stage copied back once at the end. Nothing committed. Save untouched (MD5 79247f8af6604d72dbb86397d34306a4).
  The stage keeps its junction `stage/ArtSource`.
- **Targeted step**: `stage.sh run ApplyRoundM3.cs ApplyRoundM3.Run` (sprayer, combat rules, hero art's wide blade
  parts), then `r88b_restamp.sh` when the input hash moved.
- **Known outliers, not red**: the sprayer on its own fight past level 1 (`CombatRulesTests`, dated list). A decision.
- **Never run `PlanSearchTests` as a check**: it rewrites `Tools/PlayTest/Plans` for an hour.
- **Tools**: `rM3_stills.sh` (rM2's scenes with the animators awake: lichen, lichenprobe, acid, slash, pod, gravemaw,
  l8, l10, hud), `rM3_animate.cs`, `Scripts/rM3_film.cs` (the sprayer's numbers), `Scripts/rM3_film_sweep.cs`.
  `rM2_scene.cs` gained `gravemaw_art` and the wide blade in `slash`; its `exposed` takes `0 <second> <zoom>`.
- **LayoutLab**: build with `--artifacts-path` outside the project and run the dll with Unity's `dotnet.exe`
  (`dotnet run` with that option hands the path to the program and leaves `bin` / `obj` in the folder).
- **Outside the project**: `TowerDefenseWorkers/rM3/` (edit scripts `e1`..`e8`, `tests1.out`, `tests2.out`, `guard.out`,
  `restamp.out`, `md5_*`, `layoutlab_all.txt`, `layoutlab_lint.txt`, the still sheets, `base/` = the files before the merge).
- **Project files to delete**: none from this round.
- **Not written to Docs/**: `rM3_status_section.md`, `rM3_combat_rules_section.md`. COMMANDS.md wants `ApplyRoundM3.cs`,
  `rM3_stills.sh` and the LayoutLab line.
- **Next**: the sprayer's steps (a ruling), then levels 11-20 into `LevelSpecs.Crystal` (specs v2).
