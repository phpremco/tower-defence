# Round S5 B handover (2026-11-27)

Read `rB_status_section.md` (what changed, the table of every measured cell, levers, open items) and
`rB_level_guide_section.md` (the early boss share, level events, Wide Slash). The round was finished, not cut short.

- **State.** Stage copied back once at the end; the open editor recompiled clean. Nothing committed. The stage's
  editor and the worker clones are stopped. Remco's save untouched (MD5 7f803531a7867697e9d1ef0e204e4145).
- **Nothing to delete in the project from this round's code** (no file was removed or renamed). The plan search
  rewrote the plans of Glass Meadows Hard and of levels 7 and 8: the project may hold older
  `Tools/PlayTest/Plans/Level_C1_02_2_*`, `Level_C1_07_*`, `Level_C1_08_*` files the stage no longer has
  (`bash Tools/PlayTest/stage.sh diff` lists them as project-only lines). Found: `Tools/PlayTest/Plans/Level_C1_02_2_strategy21.json`: delete it in the project.
- **Cells**: the table in the status section. Short: Fault Line Hard right (pick `strategy1`); levels 7 and 8 right on
  every difficulty within a seed (Medium easy for the plain player on Whistling Narrows); **Glass Meadows Hard off its
  bar for the plans** (no searched plan wins; the plain player 2/3 with the base whole) at 220 with the early boss on
  0.8.
- **Why Hard falls on these maps**: the second boss (wave 8 to 10) is never killed and holds the gates while two more
  waves arrive. Lever: `WaveScriptSpec.EarlyBossShare` in the level's spec, then `ApplyWaves.cs`. Coins do not help.
- **After a data change in the input hash** (start money, a scalar, a share): `bash Tools/PlayTest/r88b_restamp.sh <label>`
  from the stage, delete the `r88b_<label>.log` it writes. A search (`rPreA_search.sh "<nodes>" "<difficulties>"`,
  with `TD_STAGE_GRAPHICS=1` exported if stills follow) gives other plans after every data step: expect one seed of
  noise on Hard and Psycho.
- **Round C** writes the events into the specs of levels 9 and 10: `Events = new[] { new LevelEvent(LevelEventKind.Lightning, 9, 0, cells) }`,
  `new LevelEvent(LevelEventKind.Surge, 14, 16)`; `RewardHeroPerk = "Perk_WideSlash"` on level 9. Update
  `RoundBTests.NoBuiltLevel_CarriesAnEventYet` then (it names the two levels in its comment).
- **Roller King**: a level boss since this round (`AttackStyle.Shockwave`, `WalkerStrikes`, `ApplyRoundB.cs`); levels
  10, 13 and 18 may name it as the spec does.
- **Known red**: none. Ignored with a dated reason: the grace gate in `CombatRulesTests` (Pre-A).
- **Never** start the EditMode class `PlanSearchTests` by name outside a search script.
- **Not written to Docs/**: `rB_status_section.md`, `rB_level_guide_section.md` (and 88n to A before them).
- **Backups outside the project**: `TowerDefenseWorkers/rB_plans_before`, `rB_skilled_picks_before.txt`,
  `rB_plans_summary_before.txt`.
- Stills: `C:\Users\remco\TowerDefenseWorkers\stage\Logs\rB\` (not in the project): `rk_sheet.png`, `rkb_sheet.png`,
  `rk_zoom_a.png`, `rk_zoom_b.png` (the slam), `lightning_sheet.png`, `lightning_zoom.png`, `slash_sheet.png`.
