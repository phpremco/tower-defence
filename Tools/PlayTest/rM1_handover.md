# Round S5 M1 handover (2026-11-28)

Read `rM1_status_section.md` (what was merged, the data that moved, the checks, the open points). **Finished.**

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the clones are stopped. Remco's save untouched (MD5 79247f8af6604d72dbb86397d34306a4 throughout).
- **Merged**: `TowerDefenseWorkers/mechanics_draft` (71 files) and `levelrt_draft` (65 files). Four files drifted in
  C5 and were merged three ways without conflict (`LevelController`, `LevelContext`, `EnemySpawner`,
  `BalanceProbeTests`; bases in `TowerDefenseWorkers/rM1/base`).
- **Levels 11-20**: specs compile, `LevelSpecs.CrystalDrafted`, NOT in `LevelSpecs.Crystal`, nothing generated.
  M2: move them into `Crystal`, create the reward and creature assets the specs name (AcidSprayer, Lichenhide,
  `Perk_FieldRepair` / `Ability_FieldRepair`, R.A.T. numbers), then `ApplyCampaignLevels`.
- **Data**: `CombatRules.asset` (bypass, Acid row, duels), `Railgun.asset` (40 / 66 / 66), `Weapon_Acid.asset` +
  `VfxLibrary.asset`, `en.ui_level.txt` (`hud.preview_hidden`), calibration re-stamped (`549c3789`). Wave and level
  assets of 1-10: MD5 identical after a full re-solve.
- **Targeted steps**: `stage.sh run ApplyRoundM1.cs ApplyRoundM1.Run`, `ApplyRoundM1Vfx.cs ApplyRoundM1Vfx.Run`
  (the second rewrites 32 effect materials with one shader default; put them back from the project).
- **Curator's flagged items**: `BalanceRules.LevelScalarWaves` 16 / `LevelScalarPerLength` (Round83Tests),
  `target_hard` 1.06 in `closed_loop_thresholds.txt`, eight known outliers in `TowerParityTests`.
- **Known red**: `Round87Tests.OnASwarmThatOverloadsIt_TheLaserCostsNoMoreThanThePriceRuleAllows` (Psycho level 1:
  125 allowed, 130 priced). Red in the project before this round with the same numbers; not touched.
  `ClosedLoopAcceptanceTests` inconclusive (stale measurement), as before.
- **Tools**: `rM1_stills.sh` + `rM1_scene.cs` + `rM1_load.cs` (the in-play checks; a level copy with a squall at run
  time). Records: `pressure_rM1_guard_records.txt`.
- **Outside the project**: `TowerDefenseWorkers/rM1/` (`merge.sh`, `ed.py`, `e1_cameo.py` .. `e5_views.py`,
  `restamp.sh`, `tests.sh`, `tests_all.out`, `md5_before.txt`, `md5_wl_before.txt`, `guard.out`, `stills/`).
- **Project files to delete**: none from this round. Still listed by C5: `Tools/PlayTest/Plans/Level_C1_01_2_strategy21.json`.
- **Not written to Docs/**: `rM1_status_section.md` (and 88n to C5 before it). COMBAT_RULES section 4 (the Piercing
  row, "The Railgun is not an exception") wants rewriting for the bypass.
- **Next**: M2 (levels 11-20 import and art), or the Laser price rule first.
