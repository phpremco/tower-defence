# Round S5 M4f handover (2026-11-28)

Read `rM4f_status_section.md` first, then `rM4e_handover.md`.

- **State.** See the last line of this file for whether the round was copied back. Nothing committed. The stage
  editor is stopped. Remco's save was never written by this round (MD5s in `TowerDefenseWorkers/rM4f/saves_md5_*.txt`).
- **New**: shader `Game/GlowAdditive` (+ keeper material, the Boot scene's keeper list), `SquallFog.hlsl` (global
  `_SquallFogShare`), `GlowDecal.AdditiveBase` / `AdditiveShaderName`, `DroneDefinition.Unlimited` (`_maxActive` 0),
  loc key `base.drone_count_open`, `PlateRegrowthView`, `BasaltEarlyBoss`, test class `RoundM4fTests`.
- **Hand-edited assets** (the full generator would write the same from the code beside them): `HarvestDrone.asset`
  (`_maxActive` 0), `CrystalRegrowth.asset` (`_damage` 120), `CrystalWarlord.asset` and `CrystalWarlord_Corrupted.asset`
  (an Attack clip entry, the Sweep clip), `Level_C1_11.asset` (Hard start money 360: the level's own sum, kept by
  `ApplyRoundM4`; apply it AFTER a compile/refresh, an edit made just before the run was once overwritten).
- **Tools**: `rM4f_lib.sh` (the still helpers as a library), `rM4f_fx.sh` (blows and skills at Ironback's first gate,
  `TAG=before|after`), `rM4f_whiteout.sh` (the level under a squall from wave 1), `rM4f_boss.sh` (the Warlord alone
  at the gate: swing frames, then plate cut and a regrowth primed), `rM4f_spawn.cs`, `rM4f_guns.cs`,
  `rM4f_warlord.cs`, `rM4f_fog.cs`, `rM4f_money.cs`, `Scripts/ApplyRoundM4f.cs` (the shader keepers).
  Outside the project, `TowerDefenseWorkers/rM4f/`: `play.sh`, `tests.sh`, `sub.py` (edits that respect CRLF files),
  `eol.py`, `play_*.out`, `tests_*.out`, `restamp.out`, `md5_data_*.txt`.
- **Shell trap**: in this Bash tool a heredoc loses doubled backslashes; write Python with backslashes through a file.
  `grep -c $'\r'` reports 0 on CRLF files here; `GlowDecal.cs` and `BossAbilities.cs` are CRLF.
- **Workers flake**: one of five pressure workers wrote no records in two of four batches (`result="missing"`);
  rerun the missing units.
- **Open**: status section, 4.
- **Never run** `PlanSearchTests`, the full generator, the full EditMode suite or "Tools/Generate/Localisation Tables".

**Copied back to the project on 2026-11-28 (the open editor was stopped). Project files to delete: none.** Calibration inputs 8815feb9 (current).
